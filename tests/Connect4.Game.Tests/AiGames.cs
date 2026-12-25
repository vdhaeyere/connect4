namespace Connect4.Game.Tests;

/// <summary>Plays complete AI-versus-AI games for tests.</summary>
internal static class AiGames
{
    /// <summary>
    /// Plays a full game with seeded AI players. <paramref name="seedOne"/> feeds the AI for
    /// <see cref="Player.One"/> and <paramref name="seedTwo"/> feeds the AI for the other player,
    /// so games are reproducible.
    /// </summary>
    public static Game PlaySeededGame(Difficulty difficultyOne, Difficulty difficultyTwo, int seedOne, int seedTwo, Player first = Player.One)
    {
        var game = Game.Start(first);
        var aiOne = new AiPlayer(Player.One, difficultyOne, new Random(seedOne));
        var aiTwo = new AiPlayer(first.Opponent(), difficultyTwo, new Random(seedTwo));

        var guard = 0;
        while (game.State == GameState.InProgress)
        {
            var ai = game.CurrentPlayer == Player.One ? aiOne : aiTwo;
            game.Play(ai.ChooseMove(game.Board));

            if (++guard > Board.Rows * Board.Columns)
            {
                throw new InvalidOperationException("The game did not finish within 42 moves.");
            }
        }

        return game;
    }
}