using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Game.Tests;

public class GameManagerTests
{
    private static readonly Card Strong = new("strong", "Strong", 100, 50, new AbilityData("none", 1));
    private static readonly Card Weak = new("weak", "Weak", 10, 1, new AbilityData("none", 1));

    private static LevelInfo Level(int id, int squad = 1, int health = 20, int perSurvivor = 5) =>
        new(id, "Level " + id, squad, health, perSurvivor);

    /// <summary>Alice всегда выигрывает: у неё сильные бойцы, у Bob слабые.</summary>
    private sealed class Harness
    {
        private readonly FakeCardProvider _cards = new(Strong, Weak);
        private readonly FakeLevelProvider _levels;

        public Harness(params LevelInfo[] levels) => _levels = new FakeLevelProvider(levels);

        public InMemorySaveService Saves { get; } = new();
        public RecordingRenderer Renderer { get; } = new();
        public FakeSelector Selector { get; } = new(new Dictionary<string, string[]>
        {
            ["Alice"] = new[] { "strong", "strong", "strong" },
            ["Bob"] = new[] { "weak", "weak", "weak" }
        });

        public GameManager NewManager() =>
            new(_cards, _levels, new FakeDeckFactory(_cards), Selector, new BattleService(), Renderer, Saves);
    }

    [Fact]
    public void StartNew_CreatesPlayersWithStartingHealthAndSavesTheGame()
    {
        var h = new Harness(Level(1, squad: 2, health: 25), Level(2, squad: 2));
        GameManager game = h.NewManager();

        game.StartNew("Alice", "Bob");

        Assert.Equal(2, game.Players.Count);
        Assert.Equal("Alice", game.Players[0].Name);
        Assert.Equal(25, game.Players[0].Health);
        Assert.Equal(25, game.Players[1].Health);
        Assert.Equal(2, game.Players[0].Deck.Capacity);
        Assert.Equal(1, game.NextLevel!.Id);
        Assert.True(h.Saves.HasSave);
        Assert.Equal(1, h.Saves.Load().NextLevelId);
    }

    [Fact]
    public void Run_BeforeStart_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => new Harness(Level(1)).NewManager().Run());
    }

    [Fact]
    public void Run_PlaysAllLevels_LoserLosesHealthPerSurvivor_AndWinnerIsDetermined()
    {
        var h = new Harness(Level(1), Level(2));
        GameManager game = h.NewManager();
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run();

        Assert.NotNull(outcome);
        Assert.Equal("Alice", outcome!.WinnerName);
        Assert.Equal(20, game.Players[0].Health);
        Assert.Equal(10, game.Players[1].Health);
        Assert.Equal(2, h.Renderer.Intros);
        Assert.Equal(2, h.Renderer.Rosters);
        Assert.Equal(2, h.Renderer.Attacks);
        Assert.Equal(2, h.Renderer.Results.Count);
        Assert.Equal(5, h.Renderer.Results[0].Lost);
        Assert.Equal("Alice", h.Renderer.Results[0].Winner.Name);
        Assert.Equal(15, h.Renderer.Results[0].Loser.Health);
        Assert.Same(outcome, h.Renderer.Outcome);
        Assert.False(h.Saves.HasSave);
        Assert.Null(game.NextLevel);
    }

    [Fact]
    public void Run_EachPlayerChoosesSquadOnEveryLevel_InOrder()
    {
        var h = new Harness(Level(1), Level(2));
        GameManager game = h.NewManager();
        game.StartNew("Alice", "Bob");

        game.Run();

        Assert.Equal(new[] { "Alice", "Bob", "Alice", "Bob" }, h.Selector.Calls);
    }

    [Fact]
    public void Run_StopsEarly_WhenSomeoneRunsOutOfHealth_AndReportsActualLoss()
    {
        var h = new Harness(Level(1, health: 20, perSurvivor: 25), Level(2, perSurvivor: 25));
        GameManager game = h.NewManager();
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run();

        Assert.Equal(1, h.Renderer.Intros);
        Assert.Equal("Alice", outcome!.WinnerName);
        Assert.Equal(0, game.Players[1].Health);
        Assert.Equal(20, h.Renderer.Results[0].Lost);
        Assert.False(h.Saves.HasSave);
    }

    [Fact]
    public void Run_DeckGrowsWithTheLevel_AndSelectorFillsNewSlots()
    {
        var h = new Harness(Level(1, squad: 1), Level(2, squad: 2));
        GameManager game = h.NewManager();
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run();

        Assert.Equal(2, game.Players[0].Deck.Count);
        Assert.Equal(2, game.Players[0].Deck.Capacity);
        Assert.Equal(5, game.Players[1].Health);
        Assert.Equal("Alice", outcome!.WinnerName);
    }

    [Fact]
    public void Run_CanBePausedAfterALevel_ProgressIsSaved()
    {
        var h = new Harness(Level(1), Level(2));
        GameManager game = h.NewManager();
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run(() => false);

        Assert.Null(outcome);
        Assert.Equal(1, h.Renderer.Intros);
        Assert.True(h.Saves.HasSave);
        GameSave save = h.Saves.Load();
        Assert.Equal(2, save.NextLevelId);
        Assert.Equal(15, save.Players[1].Health);
        Assert.Equal(new[] { "strong" }, save.Players[0].DeckCardIds);
    }

    [Fact]
    public void Resume_RestoresPlayersDecksAndLevel_ThenGameCanBeFinished()
    {
        var h = new Harness(Level(1), Level(2));
        GameManager first = h.NewManager();
        first.StartNew("Alice", "Bob");
        first.Run(() => false);

        GameManager restored = h.NewManager();
        restored.Resume();

        Assert.Equal("Alice", restored.Players[0].Name);
        Assert.Equal(20, restored.Players[0].Health);
        Assert.Equal(15, restored.Players[1].Health);
        Assert.Equal(new[] { "weak" }, restored.Players[1].Deck.CardIds);
        Assert.Equal(2, restored.NextLevel!.Id);

        GameOutcome? outcome = restored.Run();

        Assert.Equal("Alice", outcome!.WinnerName);
        Assert.Equal(10, restored.Players[1].Health);
        Assert.Equal(2, h.Renderer.Intros);
    }

    private static PlayerSave Ps(string name, params string[] cards) =>
        new() { Name = name, Health = 10, DeckCapacity = 1, DeckCardIds = cards.ToList() };

    [Fact]
    public void Resume_UnknownLevel_ThrowsSaveDataException()
    {
        var h = new Harness(Level(1));
        h.Saves.Save(new GameSave { NextLevelId = 99, Players = { Ps("A", "strong"), Ps("B", "weak") } });

        Assert.Throws<SaveDataException>(() => h.NewManager().Resume());
    }

    [Fact]
    public void Resume_UnknownCard_ThrowsSaveDataException()
    {
        var h = new Harness(Level(1));
        h.Saves.Save(new GameSave { NextLevelId = 1, Players = { Ps("A", "ghost"), Ps("B", "weak") } });

        Assert.Throws<SaveDataException>(() => h.NewManager().Resume());
    }

    [Fact]
    public void Resume_WrongNumberOfPlayers_ThrowsSaveDataException()
    {
        var h = new Harness(Level(1));
        h.Saves.Save(new GameSave { NextLevelId = 1, Players = { Ps("A", "strong") } });

        Assert.Throws<SaveDataException>(() => h.NewManager().Resume());
    }

    [Fact]
    public void Resume_PlayerWithoutHealth_ThrowsSaveDataException()
    {
        var h = new Harness(Level(1));
        var dead = new PlayerSave { Name = "A", Health = 0, DeckCapacity = 1, DeckCardIds = { "strong" } };
        h.Saves.Save(new GameSave { NextLevelId = 1, Players = { dead, Ps("B", "weak") } });

        Assert.Throws<SaveDataException>(() => h.NewManager().Resume());
    }

    [Fact]
    public void FailedResume_LeavesManagerEmpty()
    {
        var h = new Harness(Level(1));
        h.Saves.Save(new GameSave { NextLevelId = 1, Players = { Ps("A", "strong"), Ps("B", "ghost") } });
        GameManager game = h.NewManager();

        Assert.Throws<SaveDataException>(() => game.Resume());

        Assert.Empty(game.Players);
        Assert.Throws<InvalidOperationException>(() => game.Run());
    }
}
