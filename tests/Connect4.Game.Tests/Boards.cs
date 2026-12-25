namespace Connect4.Game.Tests;

/// <summary>Helpers for building boards in tests.</summary>
internal static class Boards
{
    /// <summary>
    /// Builds a board from a diagram. Each string is one row, top row first;
    /// 'x' is <see cref="Player.One"/>, 'o' is <see cref="Player.Two"/>, '.' is empty.
    /// The diagram must be gravity-legal: no disc may float above an empty cell.
    /// </summary>
    public static Board FromDiagram(params string[] rowsTopToBottom)
    {
        ArgumentNullException.ThrowIfNull(rowsTopToBottom);

        if (rowsTopToBottom.Length != Board.Rows)
        {
            throw new ArgumentException($"A diagram needs exactly {Board.Rows} rows.", nameof(rowsTopToBottom));
        }

        var players = new Player[Board.Rows, Board.Columns];

        for (var diagramRow = 0; diagramRow < Board.Rows; diagramRow++)
        {
            var line = rowsTopToBottom[diagramRow];
            if (line.Length != Board.Columns)
            {
                throw new ArgumentException($"Diagram row {diagramRow} needs exactly {Board.Columns} characters.", nameof(rowsTopToBottom));
            }

            var row = Board.Rows - 1 - diagramRow; // The first diagram line is the top board row.
            for (var column = 0; column < Board.Columns; column++)
            {
                players[row, column] = line[column] switch
                {
                    'x' => Player.One,
                    'o' => Player.Two,
                    '.' => Player.None,
                    var other => throw new ArgumentException($"Unknown diagram character '{other}' in row {diagramRow}.", nameof(rowsTopToBottom)),
                };
            }
        }

        // Reject floating discs so tests cannot build impossible positions.
        // Scanning from the bottom up: once a column shows an empty cell, every cell
        // above it must be empty too.
        for (var column = 0; column < Board.Columns; column++)
        {
            var seenEmpty = false;
            for (var row = 0; row < Board.Rows; row++)
            {
                if (players[row, column] == Player.None)
                {
                    seenEmpty = true;
                }
                else if (seenEmpty)
                {
                    throw new ArgumentException($"Diagram is not gravity-legal: column {column} has a floating disc.", nameof(rowsTopToBottom));
                }
            }
        }

        var board = new Board();
        for (var column = 0; column < Board.Columns; column++)
        {
            for (var row = 0; row < Board.Rows; row++)
            {
                if (players[row, column] != Player.None)
                {
                    board.Drop(column, players[row, column]);
                }
            }
        }

        return board;
    }

    /// <summary>Fills the whole board in a checkerboard pattern, which cannot contain four in a row.</summary>
    public static Board Full()
    {
        var board = new Board();
        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                board.Drop(column, (row + column) % 2 == 0 ? Player.One : Player.Two);
            }
        }

        return board;
    }
}