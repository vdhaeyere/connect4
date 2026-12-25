namespace Connect4.Game.Tests;

public class WinDetectionTests
{
    [Fact]
    public void HorizontalWin_IsDetected()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxxx.o.");

        var line = board.TryFindWinningLine(0, 1);

        AssertLine(board, line, Player.One);
        Assert.Contains(new Position(0, 0), line!);
        Assert.Contains(new Position(0, 3), line!);
    }

    [Fact]
    public void VerticalWin_IsDetected()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            "...x...",
            "...x...",
            "...x...",
            "...x...");

        var line = board.TryFindWinningLine(0, 3);

        AssertLine(board, line, Player.One);
        Assert.Contains(new Position(0, 3), line!);
        Assert.Contains(new Position(3, 3), line!);
    }

    [Fact]
    public void AscendingDiagonalWin_IsDetected()
    {
        // One plays (0,0), (1,1), (2,2), (3,3); Two supports below each disc.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            "...x...",
            "..xo...",
            ".xoo...",
            "xooo...");

        var line = board.TryFindWinningLine(0, 0);

        AssertLine(board, line, Player.One);
        Assert.Equal(
            [new Position(0, 0), new Position(1, 1), new Position(2, 2), new Position(3, 3)],
            line!);
    }

    [Fact]
    public void DescendingDiagonalWin_IsDetected()
    {
        // One plays (3,0), (2,1), (1,2), (0,3); Two supports below each disc.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            "x......",
            "ox.....",
            "oox....",
            "ooox...");

        var line = board.TryFindWinningLine(3, 0);

        AssertLine(board, line, Player.One);
        Assert.Equal(
            [new Position(0, 3), new Position(1, 2), new Position(2, 1), new Position(3, 0)],
            line!);
    }

    [Fact]
    public void WinAtLeftEdge_IsDetected()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxxx...");

        AssertLine(board, board.TryFindWinningLine(0, 2), Player.One);
    }

    [Fact]
    public void WinAtRightEdge_IsDetected()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "...xxxx");

        AssertLine(board, board.TryFindWinningLine(0, 4), Player.One);
    }

    [Fact]
    public void FiveInARow_StillReturnsAFourCellLine()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxxxx..");

        AssertLine(board, board.TryFindWinningLine(0, 2), Player.One);
    }

    [Fact]
    public void WinningLine_BelongsToThePlayerWhoCompletedIt()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "oooo...");

        AssertLine(board, board.TryFindWinningLine(0, 1), Player.Two);
    }

    [Fact]
    public void ThreeInARow_IsNotAWin()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxx....");

        Assert.Null(board.TryFindWinningLine(0, 1));
    }

    [Fact]
    public void BrokenRun_IsNotAWin()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xx.x...");

        Assert.Null(board.TryFindWinningLine(0, 1));
        Assert.Null(board.TryFindWinningLine(0, 3));
    }

    [Fact]
    public void MixedRun_IsNotAWin()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxooxx.");

        Assert.Null(board.TryFindWinningLine(0, 1));
        Assert.Null(board.TryFindWinningLine(0, 4));
    }

    [Fact]
    public void EmptyCell_HasNoWinningLine()
    {
        Assert.Null(new Board().TryFindWinningLine(5, 0));
    }

    private static void AssertLine(Board board, IReadOnlyList<Position>? line, Player player)
    {
        Assert.NotNull(line);
        Assert.Equal(4, line!.Count);

        foreach (var position in line)
        {
            Assert.True(position.IsValid);
            Assert.Equal(player, board.GetCell(position.Row, position.Column));
        }

        // The four cells must be contiguous in a single direction.
        var deltas = new HashSet<(int RowStep, int ColumnStep)>();
        for (var i = 1; i < line.Count; i++)
        {
            deltas.Add((line[i].Row - line[i - 1].Row, line[i].Column - line[i - 1].Column));
        }

        Assert.Single(deltas);
    }
}