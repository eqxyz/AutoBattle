using AutoBattler.Contracts;
using AutoBattler.Game.Rendering;
using Xunit;

namespace AutoBattler.Game.Tests;

public class BattleConsoleRendererTests
{
    private static UnitSnapshot Snap(string name, int hp, int max, string ability = "None", int id = 1) =>
        new(id, name, hp, max, 10, ability);

    private static (BattleConsoleRenderer Renderer, StringWriter Output) Create()
    {
        var output = new StringWriter();
        return (new BattleConsoleRenderer(output), output);
    }

    [Fact]
    public void ShowAttack_PrintsAttackerTargetDamageAndRemainingHealth()
    {
        var (renderer, output) = Create();

        renderer.ShowAttack(new AttackEvent(1, BattleSide.First, Snap("Warrior", 100, 100), Snap("Archer", 40, 60), 20));

        string text = output.ToString();
        Assert.Contains("[1] Warrior атакует: Archer!", text);
        Assert.Contains("Урон: 20", text);
        Assert.Contains("Archer: здоровье 40/60", text);
        Assert.DoesNotContain("ПОГИБАЕТ", text);
        Assert.DoesNotContain("Способность:", text);
    }

    [Fact]
    public void ShowAttack_MarksDeadTarget()
    {
        var (renderer, output) = Create();

        renderer.ShowAttack(new AttackEvent(9, BattleSide.First, Snap("Mage", 70, 70), Snap("Tank", 0, 180), 40));

        Assert.Contains("Tank: здоровье 0/180  -- ПОГИБАЕТ", output.ToString());
    }

    [Fact]
    public void ShowAttack_ListsTriggeredAbilities()
    {
        var (renderer, output) = Create();

        renderer.ShowAttack(new AttackEvent(2, BattleSide.Second, Snap("Archer", 60, 60), Snap("Warrior", 75, 100), 25,
            AttackKind.Normal, new[] { "Sniper", "Armor" }));

        Assert.Contains("Способность: Sniper, Armor", output.ToString());
    }

    [Fact]
    public void ShowAttack_AbilityStrike_UsesAbilityNameAsHeadline()
    {
        var (renderer, output) = Create();

        renderer.ShowAttack(new AttackEvent(4, BattleSide.First, Snap("Mage", 70, 70, "Splash"), Snap("Tank", 170, 180), 10,
            AttackKind.AbilityStrike, new[] { "Splash" }));

        string text = output.ToString();
        Assert.Contains("[4] Способность «Splash»: Mage → Tank", text);
        Assert.Contains("Урон: 10", text);
        Assert.Contains("Tank: здоровье 170/180", text);
    }

    [Fact]
    public void Renderer_PrintsExactlyWhatItIsGiven_AndDoesNotCalculate()
    {
        var (renderer, output) = Create();

        // Намеренно «неправильные» данные: рендерер не должен ничего пересчитывать.
        renderer.ShowAttack(new AttackEvent(1, BattleSide.First, Snap("A", 100, 100), Snap("B", 50, 100), 999));

        Assert.Contains("Урон: 999", output.ToString());
        Assert.Contains("B: здоровье 50/100", output.ToString());
    }

    [Fact]
    public void ShowRoster_PrintsBothSquadsSideBySideWithAbilities()
    {
        var (renderer, output) = Create();

        renderer.ShowRoster(
            new PlayerStatus("Alice", 30),
            new[] { Snap("Warrior", 100, 100, "Armor"), Snap("Mage", 70, 70, "Splash") },
            new PlayerStatus("Bob", 25),
            new[] { Snap("Archer", 60, 60, "Sniper"), Snap("Tank", 180, 180, "Thorns") });

        string text = output.ToString();
        Assert.Contains("ALICE", text);
        Assert.Contains("BOB", text);
        Assert.Contains("Warrior [Armor]", text);
        Assert.Contains("Archer [Sniper]", text);
        Assert.Contains("Здоровье: 180/180", text);
        Assert.Contains("НАЧАЛО БОЯ", text);

        string firstRow = text.Split(Environment.NewLine).First(l => l.Contains("Warrior"));
        Assert.Contains("Archer [Sniper]", firstRow);
    }

    [Fact]
    public void ShowLevelIntro_PrintsLevelAndPlayers()
    {
        var (renderer, output) = Create();

        renderer.ShowLevelIntro(new LevelInfo(2, "Forest", 3, 30, 5), new PlayerStatus("Alice", 30), new PlayerStatus("Bob", 25));

        string text = output.ToString();
        Assert.Contains("AUTO BATTLER", text);
        Assert.Contains("УРОВЕНЬ 2: Forest", text);
        Assert.Contains("Alice (здоровье 30)", text);
        Assert.Contains("Bob (здоровье 25)", text);
    }

    [Fact]
    public void ShowBattleResult_PrintsWinnerSurvivorsAndHealthLoss()
    {
        var (renderer, output) = Create();
        var result = new BattleResult(
            BattleSide.First,
            new[] { Snap("Warrior", 70, 100), Snap("Mage", 30, 70) },
            Array.Empty<UnitSnapshot>(),
            Array.Empty<AttackEvent>());

        renderer.ShowBattleResult(result, new PlayerStatus("Alice", 30), new PlayerStatus("Bob", 15), 10);

        string text = output.ToString();
        Assert.Contains("ALICE ПОБЕЖДАЕТ В БОЮ!", text);
        Assert.Contains("Выжившие: Warrior, Mage", text);
        Assert.Contains("Bob теряет здоровье: 10 (25 -> 15)", text);
    }

    [Fact]
    public void ShowGameOver_PrintsWinnerOrDraw()
    {
        var (renderer, output) = Create();
        var alice = new PlayerStatus("Alice", 20);
        var bob = new PlayerStatus("Bob", 10);

        renderer.ShowGameOver(new GameOutcome(alice, bob, "Alice"));
        renderer.ShowGameOver(new GameOutcome(alice, alice, null));

        string text = output.ToString();
        Assert.Contains("ИГРА ОКОНЧЕНА", text);
        Assert.Contains("ПОБЕДИТЕЛЬ ИГРЫ: ALICE!", text);
        Assert.Contains("НИЧЬЯ!", text);
    }

    [Fact]
    public void RealBattle_IsShownInOrder_FromStartToWinner()
    {
        var (renderer, output) = Create();
        var a = new TestUnit(1, "Warrior", 100, 60);
        var b = new TestUnit(2, "Archer", 60, 10);
        PlayerStatus alice = new("Alice", 30);
        PlayerStatus bob = new("Bob", 25);

        renderer.ShowRoster(alice, new[] { a.ToSnapshot() }, bob, new[] { b.ToSnapshot() });
        BattleResult result = new BattleService().Fight(new[] { a }, new[] { b });
        foreach (AttackEvent e in result.Events) renderer.ShowAttack(e);
        renderer.ShowBattleResult(result, alice, new PlayerStatus("Bob", 20), 5);

        string text = output.ToString();
        int start = text.IndexOf("НАЧАЛО БОЯ", StringComparison.Ordinal);
        int attack = text.IndexOf("Warrior атакует: Archer!", StringComparison.Ordinal);
        int dead = text.IndexOf("-- ПОГИБАЕТ", StringComparison.Ordinal);
        int wins = text.IndexOf("ALICE ПОБЕЖДАЕТ В БОЮ!", StringComparison.Ordinal);
        Assert.True(start >= 0 && start < attack && attack < dead && dead < wins);
    }

    [Fact]
    public void Constructor_NullWriter_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new BattleConsoleRenderer(null!));
    }
}
