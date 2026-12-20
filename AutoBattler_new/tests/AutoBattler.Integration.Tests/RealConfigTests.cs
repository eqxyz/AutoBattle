using System.Text.Json.Nodes;
using AutoBattler.Cards;
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Integration.Tests;

public class RealConfigTests
{
    [Fact]
    public void RealCardsJson_LoadsFiveCards_EachWithAKnownAbility()
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);

        Assert.Equal(5, cards.GetAll().Count);
        Assert.All(cards.GetAll(), c => Assert.True(AbilityFactory.IsKnown(c.Ability.Type)));
        Assert.Equal("thorns", cards.GetById("tank").Ability.Type);
        Assert.Equal(180, cards.GetById("tank").Health);
    }

    [Fact]
    public void RealLevelsJson_LoadsThreeLevelsWithGrowingSquads()
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);
        LevelProvider levels = LevelProvider.LoadFromFile(RepoPaths.LevelsJson, cards);

        Assert.Equal(new[] { 2, 3, 4 }, levels.GetAll().Select(l => l.SquadSize));
        Assert.Equal(30, levels.GetFirst().StartingHealth);
        Assert.Equal(new[] { "warrior", "archer", "tank" }, cards.GetAvailableFor(levels.GetById(1)).Select(c => c.Id));
        Assert.Equal(5, cards.GetAvailableFor(levels.GetById(2)).Count);
    }

    [Fact]
    public void NewCard_AddedOnlyThroughJson_IsAvailableWithoutChangingCode()
    {
        JsonNode root = JsonNode.Parse(File.ReadAllText(RepoPaths.CardsJson))!;
        root["cards"]!.AsArray().Add(JsonNode.Parse(
            "{ \"id\": \"paladin\", \"name\": \"Paladin\", \"health\": 120, \"damage\": 25, " +
            "\"ability\": { \"type\": \"armor\", \"value\": 10 } }"));

        CardProvider cards = CardProvider.FromJson(root.ToJsonString());

        Assert.Equal(6, cards.GetAll().Count);
        Card paladin = cards.GetById("paladin");
        Assert.Equal(10, paladin.Ability.Value);
        var deck = new DeckFactory(cards).Create(1);
        deck.Add(paladin);
        Assert.Equal("Броня", deck.CreateSquad()[0].Ability.Name);
    }

    [Fact]
    public void NewLevel_AddedOnlyThroughJson_IsPlayableAfterTheLastOne()
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);
        JsonNode root = JsonNode.Parse(File.ReadAllText(RepoPaths.LevelsJson))!;
        root["levels"]!.AsArray().Add(JsonNode.Parse(
            "{ \"id\": 4, \"name\": \"Dragon Lair\", \"squadSize\": 5, \"startingHealth\": 30, " +
            "\"damagePerSurvivor\": 10, \"availableCardIds\": [] }"));

        LevelProvider levels = LevelProvider.FromJson(root.ToJsonString(), cards);

        Assert.Equal(4, levels.GetAll().Count);
        Assert.Equal(4, levels.GetNext(3)!.Id);
        Assert.Null(levels.GetNext(4));
    }
}
