namespace Connect4.Game.Tests;

/// <summary>Tests for the compact game log: formatting, parsing, and replay.</summary>
public class GameLogTests
{
    // ---------- Formatting ----------

    [Fact]
    public void FromGame_EmptyGame_ProducesHeaderOnly()
    {
        var log = GameLog.FromGame(Game.Start(Player.One), Difficulty.Level3);

        Assert.Equal("L3H", log.ToCode());
    }

    [Fact]
    public void FromGame_CapturesLevelStarterAndMoves()
    {
        var game = Game.Start(Player.Two);
        game.Play(3);
        game.Play(4);
        game.Play(2);

        var log = GameLog.FromGame(game, Difficulty.Level5);

        Assert.Equal("L5A 342", log.ToCode());
        Assert.Equal(Difficulty.Level5, log.Level);
        Assert.Equal(Player.Two, log.FirstPlayer);
        Assert.Equal(new[] { 3, 4, 2 }, log.Moves);
    }

    [Fact]
    public void Moves_RecordsPlayedColumnsInOrder()
    {
        var game = Game.Start(Player.One);
        game.Play(4);
        game.Play(2);

        Assert.Equal(new[] { 4, 2 }, game.Moves);
        Assert.Equal(2, game.MoveCount);
    }

    [Fact]
    public void NewGame_ResetsTheMoveHistory()
    {
        var game = Game.Start(Player.One);
        game.Play(3);
        game.Play(4);

        var next = game.NewGame(); // First player swapped.

        Assert.Empty(next.Moves);
        Assert.Equal(0, next.MoveCount);
        Assert.Equal("L2A", GameLog.FromGame(next, Difficulty.Level2).ToCode());
    }

    // ---------- Parsing ----------

    [Theory]
    [InlineData("L3H 423")]
    [InlineData("l3h 423")]
    [InlineData("L3H423")]
    [InlineData(" l3h  4 2 3 ")]
    public void Parse_IgnoresCaseAndWhitespace(string code)
    {
        var log = GameLog.Parse(code);

        Assert.Equal(Difficulty.Level3, log.Level);
        Assert.Equal(Player.One, log.FirstPlayer);
        Assert.Equal(new[] { 4, 2, 3 }, log.Moves);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Parse_ReadsEveryLevelAndStarter(int level)
    {
        var humanFirst = GameLog.Parse($"L{level}H");
        var aiFirst = GameLog.Parse($"L{level}A 0");

        Assert.Equal((Difficulty)level, humanFirst.Level);
        Assert.Equal(Player.One, humanFirst.FirstPlayer);
        Assert.Equal((Difficulty)level, aiFirst.Level);
        Assert.Equal(Player.Two, aiFirst.FirstPlayer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("3H 4")]
    [InlineData("LH 4")]
    [InlineData("L0H 4")]
    [InlineData("L6H 4")]
    [InlineData("L3X 4")]
    [InlineData("L3H 7")]
    [InlineData("L3H 48")]
    [InlineData("junk")]
    public void Parse_RejectsMalformedCodes(string code)
    {
        Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(code));
    }

    [Fact]
    public void Parse_RejectsMoreMovesThanCellsOnTheBoard()
    {
        var code = "L1H " + new string('0', Board.Rows * Board.Columns + 1);

        Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(code));
    }

    [Fact]
    public void EqualLogs_AreEqualAndShareAHashCode()
    {
        var a = GameLog.Parse("L3H 42");
        var b = GameLog.Parse("l3h 4 2");

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    // ---------- Replay ----------

    [Fact]
    public void Replay_RoundTripsAMidGame()
    {
        var game = Game.Start(Player.One);
        foreach (var column in new[] { 3, 3, 4, 4, 2, 5, 2 }) // No four in a row yet.
        {
            game.Play(column);
        }

        Assert.Equal(GameState.InProgress, game.State);

        var log = GameLog.FromGame(game, Difficulty.Level4);
        var replayed = GameLog.Parse(log.ToCode()).Replay();

        Assert.Equal(log, GameLog.FromGame(replayed, Difficulty.Level4));
        AssertBoardsEqual(game.Board, replayed.Board);
        Assert.Equal(game.MoveCount, replayed.MoveCount);
        Assert.Equal(game.CurrentPlayer, replayed.CurrentPlayer);
        Assert.Equal(game.State, replayed.State);
    }

    [Fact]
    public void Replay_RoundTripsACompletedGame()
    {
        // One plays 3, 4, 5 and Two plays 0, 0, 0, then One completes the bottom row.
        var game = Game.Start(Player.One);
        foreach (var column in new[] { 3, 0, 4, 0, 5, 0, 2 })
        {
            game.Play(column);
        }

        Assert.Equal(GameState.Won, game.State);

        var replayed = GameLog.Parse(GameLog.FromGame(game, Difficulty.Level2).ToCode()).Replay();

        Assert.Equal(GameState.Won, replayed.State);
        Assert.Equal(Player.One, replayed.Winner);
        Assert.Equal(game.WinningLine, replayed.WinningLine);
        AssertBoardsEqual(game.Board, replayed.Board);
    }

    [Fact]
    public void Replay_RoundTripsADrawnGame()
    {
        Game? drawn = null;
        for (var seed = 0; seed < 2000 && drawn is null; seed++)
        {
            var candidate = AiGames.PlaySeededGame(Difficulty.Level1, Difficulty.Level1, seed, seed + 1);
            if (candidate.State == GameState.Draw)
            {
                drawn = candidate;
            }
        }

        Assert.NotNull(drawn);

        var replayed = GameLog.Parse(GameLog.FromGame(drawn, Difficulty.Level1).ToCode()).Replay();

        Assert.Equal(GameState.Draw, replayed.State);
        Assert.Equal(42, replayed.MoveCount);
        Assert.True(replayed.Board.IsFull());
        AssertBoardsEqual(drawn!.Board, replayed.Board);
    }

    [Fact]
    public void Replay_RejectsMovesAfterTheGameEnded()
    {
        // One wins after seven moves (3, 0, 4, 0, 5, 0, 2); the code appends an eighth.
        var log = GameLog.Parse("L1H 3040502 0");

        var ex = Assert.Throws<InvalidGameLogException>(() => log.Replay());

        Assert.Contains("Move 8", ex.Message);
    }

    [Fact]
    public void Replay_ContinuesAStoredGameWhenItIsNotOver()
    {
        var game = Game.Start(Player.One);
        game.Play(3);
        game.Play(4);

        var resumed = GameLog.Parse(GameLog.FromGame(game, Difficulty.Level3).ToCode()).Replay();
        resumed.Play(2); // The human continues…
        resumed.Play(5); // …and so does the AI.

        var log = GameLog.FromGame(resumed, Difficulty.Level3);
        Assert.Equal("L3H 3425", log.ToCode());

        var replayed = log.Replay();

        Assert.Equal(4, replayed.MoveCount);
        Assert.Equal(Player.One, replayed.CurrentPlayer);
        AssertBoardsEqual(resumed.Board, replayed.Board);
    }

    private static void AssertBoardsEqual(Board expected, Board actual)
    {
        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                Assert.Equal(expected.GetCell(row, column), actual.GetCell(row, column));
            }
        }
    }
}