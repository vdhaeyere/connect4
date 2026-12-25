namespace Connect4.Game;

/// <summary>
/// Heuristic board evaluation, scored from the point of view of one player.
/// Counts every four-cell window on the board and adds a small centre-column bonus.
/// </summary>
internal static class Evaluator
{
    /// <summary>Score for a completed four-in-a-row.</summary>
    internal const int WinScore = 1_000_000;

    // Weight of a window that holds n discs of one player and the rest empty.
    private static readonly int[] WindowWeights = [0, 1, 10, 100];

    private const int CenterColumn = Board.Columns / 2;
    private const int CenterColumnBonus = 3;

    // All 69 four-cell windows, as cell indices (row * Columns + column).
    private static readonly int[][] Windows = BuildWindows();

    /// <summary>Scores the board from <paramref name="player"/>'s point of view.</summary>
    internal static int Evaluate(Board board, Player player)
    {
        var opponent = player.Opponent();
        var score = 0;

        foreach (var window in Windows)
        {
            var own = 0;
            var opponentCount = 0;
            foreach (var index in window)
            {
                var cell = board.CellAt(index);
                if (cell == player)
                {
                    own++;
                }
                else if (cell == opponent)
                {
                    opponentCount++;
                }
            }

            if (own > 0 && opponentCount > 0)
            {
                continue; // Mixed window: no team can complete it.
            }

            if (own == 4)
            {
                score += WinScore;
            }
            else if (opponentCount == 4)
            {
                score -= WinScore;
            }
            else
            {
                score += WindowWeights[own] - WindowWeights[opponentCount];
            }
        }

        for (var row = 0; row < Board.Rows; row++)
        {
            var cell = board.CellAt(row * Board.Columns + CenterColumn);
            if (cell == player)
            {
                score += CenterColumnBonus;
            }
            else if (cell == opponent)
            {
                score -= CenterColumnBonus;
            }
        }

        return score;
    }

    private static int[][] BuildWindows()
    {
        var windows = new List<int[]>();

        // Horizontal.
        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column <= Board.Columns - 4; column++)
            {
                windows.Add([Index(row, column), Index(row, column + 1), Index(row, column + 2), Index(row, column + 3)]);
            }
        }

        // Vertical.
        for (var row = 0; row <= Board.Rows - 4; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                windows.Add([Index(row, column), Index(row + 1, column), Index(row + 2, column), Index(row + 3, column)]);
            }
        }

        // Diagonal, up-right.
        for (var row = 0; row <= Board.Rows - 4; row++)
        {
            for (var column = 0; column <= Board.Columns - 4; column++)
            {
                windows.Add([Index(row, column), Index(row + 1, column + 1), Index(row + 2, column + 2), Index(row + 3, column + 3)]);
            }
        }

        // Diagonal, up-left.
        for (var row = 0; row <= Board.Rows - 4; row++)
        {
            for (var column = 3; column < Board.Columns; column++)
            {
                windows.Add([Index(row, column), Index(row + 1, column - 1), Index(row + 2, column - 2), Index(row + 3, column - 3)]);
            }
        }

        return windows.ToArray();
    }

    private static int Index(int row, int column) => row * Board.Columns + column;
}