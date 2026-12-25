namespace Connect4.Game;

/// <summary>
/// A computer opponent for a given <see cref="Player"/> and <see cref="Difficulty"/>.
/// <para>
/// The AI is deterministic for a given board and difficulty. Levels 1 and 2 involve randomness,
/// which is drawn from an injectable <see cref="Random"/> so tests can reproduce moves exactly.
/// </para>
/// </summary>
public sealed class AiPlayer
{
    private readonly Player _player;
    private readonly Random _random;
    private readonly Search _search = new();

    /// <summary>Creates an AI for <paramref name="player"/> playing at <paramref name="difficulty"/>.</summary>
    /// <param name="player">The player the AI controls.</param>
    /// <param name="difficulty">The strength level.</param>
    /// <param name="random">Optional random source for the random-based levels; a fresh one is used when omitted.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="player"/> is neither One nor Two.</exception>
    public AiPlayer(Player player, Difficulty difficulty = Difficulty.Level3, Random? random = null)
    {
        if (player is not (Player.One or Player.Two))
        {
            throw new ArgumentOutOfRangeException(nameof(player), player, "Only One and Two can play.");
        }

        Player = player;
        Difficulty = difficulty;
        _random = random ?? new Random();
    }

    /// <summary>The player the AI controls.</summary>
    public Player Player { get; }

    /// <summary>The strength level the AI plays at.</summary>
    public Difficulty Difficulty { get; }

    /// <summary>
    /// Returns the column (0-6) the AI will play on <paramref name="board"/>.
    /// The board is not modified.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the board is full.</exception>
    public int ChooseMove(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        return _search.FindMove(board.Clone(), Player, Difficulty, _random);
    }
}