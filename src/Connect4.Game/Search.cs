namespace Connect4.Game;

/// <summary>
/// Chooses moves for <see cref="AiPlayer"/>. The board passed in is mutated during the search
/// (with balanced drop/undo), so callers must hand over a board they no longer need.
/// </summary>
internal sealed class Search
{
    // Centre-first move order: stronger moves first means better pruning, and a natural
    // preference for the centre when moves tie on score.
    private static readonly int[] MoveOrder = [3, 2, 4, 1, 5, 0, 6];

    private const int MaxDepth = 11;
    private const int NodeBudget = 40_000;

    // Safe bounds for alpha-beta windows. Never use int.MinValue here:
    // negating it as a window bound overflows back to int.MinValue and
    // collapses the window, which makes the search return garbage scores.
    private const int Inf = int.MaxValue / 2;

    private Board _board = null!;
    private Player _player;
    private Random _random = null!;
    private int _nodes;
    private int _nodeLimit;

    // Root move order: centre-first initially, then ordered by the previous
    // iteration's scores so deeper iterations prune better.
    private int[] _orderedRootMoves = MoveOrder;
    private readonly int[] _rootScores = new int[Board.Columns];

    internal int FindMove(Board board, Player player, Difficulty difficulty, Random random)
    {
        _board = board;
        _player = player;
        _random = random;
        _nodes = 0;
        _nodeLimit = 0;
        _orderedRootMoves = MoveOrder;
        Array.Fill(_rootScores, int.MinValue);

        if (CountValidMoves() == 0)
        {
            throw new InvalidOperationException("The board is full; there is no move to choose.");
        }

        return difficulty switch
        {
            Difficulty.Level1 => RandomAmongValid(),
            Difficulty.Level2 => WinIfPossibleOtherwiseRandom(),
            Difficulty.Level3 => RootSearch(3).Column,
            Difficulty.Level4 => RootSearch(5).Column,
            Difficulty.Level5 => IterativeDeepening(),
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "Unknown difficulty level."),
        };
    }

    /// <summary>
    /// Evaluates every legal opening move, narrowing the window with alpha as we go.
    /// Ties keep the first best move in <see cref="_orderedRootMoves"/>, so the ordering
    /// decides equal-scoring moves deterministically.
    /// </summary>
    private (int Column, int Score) RootSearch(int depth)
    {
        var bestColumn = -1;
        var bestScore = -Inf;
        var alpha = -Inf;

        foreach (var column in _orderedRootMoves)
        {
            if (_board.GetDropRow(column) < 0)
            {
                continue;
            }

            var row = _board.Drop(column, _player);
            var score = _board.TryFindWinningLine(row, column) is not null
                ? Evaluator.WinScore
                : -Negamax(depth - 1, -Inf, -alpha, _player.Opponent(), 1);
            _board.Undo();

            _rootScores[column] = score;

            if (score > bestScore)
            {
                bestScore = score;
                bestColumn = column;
            }

            if (bestScore > alpha)
            {
                alpha = bestScore;
            }
        }

        return (bestColumn, bestScore);
    }

    private int Negamax(int depth, int alpha, int beta, Player toMove, int ply)
    {
        if (depth == 0 || (_nodeLimit > 0 && _nodes >= _nodeLimit))
        {
            return Evaluator.Evaluate(_board, toMove);
        }

        _nodes++;

        var bestScore = -Inf;
        var moveCount = 0;

        foreach (var column in MoveOrder)
        {
            if (_board.GetDropRow(column) < 0)
            {
                continue;
            }

            moveCount++;

            var row = _board.Drop(column, toMove);
            var score = _board.TryFindWinningLine(row, column) is not null
                ? Evaluator.WinScore - ply // Faster wins score higher.
                : -Negamax(depth - 1, -beta, -alpha, toMove.Opponent(), ply + 1);
            _board.Undo();

            if (score > bestScore)
            {
                bestScore = score;
            }

            if (bestScore > alpha)
            {
                alpha = bestScore;
            }

            if (alpha >= beta)
            {
                break; // Beta cutoff.
            }
        }

        return moveCount == 0 ? 0 : bestScore; // Full board without a winner is a draw.
    }

    private int IterativeDeepening()
    {
        _nodeLimit = NodeBudget;
        var bestColumn = MoveOrder.First(column => _board.GetDropRow(column) >= 0);

        for (var depth = 2; depth <= MaxDepth; depth++)
        {
            var (column, score) = RootSearch(depth);
            if (column < 0)
            {
                break;
            }

            if (_nodes >= _nodeLimit)
            {
                // The budget ran out mid-iteration, so truncated nodes returned raw
                // static evaluations and this iteration's scores are unreliable.
                // Keep the previous iteration's result instead.
                break;
            }

            bestColumn = column;
            ReorderRootMoves();

            if (score >= Evaluator.WinScore - MaxDepth)
            {
                break; // A forced win; deeper search cannot improve on it.
            }
        }

        return bestColumn;
    }

    /// <summary>Orders the root moves by the previous iteration's scores, centre-first on ties.</summary>
    private void ReorderRootMoves()
    {
        _orderedRootMoves =
        [
            .. Enumerable.Range(0, Board.Columns)
                .OrderByDescending(column => _rootScores[column])
                .ThenBy(column => Array.IndexOf(MoveOrder, column))
                .Where(column => _board.GetDropRow(column) >= 0),
        ];
    }

    private int RandomAmongValid()
    {
        var valid = ValidColumns();
        return valid[_random.Next(valid.Length)];
    }

    private int WinIfPossibleOtherwiseRandom()
    {
        foreach (var column in ValidColumns())
        {
            var row = _board.Drop(column, _player);
            var wins = _board.TryFindWinningLine(row, column) is not null;
            _board.Undo();

            if (wins)
            {
                return column;
            }
        }

        return RandomAmongValid();
    }

    private int CountValidMoves()
    {
        var count = 0;
        foreach (var column in MoveOrder)
        {
            if (_board.GetDropRow(column) >= 0)
            {
                count++;
            }
        }

        return count;
    }

    private int[] ValidColumns()
    {
        var valid = new List<int>(Board.Columns);
        foreach (var column in MoveOrder)
        {
            if (_board.GetDropRow(column) >= 0)
            {
                valid.Add(column);
            }
        }

        return [.. valid];
    }
}