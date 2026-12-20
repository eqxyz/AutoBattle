using AutoBattler.Cards;
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;

namespace AutoBattler.Cards.Tests;

internal static class TestData
{
    public const string ThreeCards = """
        { "cards": [
          { "id": "warrior", "name": "Warrior", "health": 100, "damage": 20, "ability": { "type": "armor",  "value": 5 } },
          { "id": "archer",  "name": "Archer",  "health": 60,  "damage": 30, "ability": { "type": "sniper", "value": 15 } },
          { "id": "tank",    "name": "Tank",    "health": 180, "damage": 10, "ability": { "type": "thorns", "value": 5 } }
        ] }
        """;

    public static CardProvider Cards() => CardProvider.FromJson(ThreeCards);

    public static Card MakeCard(string id = "c", int health = 100, int damage = 10, string type = "armor", int value = 5) =>
        new(id, "Card " + id, health, damage, new AbilityData(type, value));

    public static Unit MakeUnit(int id, int health = 100, int damage = 10, string type = "armor", int value = 5)
    {
        Card card = MakeCard("c" + id, health, damage, type, value);
        return new Unit(id, card, AbilityFactory.Create(card.Ability));
    }
}
