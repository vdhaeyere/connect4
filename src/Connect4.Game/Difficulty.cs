namespace Connect4.Game;

/// <summary>
/// AI strength levels, from mostly random (<see cref="Level1"/>) to near-perfect (<see cref="Level5"/>).
/// </summary>
public enum Difficulty
{
    /// <summary>Picks a uniformly random valid column.</summary>
    Level1 = 1,

    /// <summary>Takes an immediate win when possible, otherwise plays randomly.</summary>
    Level2 = 2,

    /// <summary>Minimax search three plies deep.</summary>
    Level3 = 3,

    /// <summary>Alpha-beta search five plies deep.</summary>
    Level4 = 4,

    /// <summary>
    /// Iterative-deepening alpha-beta search, up to eleven plies with a node budget — near-perfect play.
    /// </summary>
    Level5 = 5,
}