namespace Connect4.Game;

/// <summary>The state of a game of Connect 4.</summary>
public enum GameState
{
    InProgress,
    Won,
    Draw,
}

/// <summary>
/// A single game of Connect 4 between two players. One game per instance; use
/// <see cref="NewGame"/> to start the next game with the first player swapped.
/// </summary>
public sealed class Game
{
    private readonly List<int> _moves = [];

    private Game(Player firstPlayer)
    {
        FirstPlayer = firstPlayer;
        CurrentPlayer = firstPlayer;
        State = GameState.InProgress;
        Winner = Player.None;
    }

    /// <summary>The player who made the first move of this game.</summary>
    public Player FirstPlayer { get; }

    /// <summary>
    /// The columns played so far, in order. Players alternate strictly, so this
    /// together with <see cref="FirstPlayer"/> fully describes the game.
    /// </summary>
    public IReadOnlyList<int> Moves => _moves;

    /// <summary>The player to move now.</summary>
    public Player CurrentPlayer { get; private set; }

    /// <summary>The current board position.</summary>
    public Board Board { get; } = new();

    /// <summary>Whether the game is still being played.</summary>
    public GameState State { get; private set; }

    /// <summary>The winner, or <see cref="Player.None"/> when the game is not won.</summary>
    public Player Winner { get; private set; }

    /// <summary>The four winning cells, or <c>null</c> when the game is not won.</summary>
    public IReadOnlyList<Position>? WinningLine { get; private set; }

    /// <summary>The number of discs played so far.</summary>
    public int MoveCount => _moves.Count;

    /// <summary>Starts a new game with <paramref name="firstPlayer"/> moving first.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="firstPlayer"/> is neither One nor Two.</exception>
    public static Game Start(Player firstPlayer)
    {
        if (firstPlayer is not (Player.One or Player.Two))
        {
            throw new ArgumentOutOfRangeException(nameof(firstPlayer), firstPlayer, "Only One and Two can start.");
        }

        return new Game(firstPlayer);
    }

    /// <summary>
    /// Starts the next game with the first player swapped, so players alternate who begins each game.
    /// </summary>
    public Game NewGame() => Start(FirstPlayer.Opponent());

    /// <summary>
    /// Plays <paramref name="column"/> for the current player. The column is chosen by the player;
    /// the disc lands on the lowest free row of that column.
    /// </summary>
    /// <exception cref="GameAlreadyOverException">Thrown when the game has already ended.</exception>
    /// <exception cref="InvalidMoveException">Thrown when the column is outside the board or full.</exception>
    public void Play(int column)
    {
        if (State != GameState.InProgress)
        {
            throw new GameAlreadyOverException($"The game has already ended as {State}.");
        }

        if (column is < 0 or >= Board.Columns)
        {
            throw new InvalidMoveException($"Column must be between 0 and {Board.Columns - 1}.");
        }

        var row = Board.Drop(column, CurrentPlayer);
        _moves.Add(column);

        var line = Board.TryFindWinningLine(row, column);
        if (line is not null)
        {
            State = GameState.Won;
            Winner = CurrentPlayer;
            WinningLine = line;
            return;
        }

        if (Board.IsFull())
        {
            State = GameState.Draw;
            return;
        }

        CurrentPlayer = CurrentPlayer.Opponent();
    }
}