using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Game.Tests;

public class BattleServiceTests
{
    private static TestUnit U(int id, string name, int hp, int dmg, IAbility? ability = null) =>
        new(id, name, hp, dmg, ability);

    private static BattleResult Fight(IReadOnlyList<IUnit> first, IReadOnlyList<IUnit> second) =>
        new BattleService().Fight(first, second);

    [Fact]
    public void OneVsOne_StrongerUnitWins_AndEventsDescribeEveryAttack()
    {
        var a = U(1, "A", 100, 30);
        var b = U(2, "B", 60, 10);

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(BattleSide.First, result.Winner);
        Assert.Equal(BattleSide.Second, result.Loser);
        Assert.Equal(3, result.Events.Count);

        AttackEvent e1 = result.Events[0];
        Assert.Equal(1, e1.Turn);
        Assert.Equal(BattleSide.First, e1.AttackerSide);
        Assert.Equal("A", e1.Attacker.Name);
        Assert.Equal("B", e1.Target.Name);
        Assert.Equal(30, e1.DamageDealt);
        Assert.Equal(30, e1.Target.CurrentHealth);
        Assert.False(e1.TargetDied);

        AttackEvent e2 = result.Events[1];
        Assert.Equal(BattleSide.Second, e2.AttackerSide);
        Assert.Equal(90, e2.Target.CurrentHealth);

        AttackEvent e3 = result.Events[2];
        Assert.True(e3.TargetDied);
        Assert.Equal(0, e3.Target.CurrentHealth);
    }

    [Fact]
    public void Fight_ChangesRealUnitsAndReturnsSurvivors()
    {
        var a = U(1, "A", 100, 30);
        var b = U(2, "B", 60, 10);

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(90, a.CurrentHealth);
        Assert.False(b.IsAlive);
        var survivor = Assert.Single(result.FirstSurvivors);
        Assert.Equal(90, survivor.CurrentHealth);
        Assert.Empty(result.SecondSurvivors);
        Assert.Same(result.FirstSurvivors, result.WinnerSurvivors);
    }

    [Fact]
    public void SecondSideCanWin()
    {
        BattleResult result = Fight(new[] { U(1, "A", 20, 5) }, new[] { U(2, "B", 100, 50) });

        Assert.Equal(BattleSide.Second, result.Winner);
        Assert.Single(result.SecondSurvivors);
        Assert.Empty(result.FirstSurvivors);
    }

    [Fact]
    public void Attackers_AlternateByIndex_FirstSideGoesFirst()
    {
        var first = new[] { U(1, "A1", 100, 10), U(2, "A2", 100, 10) };
        var second = new[] { U(3, "B1", 100, 10), U(4, "B2", 100, 10) };

        BattleResult result = Fight(first, second);

        var names = result.Events.Take(4).Select(e => e.Attacker.Name).ToList();
        Assert.Equal(new[] { "A1", "B1", "A2", "B2" }, names);
    }

    [Fact]
    public void Target_IsFirstLivingEnemy()
    {
        var first = new[] { U(1, "A", 100, 10) };
        var second = new[] { U(2, "B1", 100, 1), U(3, "B2", 100, 1) };

        BattleResult result = Fight(first, second);

        Assert.All(result.Events.Where(e => e.AttackerSide == BattleSide.First).Take(10),
                   e => Assert.Equal("B1", e.Target.Name));
    }

    [Fact]
    public void DeadUnit_DoesNotAttack_AndNextEnemyIsTargeted()
    {
        var a = U(1, "A", 100, 50);
        var b1 = U(2, "B1", 50, 5);
        var b2 = U(3, "B2", 50, 5);

        BattleResult result = Fight(new[] { a }, new[] { b1, b2 });

        Assert.Equal(3, result.Events.Count);
        Assert.Equal("B1", result.Events[0].Target.Name);
        Assert.True(result.Events[0].TargetDied);
        Assert.Equal("B2", result.Events[1].Attacker.Name);
        Assert.Equal("B2", result.Events[2].Target.Name);
        Assert.Equal(BattleSide.First, result.Winner);
    }

    [Fact]
    public void DamageDealt_IsCappedByRemainingHealth()
    {
        BattleResult result = Fight(new[] { U(1, "A", 100, 100) }, new[] { U(2, "B", 30, 1) });

        Assert.Equal(30, result.Events[0].DamageDealt);
    }

    [Fact]
    public void Abilities_AreCalledInOrder_OutgoingIncomingDamagedAttack()
    {
        var calls = new List<string>();
        var a = U(1, "A", 100, 10, new ScriptedAbility("A", calls));
        var b = U(2, "B", 100, 10, new ScriptedAbility("B", calls));

        Fight(new[] { a }, new[] { b });

        Assert.Equal(
            new[] { "A.Outgoing", "B.Incoming", "B.OnDamaged", "A.OnAttack" },
            calls.Take(4));
    }

    [Fact]
    public void OutgoingModifier_ChangesDamage_AndIsReportedAsTriggered()
    {
        var a = U(1, "A", 100, 10, new ScriptedAbility("Boost") { Outgoing = (_, _, d) => d + 15 });
        var b = U(2, "B", 100, 1);

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(25, result.Events[0].DamageDealt);
        Assert.Equal(new[] { "Boost" }, result.Events[0].Triggered);
    }

    [Fact]
    public void IncomingModifier_ReducesDamage_AndIsReportedAsTriggered()
    {
        var a = U(1, "A", 100, 30);
        var b = U(2, "B", 100, 1, new ScriptedAbility("Shield") { Incoming = (_, _, d) => d - 5 });

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(25, result.Events[0].DamageDealt);
        Assert.Equal(new[] { "Shield" }, result.Events[0].Triggered);
    }

    [Fact]
    public void Damage_IsNeverBelowOne_EvenIfAbilityReducesItToZero()
    {
        var a = U(1, "A", 100, 3);
        var b = U(2, "B", 100, 1, new ScriptedAbility("Wall") { Incoming = (_, _, _) => 0 });

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(1, result.Events[0].DamageDealt);
        Assert.Equal(new[] { "Wall" }, result.Events[0].Triggered);
    }

    [Fact]
    public void UnchangedDamage_MeansNoAbilityTriggered()
    {
        BattleResult result = Fight(new[] { U(1, "A", 100, 100) }, new[] { U(2, "B", 10, 1) });

        Assert.Empty(result.Events[0].Triggered);
    }

    [Fact]
    public void DamagedHook_IsNotCalled_WhenTargetDies()
    {
        var calls = new List<string>();
        var a = U(1, "A", 100, 100);
        var b = U(2, "B", 10, 1, new ScriptedAbility("B", calls));

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.DoesNotContain("B.OnDamaged", calls);
        Assert.Single(result.Events);
        Assert.Equal(BattleSide.First, result.Winner);
    }

    [Fact]
    public void ReflectedStrike_CanKillLastAttacker_AndDefenderWins()
    {
        var thorns = new ScriptedAbility("Thorns")
        {
            DamagedStrikes = (owner, attacker) => new[] { new AbilityStrike(attacker, 50) }
        };
        var a = U(1, "A", 10, 10);
        var b = U(2, "B", 100, 1, thorns);

        BattleResult result = Fight(new[] { a }, new[] { b });

        Assert.Equal(BattleSide.Second, result.Winner);
        Assert.Equal(2, result.Events.Count);
        AttackEvent strike = result.Events[1];
        Assert.Equal(AttackKind.AbilityStrike, strike.Kind);
        Assert.Equal("B", strike.Attacker.Name);
        Assert.Equal("A", strike.Target.Name);
        Assert.Equal(BattleSide.Second, strike.AttackerSide);
        Assert.Equal(10, strike.DamageDealt);
        Assert.True(strike.TargetDied);
        Assert.Equal(new[] { "Thorns" }, strike.Triggered);
    }

    [Fact]
    public void BonusStrike_CanKillLastEnemy_AndEndsBattleImmediately()
    {
        var splash = new ScriptedAbility("Splash")
        {
            AttackStrikes = (owner, target, enemies) =>
                enemies.Where(e => e.Id != target.Id).Take(1).Select(e => new AbilityStrike(e, 100)).ToList()
        };
        var a = U(1, "A", 100, 10, splash);
        var b1 = U(2, "B1", 10, 1);
        var b2 = U(3, "B2", 20, 1);

        BattleResult result = Fight(new[] { a }, new[] { b1, b2 });

        Assert.Equal(BattleSide.First, result.Winner);
        Assert.Equal(2, result.Events.Count);
        Assert.Equal(AttackKind.Normal, result.Events[0].Kind);
        Assert.Equal(AttackKind.AbilityStrike, result.Events[1].Kind);
        Assert.Equal("B2", result.Events[1].Target.Name);
        Assert.Equal(20, result.Events[1].DamageDealt);
        Assert.DoesNotContain(result.Events, e => e.Attacker.Name.StartsWith("B"));
    }

    [Fact]
    public void BonusStrike_AgainstDeadTarget_IsSkipped()
    {
        var wasted = new ScriptedAbility("Wasted")
        {
            AttackStrikes = (owner, target, enemies) => new[] { new AbilityStrike(target, 5) }
        };
        var a = U(1, "A", 100, 100, wasted);
        var b1 = U(2, "B1", 10, 1);
        var b2 = U(3, "B2", 1000, 1);

        BattleResult result = Fight(new[] { a }, new[] { b1, b2 });

        Assert.True(result.Events[0].TargetDied);
        Assert.DoesNotContain(
            result.Events,
            e => e.Kind == AttackKind.AbilityStrike && e.Target.Name == "B1");
    }

    [Fact]
    public void BonusStrike_IsDirect_AndIgnoresTargetsDamageModifiers()
    {
        var shield = new ScriptedAbility("Shield") { Incoming = (_, _, _) => 1 };
        var thorns = new ScriptedAbility("Thorns")
        {
            DamagedStrikes = (owner, attacker) => new[] { new AbilityStrike(attacker, 7) }
        };
        var a = U(1, "A", 100, 10, shield);
        var b = U(2, "B", 100, 1, thorns);

        BattleResult result = Fight(new[] { a }, new[] { b });

        AttackEvent strike = result.Events[1];
        Assert.Equal(AttackKind.AbilityStrike, strike.Kind);
        Assert.Equal(7, strike.DamageDealt);
    }

    [Fact]
    public void LongBattle_AlwaysEnds()
    {
        var first = Enumerable.Range(1, 4).Select(i => U(i, "A" + i, 200, 1)).ToList();
        var second = Enumerable.Range(5, 4).Select(i => U(i, "B" + i, 200, 1)).ToList();

        BattleResult result = Fight(first, second);

        Assert.True(result.WinnerSurvivors.Count > 0);
        Assert.True(result.Events.Count > 0);
    }

    [Fact]
    public void EmptyOrDeadSquads_AreRejected()
    {
        var alive = U(1, "A", 10, 1);
        var dead = U(2, "D", 10, 1);
        dead.TakeDamage(10);

        Assert.Throws<ArgumentException>(() => Fight(Array.Empty<IUnit>(), new[] { alive }));
        Assert.Throws<ArgumentException>(() => Fight(new[] { alive }, new IUnit[] { dead }));
        Assert.Throws<ArgumentNullException>(() => new BattleService().Fight(null!, new[] { alive }));
    }
}
