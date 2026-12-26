namespace Connect4.Game.Tests;

/// <summary>Tests for the compact game log: formatting, parsing, and replay.</summary>
public class GameLogTests
{
    // ---------- Formatting ----------

    [Fact]
    public void FromGame_EmptyGame_ProducesHeaderOnly()
    {
        var log = GameLog.FromGame(Game.Start(Player.One), Difficulty.Level3);

        Assert.Equal("L3H:2", log.ToCode());
    }

    [Fact]
    public void FromGame_CapturesLevelStarterAndMoves()
    {
        var game = Game.Start(Player.Two);
        game.Play(3);
        game.Play(4);
        game.Play(2);

        var log = GameLog.FromGame(game, Difficulty.Level5);

        // Columns 3, 4, 2 read as 4, 5, 3: bits 100 101 011, zero-padded to six moves.
        Assert.Equal("L5A:2 3a4g 4i", log.ToCode());
        Assert.Equal(Difficulty.Level5, log.Level);
        Assert.Equal(Player.Two, log.FirstPlayer);
        Assert.Equal(new[] { 3, 4, 2 }, log.Moves);
    }

    [Fact]
    public void ToCode_PacksSixMovesPerGroupOfFourCharacters()
    {
        var log = GameLog.Create(Difficulty.Level3, Player.One, Enumerable.Repeat(3, 42).ToArray());

        var parts = log.ToCode().Split(' ');

        Assert.Equal("L3H:2", parts[0]);
        Assert.Equal(9, parts.Length); // Header, seven groups (42 moves, six per group), and the check.
        Assert.All(parts[1..^1], group => Assert.Equal(4, group.Length));
        Assert.Equal(2, parts[^1].Length); // The check code is two characters.
    }

    [Fact]
    public void ToCode_PadsTheFinalGroupToSixMoves()
    {
        var log = GameLog.Create(Difficulty.Level3, Player.One, [3, 3, 3, 3, 3, 3, 3]);

        var parts = log.ToCode().Split(' ');

        Assert.Equal(4, parts.Length); // Header, a full group, one padded move, and the check.
    }

    [Fact]
    public void ToDecimalCode_WritesOneDigitPerMoveNumberedFromOne()
    {
        var game = Game.Start(Player.One);
        game.Play(3);
        game.Play(4);
        game.Play(2);

        var log = GameLog.FromGame(game, Difficulty.Level3);

        // Columns 3, 4, 2 read as the digits 4, 5, 3.
        Assert.Equal("L3H 453", log.ToDecimalCode());
    }

    [Fact]
    public void ToDecimalCode_EmptyGame_ProducesHeaderOnly()
    {
        var log = GameLog.FromGame(Game.Start(Player.One), Difficulty.Level3);

        Assert.Equal("L3H", log.ToDecimalCode());
    }

    [Fact]
    public void DecimalCode_RoundTripsThroughParse()
    {
        var log = GameLog.Create(Difficulty.Level5, Player.Two, [3, 4, 2, 0, 6, 6]);

        Assert.Equal(log, GameLog.Parse(log.ToDecimalCode()));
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
        Assert.Equal("L2A:2", GameLog.FromGame(next, Difficulty.Level2).ToCode());
    }

    [Fact]
    public void Create_RejectsColumnsOutsideTheBoard()
    {
        Assert.Throws<InvalidGameLogException>(() => GameLog.Create(Difficulty.Level3, Player.One, [7]));
        Assert.Throws<InvalidGameLogException>(() => GameLog.Create(Difficulty.Level3, Player.One, [-1]));
    }

    [Fact]
    public void Create_RejectsMoreMovesThanCellsOnTheBoard()
    {
        Assert.Throws<InvalidGameLogException>(
            () => GameLog.Create(Difficulty.Level3, Player.One, Enumerable.Repeat(0, 43).ToArray()));
    }

    // ---------- Parsing ----------

    [Theory]
    [InlineData("L3H:2 3a4g")]
    [InlineData("l3h:2 3A4G")]
    [InlineData(" l3h:2  3a4g ")]
    public void Parse_IgnoresCaseAndWhitespace(string code)
    {
        var log = GameLog.Parse(code);

        Assert.Equal(Difficulty.Level3, log.Level);
        Assert.Equal(Player.One, log.FirstPlayer);
        Assert.Equal(new[] { 3, 4, 2 }, log.Moves);
    }

    [Theory]
    [InlineData("L3H 453")]
    [InlineData("l3h 453")]
    [InlineData(" L3H  4 5 3 ")]
    public void Parse_ReadsDecimalMovesNumberedFromOne(string code)
    {
        var log = GameLog.Parse(code);

        Assert.Equal(Difficulty.Level3, log.Level);
        Assert.Equal(Player.One, log.FirstPlayer);
        Assert.Equal(new[] { 3, 4, 2 }, log.Moves); // Digits 4, 5, 3 are columns 3, 4, 2.
    }

    [Fact]
    public void Parse_DiscriminatesDecimalFromBitstreamByTheVersionMarker()
    {
        // The same game — columns 3, 4, 2 — written in both formats.
        var decimalLog = GameLog.Parse("L3H 453");
        var bitstreamLog = GameLog.Parse("L3H:2 3a4g");

        Assert.Equal(new[] { 3, 4, 2 }, decimalLog.Moves);
        Assert.Equal(new[] { 3, 4, 2 }, bitstreamLog.Moves);
        Assert.Equal(decimalLog, bitstreamLog);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Parse_ReadsEveryLevelAndStarter(int level)
    {
        var humanFirst = GameLog.Parse($"L{level}H:2");
        var aiFirst = GameLog.Parse($"L{level}A:2 3a4g");

        Assert.Equal((Difficulty)level, humanFirst.Level);
        Assert.Equal(Player.One, humanFirst.FirstPlayer);
        Assert.Equal((Difficulty)level, aiFirst.Level);
        Assert.Equal(Player.Two, aiFirst.FirstPlayer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("3H:2 3a4g")]
    [InlineData("LH:2 3a4g")]
    [InlineData("L0H:2 3a4g")]
    [InlineData("L6H:2 3a4g")]
    [InlineData("L3X:2 3a4g")]
    [InlineData("L3H:3 3a4g")]
    [InlineData("L3H:2 3a4")]
    [InlineData("L3H:2 3a4g5")]
    [InlineData("L3H:2 3a4g 4")] // One character is neither a group nor a two-character check.
    [InlineData("L3H:2 zzzz")]
    [InlineData("L3H:2 3a4g 0000")]
    [InlineData("L3H:2 0000 3a4g")]
    [InlineData("L3H:2 0pqh")] // Interior 3-bit chunk is zero, which only padding may use.
    [InlineData("L3H 450")]    // '0' is not a valid move in the decimal format.
    [InlineData("L3H 458")]    // '8' is outside the digits 1 to 7.
    [InlineData("L3H: 453")]   // A broken version marker.
    [InlineData("junk")]
    public void Parse_RejectsMalformedCodes(string code)
    {
        Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(code));
    }

    [Fact]
    public void Parse_RejectsTheOldZeroBasedCode_WithAHint()
    {
        // The old format numbered columns 0 to 6. Read as decimal now, its '0's are
        // rejected with a hint that columns are numbered 1 to 7.
        var ex = Assert.Throws<InvalidGameLogException>(
            () => GameLog.Parse("L4A 33332410221230200111432160605666655"));

        Assert.Contains("'0' is not a valid move", ex.Message);
        Assert.Contains("1 to 7", ex.Message);
    }

    [Fact]
    public void TheOldFormatExample_ConvertsToTheNewBitstreamFormat()
    {
        // A real level-4 game in the old decimal format: the AI opened and won on move 35.
        var columns = "33332410221230200111432160605666655".Select(c => c - '0').ToArray();

        var log = GameLog.Create(Difficulty.Level4, Player.Two, columns);

        Assert.Equal("L4A:2 37kt 1j2r 2xje 1n2y 5307 5m7k 5e", log.ToCode());

        var replayed = GameLog.Parse(log.ToCode()).Replay();

        Assert.Equal(35, replayed.MoveCount);
        Assert.Equal(GameState.Won, replayed.State);
        Assert.Equal(Player.Two, replayed.Winner);
    }

    [Fact]
    public void TheOldFormatExample_RenumberedReadsBackAsTheSameGame()
    {
        // The same level-4 game as above, with columns renumbered 1 to 7: the AI
        // opened and won on move 35.
        var log = GameLog.Parse("L4A 44443521332341311222543271716777766");

        Assert.Equal(Difficulty.Level4, log.Level);
        Assert.Equal(Player.Two, log.FirstPlayer);
        Assert.Equal(35, log.Moves.Count);
        Assert.Equal("L4A:2 37kt 1j2r 2xje 1n2y 5307 5m7k 5e", log.ToCode());

        var replayed = log.Replay();

        Assert.Equal(GameState.Won, replayed.State);
        Assert.Equal(Player.Two, replayed.Winner);
    }

    [Fact]
    public void Parse_RejectsMoreMovesThanCellsOnTheBoard()
    {
        // Eight full groups of six moves: 48 moves, more than the 42 cells.
        var bitstream = "L1H:2 " + string.Join(' ', Enumerable.Repeat("5m9r", 8));
        // The same limit applies to the decimal format.
        var decimalMoves = "L1H " + new string('1', 43);

        Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(bitstream));
        Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(decimalMoves));
    }

    [Fact]
    public void EqualLogs_AreEqualAndShareAHashCode()
    {
        var a = GameLog.Parse("L3H:2 3a4g");
        var b = GameLog.Parse("l3h:2 3A4G");

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    // ---------- Check code (bitstream format) ----------

    [Fact]
    public void ToCode_AppendsATwoCharacterCheckCode()
    {
        var log = GameLog.Create(Difficulty.Level3, Player.One, [3, 4, 2]);

        Assert.Equal("L3H:2 3a4g 4i", log.ToCode()); // CRC-8 of "3a4g" is 0xA2, encoded as "4i".
    }

    [Fact]
    public void Parse_RoundTripsACodeWithItsCheckCode()
    {
        var log = GameLog.Create(Difficulty.Level5, Player.Two, [3, 4, 2, 0, 6, 6]);

        Assert.Equal(log, GameLog.Parse(log.ToCode()));
    }

    [Fact]
    public void ToCode_WithoutTheCheckCode_OmitsIt()
    {
        var log = GameLog.Create(Difficulty.Level3, Player.One, [3, 4, 2]);

        Assert.Equal("L3H:2 3a4g", log.ToCode(includeCheckCode: false));
        Assert.Equal("L3H:2 3a4g 4i", log.ToCode());
    }

    [Fact]
    public void Code_WithoutTheCheckCode_RoundTripsThroughParse()
    {
        var log = GameLog.Create(Difficulty.Level5, Player.Two, [3, 4, 2, 0, 6, 6]);

        Assert.Equal(log, GameLog.Parse(log.ToCode(includeCheckCode: false)));
    }

    [Fact]
    public void Parse_AcceptsLegacyCodesWithoutACheckCode()
    {
        // Codes written before check codes existed carry none and still load.
        var log = GameLog.Parse("L3H:2 3a4g");

        Assert.Equal(new[] { 3, 4, 2 }, log.Moves);
    }

    [Fact]
    public void Parse_VerifiesTheCheckCodeIgnoringCaseAndWhitespace()
    {
        var log = GameLog.Parse(" l3h:2  3A4G 4I ");

        Assert.Equal(new[] { 3, 4, 2 }, log.Moves);
    }

    [Theory]
    [InlineData("L3H:2 3b4g 4i")] // One character of a group mistyped (the group itself is still valid).
    [InlineData("L3H:2 9b4g 4i")] // A first character mistyped, even though the group then overflows.
    [InlineData("L3H:2 3a4g 4j")] // The check code itself mistyped.
    [InlineData("L3H:2 3a4g 4z")] // The check code itself mistyped.
    public void Parse_RejectsMistypedMoves_WhenTheCheckCodeDoesNotMatch(string code)
    {
        var ex = Assert.Throws<InvalidGameLogException>(() => GameLog.Parse(code));

        Assert.Contains("check code", ex.Message);
        Assert.Contains("mistyped", ex.Message);
    }

    [Fact]
    public void Parse_RejectsAnAdjacentSwap_WhenTheCheckCodeDoesNotMatch()
    {
        // "1j2r" retyped as "12jr": every group stays structurally valid, so only
        // the check code can catch the transposition.
        var ex = Assert.Throws<InvalidGameLogException>(
            () => GameLog.Parse("L4A:2 37kt 12jr 2xje 1n2y 5307 5m7k 5e"));

        Assert.Contains("check code", ex.Message);
    }

    [Fact]
    public void Parse_RejectsADeletedGroup_WhenTheCheckCodeDoesNotMatch()
    {
        // The first group dropped; the remaining groups are valid, so the check catches it.
        var ex = Assert.Throws<InvalidGameLogException>(
            () => GameLog.Parse("L4A:2 1j2r 2xje 1n2y 5307 5m7k 5e"));

        Assert.Contains("check code", ex.Message);
    }

    [Fact]
    public void Parse_RejectsACheckCodeWithoutAnyMoves()
    {
        var ex = Assert.Throws<InvalidGameLogException>(() => GameLog.Parse("L3H:2 4i"));

        Assert.Contains("check code", ex.Message);
    }

    [Fact]
    public void Parse_DoesNotCoverTheHeaderWithTheCheckCode()
    {
        // The check covers the move groups only; the header is validated by its structure.
        var log = GameLog.Parse("L4A:2 3a4g 4i");

        Assert.Equal(Difficulty.Level4, log.Level);
        Assert.Equal(Player.Two, log.FirstPlayer);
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
        var log = GameLog.Parse("L1H:2 2ycx 270g");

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
        var parts = log.ToCode().Split(' ');

        Assert.Equal("L3H:2", parts[0]);
        Assert.Equal(4, log.Moves.Count);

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