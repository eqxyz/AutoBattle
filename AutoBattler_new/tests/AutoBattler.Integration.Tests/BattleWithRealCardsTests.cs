using AutoBattler.Cards;
using AutoBattler.Contracts;
using AutoBattler.Game;
using Xunit;

namespace AutoBattler.Integration.Tests;

public class BattleWithRealCardsTests
{
    private static BattleResult Fight(string firstCardId, string secondCardId)
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);
        var factory = new DeckFactory(cards);
        IDeck first = factory.Create(1);
        IDeck second = factory.Create(1);
        first.Add(cards.GetById(firstCardId));
        second.Add(cards.GetById(secondCardId));
        return new BattleService().Fight(first.CreateSquad(), second.CreateSquad());
    }

    [Fact]
    public void WarriorVsTank_ArmorAndThornsWork_AndWarriorWinsWithTwentyHealth()
    {
        BattleResult result = Fight("warrior", "tank");

        Assert.Equal(BattleSide.First, result.Winner);
        Assert.Equal(25, result.Events.Count);
        Assert.Equal(20, Assert.Single(result.FirstSurvivors).CurrentHealth);
        Assert.Empty(result.SecondSurvivors);

        AttackEvent hit = result.Events[0];
        Assert.Equal("Воин", hit.Attacker.Name);
        Assert.Equal(20, hit.DamageDealt);
        Assert.Equal(160, hit.Target.CurrentHealth);
        Assert.Empty(hit.Triggered);

        AttackEvent thorns = result.Events[1];
        Assert.Equal(AttackKind.AbilityStrike, thorns.Kind);
        Assert.Equal("Танк", thorns.Attacker.Name);
        Assert.Equal("Воин", thorns.Target.Name);
        Assert.Equal(5, thorns.DamageDealt);
        Assert.Equal(95, thorns.Target.CurrentHealth);

        AttackEvent armored = result.Events[2];
        Assert.Equal("Танк", armored.Attacker.Name);
        Assert.Equal(5, armored.DamageDealt);
        Assert.Contains("Броня", armored.Triggered);
        Assert.Equal(90, armored.Target.CurrentHealth);
    }

    [Fact]
    public void ArcherVsRogue_AmbushAndSniperTriggerAtTheRightMoments()
    {
        BattleResult result = Fight("archer", "rogue");

        Assert.Equal(BattleSide.First, result.Winner);
        Assert.Equal(3, result.Events.Count);

        Assert.Equal(30, result.Events[0].DamageDealt);
        Assert.Empty(result.Events[0].Triggered);

        Assert.Equal("Разбойник", result.Events[1].Attacker.Name);
        Assert.Equal(55, result.Events[1].DamageDealt);
        Assert.Contains("Засада", result.Events[1].Triggered);
        Assert.Equal(5, result.Events[1].Target.CurrentHealth);

        Assert.Contains("Снайпер", result.Events[2].Triggered);
        Assert.Equal(25, result.Events[2].DamageDealt);
        Assert.True(result.Events[2].TargetDied);
        Assert.Equal(5, Assert.Single(result.FirstSurvivors).CurrentHealth);
    }

    [Fact]
    public void MageSplash_HitsSecondEnemyRightAfterTheMainAttack()
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);
        var factory = new DeckFactory(cards);
        IDeck first = factory.Restore(1, new[] { "mage" });
        IDeck second = factory.Restore(2, new[] { "warrior", "tank" });

        BattleResult result = new BattleService().Fight(first.CreateSquad(), second.CreateSquad());

        AttackEvent main = result.Events[0];
        Assert.Equal("Маг", main.Attacker.Name);
        Assert.Equal("Воин", main.Target.Name);
        Assert.Equal(AttackKind.Normal, main.Kind);
        Assert.Equal(35, main.DamageDealt);
        Assert.Contains("Броня", main.Triggered);

        AttackEvent splash = result.Events[1];
        Assert.Equal(AttackKind.AbilityStrike, splash.Kind);
        Assert.Equal("Всплеск", splash.Attacker.AbilityName);
        Assert.Equal("Танк", splash.Target.Name);
        Assert.Equal(10, splash.DamageDealt);
        Assert.Equal(170, splash.Target.CurrentHealth);
    }

    [Fact]
    public void EveryPairOfRealCards_FinishesWithAWinnerAndConsistentJournal()
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);

        foreach (Card a in cards.GetAll())
        foreach (Card b in cards.GetAll())
        {
            var factory = new DeckFactory(cards);
            IDeck first = factory.Restore(1, new[] { a.Id });
            IDeck second = factory.Restore(1, new[] { b.Id });

            BattleResult result = new BattleService().Fight(first.CreateSquad(), second.CreateSquad());

            Assert.True(result.WinnerSurvivors.Count == 1, $"{a.Id} vs {b.Id}: winner must survive");
            AttackEvent last = result.Events[^1];
            Assert.True(last.TargetDied, $"{a.Id} vs {b.Id}: last event must be a kill");
            Assert.All(result.Events, e => Assert.True(e.DamageDealt > 0));
        }
    }
}
