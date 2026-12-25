namespace Connect4.Game;

/// <summary>
/// A compact, transferable description of a game: the AI level, who moved first,
/// and every column played in order. Replaying the moves reconstructs the exact
/// position, the player to move, and the outcome — and a game that is not over
/// can simply be continued.
/// </summary>
/// <remarks>
/// The code format is <c>L&lt;level&gt;&lt;H|A&gt; &lt;moves&gt;</c>, for example
/// <c>L3H 3423150</c>: a level-3 game in which the human (<see cref="Player.One"/>)
/// moved first and the columns played, in order, were 3, 4, 2, 3, 1, 5 and 0.
/// Columns are zero-based, as accepted by <see cref="Game.Play"/>, and the AI
/// (<see cref="Player.Two"/>) opening the game is marked <c>A</c>. Players
/// alternate strictly, so knowing who opened is enough to attribute every move.
/// Parsing ignores case and whitespace.
/// </remarks>
public sealed class GameLog
{
    private GameLog(Difficulty level, Player firstPlayer, IReadOnlyList<int> moves)
    {
        Level = level;
        FirstPlayer = firstPlayer;
        Moves = moves;
    }

    /// <summary>The AI difficulty the game is played (or was played) at.</summary>
    public Difficulty Level { get; }

    /// <summary>The player who made the first move.</summary>
    public Player FirstPlayer { get; }

    /// <summary>The columns played, in order.</summary>
    public IReadOnlyList<int> Moves { get; }

    /// <summary>Captures <paramref name="game"/>'s current state at <paramref name="level"/>.</summary>
    public static GameLog FromGame(Game game, Difficulty level)
    {
        ArgumentNullException.ThrowIfNull(game);
        return new GameLog(level, game.FirstPlayer, [.. game.Moves]);
    }

    /// <summary>The compact code for this game, e.g. <c>L3H 3423150</c>.</summary>
    public string ToCode()
    {
        var header = $"L{(int)Level}{(FirstPlayer == Player.One ? 'H' : 'A')}";
        return Moves.Count == 0
            ? header
            : header + " " + string.Create(Moves.Count, Moves, static (span, moves) =>
            {
                for (var i = 0; i < moves.Count; i++)
                {
                    span[i] = (char)('0' + moves[i]);
                }
            });
    }

    /// <summary>
    /// Parses a code produced by <see cref="ToCode"/>. Case and whitespace are ignored.
    /// </summary>
    /// <exception cref="InvalidGameLogException">Thrown when the code is malformed.</exception>
    public static GameLog Parse(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var text = new string(code.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();

        if (text.Length < 3 || text[0] != 'L')
        {
            throw new InvalidGameLogException($"A game code starts with 'L', the level, and who moves first, e.g. 'L3H 4231506'. Got: '{code}'.");
        }

        if (text[1] is not ('1' or '2' or '3' or '4' or '5'))
        {
            throw new InvalidGameLogException($"The level must be a digit between 1 and 5. Got: '{code}'.");
        }

        var firstPlayer = text[2] switch
        {
            'H' => Player.One,
            'A' => Player.Two,
            _ => throw new InvalidGameLogException($"Expected 'H' (human first) or 'A' (AI first) after the level. Got: '{code}'.")
        };

        var moves = new List<int>(text.Length);
        for (var i = 3; i < text.Length; i++)
        {
            if (text[i] is not (>= '0' and <= '6'))
            {
                throw new InvalidGameLogException($"Move {i - 2} must be a digit between 0 and {Board.Columns - 1}. Got: '{code}'.");
            }

            moves.Add(text[i] - '0');
        }

        if (moves.Count > Board.Rows * Board.Columns)
        {
            throw new InvalidGameLogException($"A game has at most {Board.Rows * Board.Columns} moves. Got: '{code}'.");
        }

        return new GameLog((Difficulty)(text[1] - '0'), firstPlayer, moves);
    }

    /// <summary>
    /// Replays the recorded moves into a fresh game, validating each one. The result is
    /// the exact position the code describes: in progress, won, or drawn — ready to be
    /// continued when the game is not over.
    /// </summary>
    /// <exception cref="InvalidGameLogException">Thrown when a recorded move cannot be played.</exception>
    public Game Replay()
    {
        var game = Game.Start(FirstPlayer);

        for (var i = 0; i < Moves.Count; i++)
        {
            try
            {
                game.Play(Moves[i]);
            }
            catch (Connect4Exception ex)
            {
                throw new InvalidGameLogException($"Move {i + 1} (column {Moves[i]}) cannot be played: {ex.Message}");
            }
        }

        return game;
    }

    /// <inheritdoc cref="object.ToString"/>
    public override string ToString() => ToCode();

    /// <inheritdoc cref="object.Equals(object)"/>
    public override bool Equals(object? obj) =>
        obj is GameLog other &&
        Level == other.Level &&
        FirstPlayer == other.FirstPlayer &&
        Moves.SequenceEqual(other.Moves);

    /// <inheritdoc cref="object.GetHashCode"/>
    public override int GetHashCode() => HashCode.Combine(Level, FirstPlayer);
}