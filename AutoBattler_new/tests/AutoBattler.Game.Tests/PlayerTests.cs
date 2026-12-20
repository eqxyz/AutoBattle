using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Game.Tests;

public class PlayerTests
{
    private static Player NewPlayer(int health = 30) => new("Alice", health, new FakeDeck(2, () => 1));

    [Fact]
    public void NewPlayer_HasNameHealthAndDeck()
    {
        Player player = NewPlayer(30);

        Assert.Equal("Alice", player.Name);
        Assert.Equal(30, player.Health);
        Assert.Equal(2, player.Deck.Capacity);
        Assert.True(player.IsAlive);
    }

    [Fact]
    public void TakeDamage_ReducesHealthAndReturnsLostAmount()
    {
        Player player = NewPlayer(30);

        Assert.Equal(12, player.TakeDamage(12));
        Assert.Equal(18, player.Health);
    }

    [Fact]
    public void TakeDamage_MoreThanHealth_ClampsToZeroAndPlayerDies()
    {
        Player player = NewPlayer(10);

        int lost = player.TakeDamage(25);

        Assert.Equal(10, lost);
        Assert.Equal(0, player.Health);
        Assert.False(player.IsAlive);
    }

    [Fact]
    public void TakeDamage_Negative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewPlayer().TakeDamage(-1));
    }

    [Fact]
    public void ToStatus_ReflectsCurrentState()
    {
        Player player = NewPlayer(30);
        player.TakeDamage(5);

        Assert.Equal(new PlayerStatus("Alice", 25), player.ToStatus());
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var deck = new FakeDeck(1, () => 1);

        Assert.Throws<ArgumentException>(() => new Player("  ", 10, deck));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Player("A", -1, deck));
        Assert.Throws<ArgumentNullException>(() => new Player("A", 10, null!));
    }

    [Fact]
    public void Name_IsTrimmed()
    {
        Assert.Equal("Bob", new Player("  Bob ", 10, new FakeDeck(1, () => 1)).Name);
    }
}
