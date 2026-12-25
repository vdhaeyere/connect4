namespace Connect4.Game;

/// <summary>
/// A cell on the board. Row 0 is the bottom row; column 0 is the left-most column.
/// </summary>
/// <param name="Row">The row, counting from the bottom (0-5).</param>
/// <param name="Column">The column, counting from the left (0-6).</param>
public readonly record struct Position(int Row, int Column)
{
    /// <summary>Whether the position lies on the board.</summary>
    public bool IsValid => Row is >= 0 and < Board.Rows && Column is >= 0 and < Board.Columns;
}