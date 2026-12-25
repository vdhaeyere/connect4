namespace Connect4.Game;

/// <summary>Base class for all Connect 4 errors.</summary>
public class Connect4Exception(string message) : Exception(message);

/// <summary>Thrown when a move cannot be played, for example on a full or non-existent column.</summary>
public sealed class InvalidMoveException(string message) : Connect4Exception(message);

/// <summary>Thrown when a move is attempted after the game has already ended.</summary>
public sealed class GameAlreadyOverException(string message) : Connect4Exception(message);

/// <summary>Thrown when a game log code is malformed or contains moves that cannot be replayed.</summary>
public sealed class InvalidGameLogException(string message) : Connect4Exception(message);