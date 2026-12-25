namespace Connect4.Game.Tests;

public class AiTests
{
    public static TheoryData<Difficulty> AllDifficulties => new()
    {
        Difficulty.Level1,
        Difficulty.Level2,
        Difficulty.Level3,
        Difficulty.Level4,
        Difficulty.Level5,
    };

    // Level 1 plays uniformly at random and cannot reliably find wins.
    public static TheoryData<Difficulty> WinTakingDifficulties => new()
    {
        Difficulty.Level2,
        Difficulty.Level3,
        Difficulty.Level4,
        Difficulty.Level5,
    };

    [Theory]
    [MemberData(nameof(AllDifficulties))]
    public void ChooseMove_FromEmptyBoard_ReturnsValidColumn(Difficulty difficulty)
    {
        var ai = new AiPlayer(Player.One, difficulty, new Random(42));

        var move = ai.ChooseMove(new Board());

        Assert.InRange(move, 0, Board.Columns - 1);
    }

    [Theory]
    [MemberData(nameof(AllDifficulties))]
    public void ChooseMove_NeverPlaysAFullColumn(Difficulty difficulty)
    {
        // Column 0 is completely filled.
        var board = Boards.FromDiagram(
            "x......",
            "o......",
            "x......",
            "o......",
            "x......",
            "o......");

        var move = new AiPlayer(Player.One, difficulty, new Random(42)).ChooseMove(board);

        Assert.InRange(move, 1, Board.Columns - 1);
    }

    [Fact]
    public void ChooseMove_OnFullBoard_Throws()
    {
        var ai = new AiPlayer(Player.One, Difficulty.Level3);

        Assert.Throws<InvalidOperationException>(() => ai.ChooseMove(Boards.Full()));
    }

    [Fact]
    public void Constructor_WithoutPlayer_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AiPlayer(Player.None));
    }

    [Theory]
    [InlineData(Difficulty.Level1)]
    [InlineData(Difficulty.Level2)]
    public void SeededAi_IsDeterministic(Difficulty difficulty)
    {
        var board = new Board();

        var first = new AiPlayer(Player.One, difficulty, new Random(7)).ChooseMove(board);
        var second = new AiPlayer(Player.One, difficulty, new Random(7)).ChooseMove(board);

        Assert.Equal(first, second);
    }

    [Fact]
    public void ChooseMove_DoesNotModifyTheBoard()
    {
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxx....");

        var before = Snapshot(board);
        new AiPlayer(Player.One, Difficulty.Level4).ChooseMove(board);
        var after = Snapshot(board);

        Assert.Equal(before, after);
    }

    [Fact]
    public void Level1_SpreadsAcrossEveryColumn()
    {
        var seen = new HashSet<int>();
        for (var seed = 0; seed < 200; seed++)
        {
            seen.Add(new AiPlayer(Player.One, Difficulty.Level1, new Random(seed)).ChooseMove(new Board()));
        }

        Assert.Equal(Enumerable.Range(0, Board.Columns).ToList(), seen.OrderBy(column => column).ToList());
    }

    [Theory]
    [MemberData(nameof(WinTakingDifficulties))]
    public void Ai_TakesAnImmediateWin(Difficulty difficulty)
    {
        // One wins by playing column 3 of the bottom row.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "xxx...o");

        var move = new AiPlayer(Player.One, difficulty, new Random(1)).ChooseMove(board);

        Assert.Equal(3, move);
    }

    [Theory]
    [InlineData(Difficulty.Level3)]
    [InlineData(Difficulty.Level4)]
    [InlineData(Difficulty.Level5)]
    public void DeepAi_BlocksAGapThreat(Difficulty difficulty)
    {
        // Red owns (0,3), (0,5) and (0,6): playing (0,4) completes four in a row
        // on the bottom row. Yellow has no immediate win of its own, so blocking
        // column 4 is forced. Level 5 regression: an iterative-deepening iteration
        // that runs out of node budget mid-search returns truncated scores, and
        // those used to override the previous iteration's correct result — level 5
        // then stacked column 3 instead of blocking.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            "..o....",
            "..xo...",
            "..oo...",
            "..ox.xx");

        var move = new AiPlayer(Player.Two, difficulty).ChooseMove(board);

        Assert.Equal(4, move);
    }

    [Theory]
    [InlineData(Difficulty.Level3)]
    [InlineData(Difficulty.Level4)]
    [InlineData(Difficulty.Level5)]
    public void DeepAi_BlocksAGapThreat_NearACentreStack(Difficulty difficulty)
    {
        // Yellow to move: Red owns (0,3), (0,5) and (0,6) and threatens to win
        // at (0,4); Yellow has no immediate win of its own. Before the
        // alpha-beta window-overflow fix, the first root move tried (the centre
        // column, centre-first order) was searched with a collapsed window and
        // returned an inflated score that outranked the block: Levels 3 and 4
        // played column 3 and lost to (0,4). Position found by random search.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            "..xo.oo",
            "xxox.xx");

        var move = new AiPlayer(Player.Two, difficulty).ChooseMove(board);

        Assert.Equal(4, move);
    }

    [Theory]
    [InlineData(Difficulty.Level3)]
    [InlineData(Difficulty.Level4)]
    [InlineData(Difficulty.Level5)]
    public void DeepAi_BlocksAnImmediateOpponentWin(Difficulty difficulty)
    {
        // Two threatens four in a row on the bottom row; One must block at column 3.
        var board = Boards.FromDiagram(
            ".......",
            ".......",
            ".......",
            ".......",
            ".......",
            "ooo....");

        var move = new AiPlayer(Player.One, difficulty).ChooseMove(board);

        Assert.Equal(3, move);
    }

    [Theory]
    [InlineData(Difficulty.Level1)]
    [InlineData(Difficulty.Level2)]
    [InlineData(Difficulty.Level3)]
    [InlineData(Difficulty.Level4)]
    public void AiVersusAi_FinishesWithAValidTerminalState(Difficulty difficulty)
    {
        var game = AiGames.PlaySeededGame(difficulty, difficulty, seedOne: 5, seedTwo: 6);

        Assert.InRange(game.MoveCount, 1, Board.Rows * Board.Columns);

        if (game.State == GameState.Won)
        {
            Assert.NotNull(game.WinningLine);
            Assert.Equal(4, game.WinningLine!.Count);
            foreach (var position in game.WinningLine)
            {
                Assert.Equal(game.Winner, game.Board.GetCell(position.Row, position.Column));
            }
        }
        else
        {
            Assert.Equal(GameState.Draw, game.State);
            Assert.Equal(42, game.MoveCount);
            Assert.True(game.Board.IsFull());
            Assert.Equal(Player.None, game.Winner);
        }
    }

    private static Player[] Snapshot(Board board)
    {
        var cells = new Player[Board.Rows * Board.Columns];
        for (var row = 0; row < Board.Rows; row++)
        {
            for (var column = 0; column < Board.Columns; column++)
            {
                cells[row * Board.Columns + column] = board.GetCell(row, column);
            }
        }

        return cells;
    }
}