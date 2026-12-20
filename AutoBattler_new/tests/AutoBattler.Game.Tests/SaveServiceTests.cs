using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Game.Tests;

public sealed class SaveServiceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "autobattler-tests-" + Guid.NewGuid());
    private string SavePath => Path.Combine(_dir, "nested", "save.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private static GameSave Sample() => new()
    {
        NextLevelId = 2,
        SavedAtUtc = new DateTime(2026, 11, 17, 18, 30, 0, DateTimeKind.Utc),
        Players =
        {
            new PlayerSave { Name = "Alice", Health = 30, DeckCapacity = 2, DeckCardIds = { "warrior", "tank" } },
            new PlayerSave { Name = "Bob", Health = 20, DeckCapacity = 2, DeckCardIds = { "archer", "archer" } }
        }
    };

    [Fact]
    public void SaveThenLoad_RestoresEverything()
    {
        var service = new SaveService(SavePath);

        service.Save(Sample());
        GameSave loaded = service.Load();

        Assert.Equal(GameSave.CurrentVersion, loaded.Version);
        Assert.Equal(2, loaded.NextLevelId);
        Assert.Equal(new DateTime(2026, 11, 17, 18, 30, 0, DateTimeKind.Utc), loaded.SavedAtUtc);
        Assert.Equal(2, loaded.Players.Count);
        Assert.Equal("Alice", loaded.Players[0].Name);
        Assert.Equal(30, loaded.Players[0].Health);
        Assert.Equal(new[] { "warrior", "tank" }, loaded.Players[0].DeckCardIds);
        Assert.Equal(new[] { "archer", "archer" }, loaded.Players[1].DeckCardIds);
        Assert.Equal(2, loaded.Players[1].DeckCapacity);
    }

    [Fact]
    public void Save_WritesReadableCamelCaseJson_AndCreatesMissingFolders()
    {
        new SaveService(SavePath).Save(Sample());

        string text = File.ReadAllText(SavePath);
        Assert.Contains("\"nextLevelId\": 2", text);
        Assert.Contains("\"deckCardIds\"", text);
        Assert.Contains("\"name\": \"Alice\"", text);
    }

    [Fact]
    public void Save_LeavesNoTemporaryFile_AndOverwritesPreviousSave()
    {
        var service = new SaveService(SavePath);
        service.Save(Sample());
        service.Save(new GameSave { NextLevelId = 3, Players = { new PlayerSave { Name = "Z", Health = 1 } } });

        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(SavePath)!));
        Assert.Equal(3, service.Load().NextLevelId);
    }

    [Fact]
    public void HasSave_AndDelete_Work()
    {
        var service = new SaveService(SavePath);
        Assert.False(service.HasSave);

        service.Save(Sample());
        Assert.True(service.HasSave);

        service.Delete();
        Assert.False(service.HasSave);
        service.Delete();
    }

    [Fact]
    public void Load_WithoutFile_ThrowsSaveDataException()
    {
        Assert.Throws<SaveDataException>(() => new SaveService(SavePath).Load());
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    public void Load_DamagedFile_ThrowsSaveDataException(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
        File.WriteAllText(SavePath, content);

        Assert.Throws<SaveDataException>(() => new SaveService(SavePath).Load());
    }

    [Fact]
    public void Load_UnsupportedVersion_ThrowsSaveDataException()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
        File.WriteAllText(SavePath, "{ \"version\": 99, \"nextLevelId\": 1, \"players\": [] }");

        var ex = Assert.Throws<SaveDataException>(() => new SaveService(SavePath).Load());
        Assert.Contains("99", ex.Message);
    }

    [Fact]
    public void Load_PlayerWithoutCards_ThrowsSaveDataException()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);
        File.WriteAllText(SavePath,
            "{ \"version\": 1, \"nextLevelId\": 1, \"players\": [ { \"name\": \"A\", \"health\": 5, \"deckCardIds\": null } ] }");

        Assert.Throws<SaveDataException>(() => new SaveService(SavePath).Load());
    }

    [Fact]
    public void Constructor_EmptyPath_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SaveService(" "));
    }
}
