using AutoBattler.Cards;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class CardProviderTests
{
    private static string One(string id = "a", string name = "A", int hp = 10, int dmg = 1,
                              string type = "armor", int value = 1) =>
        "{ \"cards\": [ { \"id\": \"" + id + "\", \"name\": \"" + name + "\", \"health\": " + hp +
        ", \"damage\": " + dmg + ", \"ability\": { \"type\": \"" + type + "\", \"value\": " + value + " } } ] }";

    [Fact]
    public void FromJson_LoadsAllCardsWithTheirValues()
    {
        CardProvider provider = TestData.Cards();

        Assert.Equal(3, provider.GetAll().Count);
        Card archer = provider.GetById("archer");
        Assert.Equal("Archer", archer.Name);
        Assert.Equal(60, archer.Health);
        Assert.Equal(30, archer.Damage);
        Assert.Equal("sniper", archer.Ability.Type);
        Assert.Equal(15, archer.Ability.Value);
    }

    [Fact]
    public void GetById_IgnoresCase()
    {
        Assert.Equal("warrior", TestData.Cards().GetById("WARRIOR").Id);
    }

    [Fact]
    public void GetById_UnknownId_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => TestData.Cards().GetById("dragon"));
    }

    [Fact]
    public void FromJson_DuplicateIds_Throws()
    {
        string json = """
            { "cards": [
              { "id": "a", "name": "A", "health": 10, "damage": 1, "ability": { "type": "armor", "value": 1 } },
              { "id": "A", "name": "B", "health": 10, "damage": 1, "ability": { "type": "armor", "value": 1 } }
            ] }
            """;
        var ex = Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(json));
        Assert.Contains("повторяется", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void FromJson_HealthMustBePositive(int health)
    {
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(One(hp: health)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void FromJson_DamageMustBePositive(int damage)
    {
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(One(dmg: damage)));
    }

    [Fact]
    public void FromJson_UnknownAbilityType_Throws()
    {
        var ex = Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(One(type: "fireball")));
        Assert.Contains("fireball", ex.Message);
    }

    [Fact]
    public void FromJson_AbilityValueMustBePositive()
    {
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(One(value: 0)));
    }

    [Fact]
    public void FromJson_MissingAbility_Throws()
    {
        string json = "{ \"cards\": [ { \"id\": \"a\", \"name\": \"A\", \"health\": 10, \"damage\": 1 } ] }";
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson(json));
    }

    [Fact]
    public void FromJson_BrokenJson_ThrowsConfigurationException()
    {
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson("{ not json"));
    }

    [Fact]
    public void FromJson_EmptyList_Throws()
    {
        Assert.Throws<ConfigurationException>(() => CardProvider.FromJson("{ \"cards\": [] }"));
    }

    [Fact]
    public void LoadFromFile_MissingFile_Throws()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        Assert.Throws<ConfigurationException>(() => CardProvider.LoadFromFile(path));
    }

    [Fact]
    public void LoadFromFile_ReadsRealFile()
    {
        string path = Path.Combine(Path.GetTempPath(), "cards-" + Guid.NewGuid() + ".json");
        File.WriteAllText(path, TestData.ThreeCards);
        try
        {
            Assert.Equal(3, CardProvider.LoadFromFile(path).GetAll().Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void GetAvailableFor_ReturnsOnlyAllowedCards()
    {
        var level = new LevelInfo(1, "L", 2, 30, 5, new[] { "warrior", "tank" });

        var ids = TestData.Cards().GetAvailableFor(level).Select(c => c.Id).ToList();

        Assert.Equal(new[] { "warrior", "tank" }, ids);
    }

    [Fact]
    public void GetAvailableFor_NoRestrictions_ReturnsAllCards()
    {
        CardProvider provider = TestData.Cards();

        Assert.Equal(3, provider.GetAvailableFor(new LevelInfo(1, "L", 2, 30, 5, null)).Count);
        Assert.Equal(3, provider.GetAvailableFor(new LevelInfo(1, "L", 2, 30, 5, new List<string>())).Count);
    }
}
