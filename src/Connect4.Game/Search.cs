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
    private const int NodeBudget = 200_000;

    private Board _board = null!;
    private Player _player;
    private Random _random = null!;
    private int _nodes;
    private int _nodeLimit;

    internal int FindMove(Board board, Player player, Difficulty difficulty, Random random)
    {
        _board = board;
        _player = player;
        _random = random;
        _nodes = 0;
        _nodeLimit = 0;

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

    /// <summary>Evaluates every legal opening move with a full-width window, so ties break centre-first.</summary>
    private (int Column, int Score) RootSearch(int depth)
    {
        var bestColumn = -1;
        var bestScore = int.MinValue;

        foreach (var column in MoveOrder)
        {
            if (_board.GetDropRow(column) < 0)
            {
                continue;
            }

            var row = _board.Drop(column, _player);
            var score = _board.TryFindWinningLine(row, column) is not null
                ? Evaluator.WinScore
                : -Negamax(depth - 1, int.MinValue, int.MaxValue, _player.Opponent(), 1);
            _board.Undo();

            if (score > bestScore)
            {
                bestScore = score;
                bestColumn = column;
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

        var bestScore = int.MinValue;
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

        for (var depth = 2; depth <= MaxDepth && _nodes < _nodeLimit; depth++)
        {
            var (column, score) = RootSearch(depth);
            if (column < 0)
            {
                break;
            }

            bestColumn = column;

            if (score >= Evaluator.WinScore - MaxDepth)
            {
                break; // A forced win; deeper search cannot improve on it.
            }
        }

        return bestColumn;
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