namespace Connect4.Game.Tests;

public class GameFlowTests
{
    [Fact]
    public void Start_SetsUpAnEmptyGame()
    {
        var game = Game.Start(Player.One);

        Assert.Equal(Player.One, game.FirstPlayer);
        Assert.Equal(Player.One, game.CurrentPlayer);
        Assert.Equal(GameState.InProgress, game.State);
        Assert.Equal(Player.None, game.Winner);
        Assert.Null(game.WinningLine);
        Assert.Equal(0, game.MoveCount);

        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                Assert.Equal(Player.None, game.Board.GetCell(row, column));
            }
        }
    }

    [Fact]
    public void Start_WithTwo_IsValid()
    {
        var game = Game.Start(Player.Two);

        Assert.Equal(Player.Two, game.CurrentPlayer);
    }

    [Fact]
    public void Start_WithoutPlayer_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Game.Start(Player.None));
    }

    [Fact]
    public void Play_AlternatesCurrentPlayer()
    {
        var game = Game.Start(Player.One);

        game.Play(0);
        Assert.Equal(Player.Two, game.CurrentPlayer);
        Assert.Equal(1, game.MoveCount);

        game.Play(1);
        Assert.Equal(Player.One, game.CurrentPlayer);
        Assert.Equal(2, game.MoveCount);
    }

    [Fact]
    public void Play_RecordsDiscOnBoard()
    {
        var game = Game.Start(Player.One);

        game.Play(3);

        Assert.Equal(Player.One, game.Board.GetCell(0, 3));
        Assert.Equal(Player.None, game.Board.GetCell(1, 3));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(Board.Columns)]
    public void Play_InvalidColumn_ThrowsAndChangesNothing(int column)
    {
        var game = Game.Start(Player.One);

        Assert.Throws<InvalidMoveException>(() => game.Play(column));

        Assert.Equal(GameState.InProgress, game.State);
        Assert.Equal(Player.One, game.CurrentPlayer);
        Assert.Equal(0, game.MoveCount);
    }

    [Fact]
    public void Play_FullColumn_Throws()
    {
        var game = Game.Start(Player.One);

        // Fill columns 0 and 1 so each column stacks in alternating colours:
        // moves 1-6 fill column 0, moves 7-12 fill column 1. Neither column can
        // produce four in a row, and two columns cannot win horizontally or diagonally.
        for (var move = 0; move < 12; move++)
        {
            game.Play(move < 6 ? 0 : 1);
        }

        Assert.Equal(GameState.InProgress, game.State);
        Assert.Equal(12, game.MoveCount);
        Assert.Throws<InvalidMoveException>(() => game.Play(0));
    }

    [Fact]
    public void Play_VerticalWin_EndsGame()
    {
        var game = Game.Start(Player.One);

        // One stacks column 0 while Two plays elsewhere.
        game.Play(0); // One
        game.Play(6); // Two
        game.Play(0); // One
        game.Play(6); // Two
        game.Play(0); // One
        game.Play(6); // Two
        game.Play(0); // One completes four in column 0

        Assert.Equal(GameState.Won, game.State);
        Assert.Equal(Player.One, game.Winner);
        Assert.NotNull(game.WinningLine);
        Assert.Equal(4, game.WinningLine!.Count);
        Assert.Contains(new Position(3, 0), game.WinningLine);

        for (var row = 0; row < 4; row++)
        {
            Assert.Equal(Player.One, game.Board.GetCell(row, 0));
        }
    }

    [Fact]
    public void Play_AfterWin_Throws()
    {
        var game = Game.Start(Player.One);

        game.Play(0);
        game.Play(6);
        game.Play(0);
        game.Play(6);
        game.Play(0);
        game.Play(6);
        game.Play(0); // One wins.

        Assert.Throws<GameAlreadyOverException>(() => game.Play(1));
    }

    [Fact]
    public void NewGame_SwapsTheFirstPlayer()
    {
        var game = Game.Start(Player.One);

        var next = game.NewGame();

        Assert.Equal(Player.Two, next.FirstPlayer);
        Assert.Equal(Player.Two, next.CurrentPlayer);
        Assert.Equal(GameState.InProgress, next.State);
        Assert.Equal(0, next.MoveCount);
        Assert.Equal(Player.None, next.Board.GetCell(0, 0));

        Assert.Equal(Player.One, next.NewGame().FirstPlayer);
    }

    [Fact]
    public void NewGame_DoesNotAffectThePreviousGame()
    {
        var game = Game.Start(Player.One);
        game.Play(3);

        var next = game.NewGame(); // First player swapped: Two moves first here.
        next.Play(4);

        Assert.Equal(Player.One, game.Board.GetCell(0, 3));
        Assert.Equal(Player.None, game.Board.GetCell(0, 4));
        Assert.Equal(Player.Two, next.Board.GetCell(0, 4));
        Assert.Equal(Player.None, next.Board.GetCell(0, 3));
    }

    [Fact]
    public void RandomGames_CanReachADraw()
    {
        Game? drawn = null;
        for (var seed = 0; seed < 2000 && drawn is null; seed++)
        {
            var game = AiGames.PlaySeededGame(Difficulty.Level1, Difficulty.Level1, seed, seed + 1);
            if (game.State == GameState.Draw)
            {
                drawn = game;
            }
        }

        Assert.NotNull(drawn);
        Assert.Equal(GameState.Draw, drawn!.State);
        Assert.Equal(Player.None, drawn.Winner);
        Assert.Null(drawn.WinningLine);
        Assert.Equal(42, drawn.MoveCount);
        Assert.True(drawn.Board.IsFull());
        Assert.Throws<GameAlreadyOverException>(() => drawn.Play(0));
    }
}