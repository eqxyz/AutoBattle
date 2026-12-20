using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Game.Tests;

public class GameRulesTests
{
    private static Player P(string name, int health) => new(name, health, new FakeDeck(1, () => 1));

    private static UnitSnapshot Snap(string name) => new(1, name, 10, 10, 1, "None");

    private static BattleResult Result(BattleSide winner, int firstSurvivors, int secondSurvivors) =>
        new(winner,
            Enumerable.Range(0, firstSurvivors).Select(i => Snap("A" + i)).ToList(),
            Enumerable.Range(0, secondSurvivors).Select(i => Snap("B" + i)).ToList(),
            Array.Empty<AttackEvent>());

    private static readonly LevelInfo Level = new(1, "L", 3, 30, 5);

    [Fact]
    public void Penalty_IsWinnerSurvivorsTimesDamagePerSurvivor()
    {
        Assert.Equal(10, GameRules.CalculatePenalty(Result(BattleSide.First, 2, 0), Level));
        Assert.Equal(15, GameRules.CalculatePenalty(Result(BattleSide.Second, 0, 3), Level));
    }

    [Fact]
    public void GameIsOver_WhenSomeoneIsDeadOrThereIsNoNextLevel()
    {
        LevelInfo next = new(2, "Next", 3, 30, 5);

        Assert.False(GameRules.IsGameOver(P("A", 10), P("B", 10), next));
        Assert.True(GameRules.IsGameOver(P("A", 0), P("B", 10), next));
        Assert.True(GameRules.IsGameOver(P("A", 10), P("B", 0), next));
        Assert.True(GameRules.IsGameOver(P("A", 10), P("B", 10), null));
    }

    [Fact]
    public void Outcome_AlivePlayerWinsOverDeadOne()
    {
        Assert.Equal("B", GameRules.DetermineOutcome(P("A", 0), P("B", 5)).WinnerName);
        Assert.Equal("A", GameRules.DetermineOutcome(P("A", 5), P("B", 0)).WinnerName);
    }

    [Fact]
    public void Outcome_WhenBothAlive_HigherHealthWins()
    {
        Assert.Equal("A", GameRules.DetermineOutcome(P("A", 20), P("B", 10)).WinnerName);
        Assert.Equal("B", GameRules.DetermineOutcome(P("A", 10), P("B", 20)).WinnerName);
    }

    [Fact]
    public void Outcome_EqualHealth_IsDraw()
    {
        GameOutcome outcome = GameRules.DetermineOutcome(P("A", 15), P("B", 15));

        Assert.True(outcome.IsDraw);
        Assert.Null(outcome.WinnerName);
        Assert.Equal(15, outcome.First.Health);
    }
}
