namespace Connect4.Game;

/// <summary>
/// A compact, transferable description of a game: the AI level, who moved first,
/// and every column played in order. Replaying the moves reconstructs the exact
/// position, the player to move, and the outcome — and a game that is not over
/// can simply be continued.
/// </summary>
/// <remarks>
/// Two code formats share the header <c>L&lt;level&gt;&lt;H|A&gt;</c>, where <c>L3</c> is the
/// AI difficulty level (1–5) and <c>H</c>/<c>A</c> marks who moved first — the human
/// (<see cref="Player.One"/>) or the AI (<see cref="Player.Two"/>). Players alternate
/// strictly, so the header alone is enough to attribute every move.
/// <list type="bullet">
/// <item><description><b>Decimal (version 1)</b> — <c>L&lt;level&gt;&lt;H|A&gt; &lt;moves&gt;</c>,
/// e.g. <c>L3H 453</c>. Each move is a single digit numbered 1–7 (left to right, as on
/// the board), so <c>0</c> is never a valid move. This format carries no version marker;
/// a code without one is read as decimal.</description></item>
/// <item><description><b>Bitstream (version 2)</b> — <c>L&lt;level&gt;&lt;H|A&gt;:2 &lt;groups&gt;</c>,
/// e.g. <c>L3H:2 3a4g 9x2f</c>. The <c>:2</c> marker selects this compact format: moves
/// are packed as a bitstream in base36, each move taking three bits (the column numbered
/// 1–7), six moves per group written as four zero-padded base36 characters, groups
/// separated by spaces so the code stays easy to read and retype. The final group is
/// padded with zero bits (move value 0), which can never be a real move.</description></item>
/// </list>
/// Parsing is case-insensitive and ignores whitespace.
/// </remarks>
public sealed class GameLog
{
    private const int FormatVersion = 2;
    private const int BitsPerMove = 3;
    private const int MovesPerGroup = 6; // 6 moves × 3 bits = 18 bits …
    private const int CharsPerGroup = 4; // … in 4 base36 characters (zero-padded).
    private const int GroupValueLimit = 1 << (BitsPerMove * MovesPerGroup);

    private static readonly char[] Base36Digits = "0123456789abcdefghijklmnopqrstuvwxyz".ToCharArray();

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

    /// <summary>The columns played (zero-based, as <see cref="Game.Play"/> takes), in order.</summary>
    public IReadOnlyList<int> Moves { get; }

    /// <summary>Captures <paramref name="game"/>'s current state at <paramref name="level"/>.</summary>
    public static GameLog FromGame(Game game, Difficulty level)
    {
        ArgumentNullException.ThrowIfNull(game);
        return Create(level, game.FirstPlayer, game.Moves);
    }

    /// <summary>
    /// Builds a log from explicit columns (zero-based, as <see cref="Game.Play"/> takes).
    /// Useful in tests and tooling; normal play goes through <see cref="FromGame"/>.
    /// </summary>
    /// <exception cref="InvalidGameLogException">Thrown when a column is outside the board or there are too many moves.</exception>
    public static GameLog Create(Difficulty level, Player firstPlayer, IReadOnlyList<int> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        if (firstPlayer is not (Player.One or Player.Two))
        {
            throw new ArgumentOutOfRangeException(nameof(firstPlayer), firstPlayer, "Only One and Two can start.");
        }

        foreach (var column in columns)
        {
            if (column is < 0 or >= Board.Columns)
            {
                throw new InvalidGameLogException($"Column {column} is outside the board (0 to {Board.Columns - 1}).");
            }
        }

        if (columns.Count > Board.Rows * Board.Columns)
        {
            throw new InvalidGameLogException($"A game has at most {Board.Rows * Board.Columns} moves.");
        }

        return new GameLog(level, firstPlayer, [.. columns]);
    }

    /// <summary>
    /// The compact bitstream code for this game, e.g. <c>L3H:2 3a4g 9x2f</c>.
    /// For the human-readable decimal form see <see cref="ToDecimalCode"/>.
    /// </summary>
    public string ToCode()
    {
        var header = $"L{(int)Level}{(FirstPlayer == Player.One ? 'H' : 'A')}:{FormatVersion}";
        if (Moves.Count == 0)
        {
            return header;
        }

        var groups = new List<string>((Moves.Count + MovesPerGroup - 1) / MovesPerGroup);
        for (var start = 0; start < Moves.Count; start += MovesPerGroup)
        {
            var value = 0;
            for (var i = 0; i < MovesPerGroup; i++)
            {
                value <<= BitsPerMove;
                var column = start + i < Moves.Count ? Moves[start + i] : -1;
                value |= column + 1; // Move values are 1-based; 0 means padding.
            }

            groups.Add(ToBase36(value));
        }

        return header + " " + string.Join(' ', groups);
    }

    /// <summary>
    /// The human-readable decimal code for this game, e.g. <c>L3H 453</c>: one digit
    /// per move, numbered 1 to 7 (left to right, as on the board), so <c>0</c> never
    /// appears. The code carries no version marker and is therefore read as decimal.
    /// </summary>
    public string ToDecimalCode()
    {
        var header = $"L{(int)Level}{(FirstPlayer == Player.One ? 'H' : 'A')}";
        if (Moves.Count == 0)
        {
            return header;
        }

        var digits = new char[Moves.Count];
        for (var i = 0; i < Moves.Count; i++)
        {
            digits[i] = (char)('1' + Moves[i]);
        }

        return header + " " + new string(digits);
    }

    /// <summary>
    /// Parses a code produced by <see cref="ToCode"/> or <see cref="ToDecimalCode"/>.
    /// Case and whitespace are ignored. A header without a version marker is read as
    /// the decimal format; <c>:2</c> selects the bitstream format.
    /// </summary>
    /// <exception cref="InvalidGameLogException">Thrown when the code is malformed or uses an unsupported format.</exception>
    public static GameLog Parse(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        var trimmed = code.Trim();
        var space = trimmed.IndexOf(' ');
        var header = space < 0 ? trimmed : trimmed[..space];
        var body = space < 0 ? "" : trimmed[(space + 1)..];

        var upper = header.ToUpperInvariant();
        var isHeader = upper.Length >= 3 && upper[0] == 'L' && upper[1] is >= '1' and <= '5' && upper[2] is 'H' or 'A';
        if (!isHeader)
        {
            throw new InvalidGameLogException(
                $"A game code starts with 'L', the level (1 to 5), and who moves first ('H' or 'A'), e.g. 'L3H' or 'L3H:2'. Got: '{code}'.");
        }

        bool bitstream;
        if (upper.Length == 3)
        {
            bitstream = false; // No version marker: the plain decimal format.
        }
        else if (upper.Length == 5 && upper[3] == ':' && upper[4] == (char)('0' + FormatVersion))
        {
            bitstream = true;
        }
        else
        {
            throw new InvalidGameLogException(
                $"This code uses an unsupported format; expected 'L<level><H|A> <decimal moves>' or 'L<level><H|A>:{FormatVersion} <base36 groups>', e.g. 'L3H 453' or 'L3H:2 3a4g'. Got: '{code}'.");
        }

        var moves = bitstream ? ParseBitstreamMoves(body, code) : ParseDecimalMoves(body, code);

        if (moves.Count > Board.Rows * Board.Columns)
        {
            throw new InvalidGameLogException($"A game has at most {Board.Rows * Board.Columns} moves. Got: '{code}'.");
        }

        var level = (Difficulty)(upper[1] - '0');
        var firstPlayer = upper[2] == 'H' ? Player.One : Player.Two;

        return new GameLog(level, firstPlayer, moves);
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

    private static string ToBase36(int value)
    {
        var chars = new char[CharsPerGroup];
        for (var i = CharsPerGroup - 1; i >= 0; i--)
        {
            chars[i] = Base36Digits[value % 36];
            value /= 36;
        }

        return new string(chars);
    }

    private static int FromBase36(string text, string code)
    {
        var value = 0;
        foreach (var c in text.ToUpperInvariant())
        {
            var digit = c switch
            {
                >= '0' and <= '9' => c - '0',
                >= 'A' and <= 'Z' => c - 'A' + 10,
                _ => throw new InvalidGameLogException(
                    $"'{c}' is not a base36 digit (0-9, a-z). Got: '{code}'."),
            };

            value = value * 36 + digit;
        }

        if (value >= GroupValueLimit)
        {
            throw new InvalidGameLogException(
                $"Group '{text}' encodes more than {MovesPerGroup} moves; its value must stay below {GroupValueLimit}. Got: '{code}'.");
        }

        return value;
    }

    private static List<int> ParseDecimalMoves(string body, string code)
    {
        var moves = new List<int>();
        foreach (var c in body)
        {
            if (char.IsWhiteSpace(c))
            {
                continue;
            }

            if (c is < '1' or > '7')
            {
                throw new InvalidGameLogException(c switch
                {
                    '0' => $"'0' is not a valid move; columns are numbered 1 to {Board.Columns}, not 0 to {Board.Columns - 1}. Got: '{code}'.",
                    _ => $"'{c}' is not a valid move; expected the digits 1 to {Board.Columns}. Got: '{code}'.",
                });
            }

            moves.Add(c - '1');
        }

        return moves;
    }

    private static List<int> ParseBitstreamMoves(string body, string code)
    {
        var moves = new List<int>();
        var groupTexts = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        for (var g = 0; g < groupTexts.Length; g++)
        {
            if (groupTexts[g].Length != CharsPerGroup)
            {
                throw new InvalidGameLogException(
                    $"Group {g + 1} must be exactly {CharsPerGroup} base36 characters. Got: '{code}'.");
            }

            var value = FromBase36(groupTexts[g], code);
            var isLast = g == groupTexts.Length - 1;

            // Trailing zero 3-bit groups are padding; a real move is never 0.
            var padding = 0;
            while (padding < MovesPerGroup && value % 8 == 0)
            {
                value /= 8;
                padding++;
            }

            if (!isLast && padding > 0)
            {
                throw new InvalidGameLogException($"Group {g + 1} is padded but the game is not over. Got: '{code}'.");
            }

            var count = MovesPerGroup - padding;
            if (count == 0)
            {
                throw new InvalidGameLogException($"Group {g + 1} holds no moves. Got: '{code}'.");
            }

            for (var i = 0; i < count; i++)
            {
                var move = (value >> (BitsPerMove * (count - 1 - i))) & 7;
                if (move == 0)
                {
                    throw new InvalidGameLogException(
                        $"Group {g + 1} contains a zero move value, which is reserved for padding. Got: '{code}'.");
                }

                moves.Add(move - 1);
            }
        }

        return moves;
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