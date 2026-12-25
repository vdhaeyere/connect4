namespace Connect4.Game;

/// <summary>The two players in a game of Connect 4.</summary>
public enum Player
{
    None = 0,
    One = 1,
    Two = 2,
}

/// <summary>Helpers for <see cref="Player"/>.</summary>
public static class PlayerExtensions
{
    /// <summary>Returns the other player.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="player"/> is not <see cref="Player.One"/> or <see cref="Player.Two"/>.</exception>
    public static Player Opponent(this Player player) => player switch
    {
        Player.One => Player.Two,
        Player.Two => Player.One,
        _ => throw new ArgumentOutOfRangeException(nameof(player), player, "Only One and Two have an opponent."),
    };
}