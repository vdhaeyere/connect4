namespace Connect4.Game.Tests;

public class PlayerTests
{
    [Fact]
    public void Opponent_ReturnsTheOtherPlayer()
    {
        Assert.Equal(Player.Two, Player.One.Opponent());
        Assert.Equal(Player.One, Player.Two.Opponent());
    }

    [Fact]
    public void Opponent_WithoutPlayer_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Player.None.Opponent());
    }
}