namespace Connect4.Game.Tests;

public class BoardTests
{
    [Fact]
    public void NewBoard_IsEmpty()
    {
        var board = new Board();

        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                Assert.Equal(Player.None, board.GetCell(row, column));
            }
        }

        Assert.False(board.IsFull());
        Assert.False(board.IsColumnFull(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(6)]
    public void GetDropRow_OnEmptyBoard_IsBottomRow(int column)
    {
        Assert.Equal(0, new Board().GetDropRow(column));
    }

    [Fact]
    public void Drop_ReturnsLandingRow_AndStacksUpwards()
    {
        var board = new Board();

        Assert.Equal(0, board.Drop(3, Player.One));
        Assert.Equal(1, board.Drop(3, Player.Two));
        Assert.Equal(2, board.Drop(3, Player.One));

        Assert.Equal(Player.One, board.GetCell(0, 3));
        Assert.Equal(Player.Two, board.GetCell(1, 3));
        Assert.Equal(Player.One, board.GetCell(2, 3));
        Assert.Equal(Player.None, board.GetCell(3, 3));
    }

    [Fact]
    public void Drop_OnFullColumn_Throws()
    {
        var board = new Board();
        for (var i = 0; i < Board.Rows; i++)
        {
            board.Drop(2, i % 2 == 0 ? Player.One : Player.Two);
        }

        Assert.True(board.IsColumnFull(2));
        Assert.Equal(-1, board.GetDropRow(2));
        Assert.Throws<InvalidMoveException>(() => board.Drop(2, Player.One));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Board.Columns)]
    public void Drop_InvalidColumn_Throws(int column)
    {
        Assert.Throws<InvalidMoveException>(() => new Board().Drop(column, Player.One));
    }

    [Fact]
    public void Drop_WithoutPlayer_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Board().Drop(0, Player.None));
    }

    [Fact]
    public void IsFull_IsTrueOnlyWhenEveryColumnIsFull()
    {
        var board = Boards.Full();

        Assert.True(board.IsFull());
        for (var column = 0; column < Board.Columns; column++)
        {
            Assert.True(board.IsColumnFull(column));
            Assert.Equal(-1, board.GetDropRow(column));
        }
    }

    [Fact]
    public void Undo_RemovesMostRecentDisc()
    {
        var board = new Board();
        board.Drop(1, Player.One);
        board.Drop(4, Player.Two);

        board.Undo();

        Assert.Equal(Player.None, board.GetCell(0, 4));
        Assert.Equal(Player.One, board.GetCell(0, 1));
        Assert.Equal(1, board.GetDropRow(1));
        Assert.Equal(0, board.GetDropRow(4));
    }

    [Fact]
    public void Undo_WithEmptyHistory_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new Board().Undo());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(Board.Rows, 0)]
    [InlineData(0, Board.Columns)]
    public void GetCell_OffBoard_Throws(int row, int column)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Board().GetCell(row, column));
    }

    [Fact]
    public void Clone_IsIndependentCopy()
    {
        var board = new Board();
        board.Drop(2, Player.One);

        var clone = board.Clone();
        clone.Drop(5, Player.Two);

        Assert.Equal(Player.None, board.GetCell(0, 5));
        Assert.Equal(Player.Two, clone.GetCell(0, 5));
        Assert.Equal(1, clone.GetDropRow(2));
        Assert.Equal(1, board.GetDropRow(2));

        clone.Undo();
        Assert.Equal(Player.None, clone.GetCell(0, 5));
        Assert.Equal(0, clone.GetDropRow(5));
    }
}