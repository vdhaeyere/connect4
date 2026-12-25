namespace Connect4.Game;

/// <summary>
/// A Connect 4 board: six rows by seven columns. Row 0 is the bottom, column 0 is on the left.
/// <para>
/// The board is mutable: <see cref="Drop"/> places a disc and <see cref="Undo"/> removes the most
/// recent one again. That keeps AI search allocation-free. Public game code normally interacts
/// through <see cref="Game"/> instead.
/// </para>
/// </summary>
public sealed class Board
{
    /// <summary>The number of rows, counting from the bottom.</summary>
    public const int Rows = 6;

    /// <summary>The number of columns, counting from the left.</summary>
    public const int Columns = 7;

    private const int CellCount = Rows * Columns;

    private static readonly (int RowStep, int ColumnStep)[] Directions =
    [
        (0, 1),  // horizontal
        (1, 0),  // vertical
        (1, 1),  // diagonal up-right
        (1, -1), // diagonal up-left
    ];

    private readonly Player[] _cells = new Player[CellCount];
    private readonly Stack<(int Row, int Column)> _history = new();

    /// <summary>Creates an empty board.</summary>
    public Board()
    {
    }

    private Board(Player[] cells, Stack<(int Row, int Column)> history)
    {
        Array.Copy(cells, _cells, CellCount);
        foreach (var (row, column) in history)
        {
            _history.Push((row, column));
        }
    }

    /// <summary>The disc at <c>(row, column)</c>, or <see cref="Player.None"/> when empty.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the coordinates are off the board.</exception>
    public Player GetCell(int row, int column)
    {
        ValidateCoordinates(row, column);
        return _cells[row * Columns + column];
    }

    /// <summary>Whether the given column has no room left for another disc.</summary>
    /// <exception cref="InvalidMoveException">Thrown when the column is outside the board.</exception>
    public bool IsColumnFull(int column)
    {
        ValidateColumn(column);
        return _cells[(Rows - 1) * Columns + column] != Player.None;
    }

    /// <summary>
    /// The row a disc dropped into <paramref name="column"/> would land on, or -1 when the column is full.
    /// </summary>
    /// <exception cref="InvalidMoveException">Thrown when the column is outside the board.</exception>
    public int GetDropRow(int column)
    {
        ValidateColumn(column);
        for (var row = 0; row < Rows; row++)
        {
            if (_cells[row * Columns + column] == Player.None)
            {
                return row;
            }
        }

        return -1;
    }

    /// <summary>Whether no disc can be dropped anywhere on the board.</summary>
    public bool IsFull()
    {
        for (var column = 0; column < Columns; column++)
        {
            if (GetDropRow(column) >= 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Drops a disc for <paramref name="player"/> into <paramref name="column"/> and returns the row it landed on.
    /// </summary>
    /// <exception cref="InvalidMoveException">Thrown when the column is outside the board or full.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="player"/> is neither One nor Two.</exception>
    public int Drop(int column, Player player)
    {
        if (player is not (Player.One or Player.Two))
        {
            throw new ArgumentOutOfRangeException(nameof(player), player, "Only One and Two can drop a disc.");
        }

        var row = GetDropRow(column);
        if (row < 0)
        {
            throw new InvalidMoveException($"Column {column} is full.");
        }

        _cells[row * Columns + column] = player;
        _history.Push((row, column));
        return row;
    }

    /// <summary>Removes the most recently dropped disc.</summary>
    /// <exception cref="InvalidOperationException">Thrown when nothing has been dropped yet.</exception>
    public void Undo()
    {
        if (_history.Count == 0)
        {
            throw new InvalidOperationException("There is no move to undo.");
        }

        var (row, column) = _history.Pop();
        _cells[row * Columns + column] = Player.None;
    }

    /// <summary>Creates an independent copy of this board, including its undo history.</summary>
    public Board Clone() => new(_cells, _history);

    /// <summary>
    /// Returns the four-cell winning line through <c>(row, column)</c> when the disc there completes
    /// four in a row, or <c>null</c> otherwise. The cell must hold a disc of the player to check.
    /// When the run is longer than four, the first four cells of the run are returned.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the coordinates are off the board.</exception>
    public IReadOnlyList<Position>? TryFindWinningLine(int row, int column)
    {
        ValidateCoordinates(row, column);

        var player = _cells[row * Columns + column];
        if (player == Player.None)
        {
            return null;
        }

        foreach (var (rowStep, columnStep) in Directions)
        {
            var startRow = row;
            var startColumn = column;
            var count = 1;

            var r = row - rowStep;
            var c = column - columnStep;
            while (OnBoard(r, c) && _cells[r * Columns + c] == player)
            {
                count++;
                startRow = r;
                startColumn = c;
                r -= rowStep;
                c -= columnStep;
            }

            r = row + rowStep;
            c = column + columnStep;
            while (OnBoard(r, c) && _cells[r * Columns + c] == player)
            {
                count++;
                r += rowStep;
                c += columnStep;
            }

            if (count >= 4)
            {
                var line = new Position[4];
                for (var i = 0; i < 4; i++)
                {
                    line[i] = new Position(startRow + i * rowStep, startColumn + i * columnStep);
                }

                return line;
            }
        }

        return null;
    }

    /// <summary>Raw cell access by index (row * Columns + column), for the evaluator and search.</summary>
    internal Player CellAt(int index) => _cells[index];

    private static bool OnBoard(int row, int column) =>
        row is >= 0 and < Rows && column is >= 0 and < Columns;

    private static void ValidateColumn(int column)
    {
        if (column is < 0 or >= Columns)
        {
            throw new InvalidMoveException($"Column must be between 0 and {Columns - 1}.");
        }
    }

    private static void ValidateCoordinates(int row, int column)
    {
        if (!OnBoard(row, column))
        {
            throw new ArgumentOutOfRangeException(nameof(row), $"Row must be between 0 and {Rows - 1}, column between 0 and {Columns - 1}.");
        }
    }
}