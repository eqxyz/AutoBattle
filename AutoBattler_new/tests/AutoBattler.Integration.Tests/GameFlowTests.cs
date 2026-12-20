using AutoBattler.Cards;
using AutoBattler.Cards.Selection;
using AutoBattler.Contracts;
using AutoBattler.Game;
using AutoBattler.Game.Rendering;
using Xunit;

namespace AutoBattler.Integration.Tests;

public sealed class GameFlowTests : IDisposable
{
    private readonly string _saveDir = Path.Combine(Path.GetTempPath(), "autobattler-int-" + Guid.NewGuid());
    private string SavePath => Path.Combine(_saveDir, "save.json");

    public void Dispose()
    {
        if (Directory.Exists(_saveDir)) Directory.Delete(_saveDir, recursive: true);
    }

    /// <summary>Собирает игру с нуля, как при новом запуске программы: всё читается заново с диска.</summary>
    private (GameManager Game, StringWriter Output, SaveService Saves) Build(ISquadSelector? selector = null)
    {
        CardProvider cards = CardProvider.LoadFromFile(RepoPaths.CardsJson);
        LevelProvider levels = LevelProvider.LoadFromFile(RepoPaths.LevelsJson, cards);
        var output = new StringWriter();
        var saves = new SaveService(SavePath);
        var game = new GameManager(
            cards, levels, new DeckFactory(cards), selector ?? new AutoPickSelector(),
            new BattleService(), new BattleConsoleRenderer(output), saves);
        return (game, output, saves);
    }

    [Fact]
    public void FullGame_WithRealConfigs_PlaysThreeLevelsAndEndsWithAnOutcome()
    {
        var (game, output, saves) = Build();
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run();

        Assert.NotNull(outcome);
        string text = output.ToString();
        Assert.Contains("AUTO BATTLER", text);
        Assert.Contains("УРОВЕНЬ 1: Тренировочная площадка", text);
        Assert.Contains("НАЧАЛО БОЯ", text);
        Assert.Contains("ПОБЕЖДАЕТ В БОЮ!", text);
        Assert.Contains("ИГРА ОКОНЧЕНА", text);
        Assert.All(game.Players, p => Assert.InRange(p.Health, 0, 30));
        Assert.False(saves.HasSave);
    }

    [Fact]
    public void SaveCloseAndRestore_ContinuesExactlyWhereTheGameStopped()
    {
        var (firstRun, _, saves) = Build();
        firstRun.StartNew("Alice", "Bob");

        Assert.Null(firstRun.Run(() => false));
        Assert.True(saves.HasSave);
        Assert.Contains("\"name\": \"Alice\"", File.ReadAllText(SavePath));

        // «Перезапуск программы»: все объекты создаются заново, остаётся только файл.
        var (secondRun, output, _) = Build();
        secondRun.Resume();

        Assert.Equal(2, secondRun.NextLevel!.Id);
        for (int i = 0; i < 2; i++)
        {
            Assert.Equal(firstRun.Players[i].Name, secondRun.Players[i].Name);
            Assert.Equal(firstRun.Players[i].Health, secondRun.Players[i].Health);
            Assert.Equal(firstRun.Players[i].Deck.CardIds, secondRun.Players[i].Deck.CardIds);
            Assert.Equal(firstRun.Players[i].Deck.Capacity, secondRun.Players[i].Deck.Capacity);
        }

        Assert.NotNull(secondRun.Run());
        Assert.Contains("УРОВЕНЬ 2: Лес", output.ToString());
        Assert.DoesNotContain("УРОВЕНЬ 1:", output.ToString());
    }

    [Fact]
    public void CorruptedSave_IsReportedAndDoesNotBreakNewGame()
    {
        Directory.CreateDirectory(_saveDir);
        File.WriteAllText(SavePath, "{ broken");
        var (game, _, _) = Build();

        Assert.Throws<SaveDataException>(() => game.Resume());

        game.StartNew("Alice", "Bob");
        Assert.NotNull(game.Run());
    }

    [Fact]
    public void FullGame_WithRealConsoleSelector_ReadsChoicesFromText()
    {
        // Alice: warrior, archer | Bob: tank, tank. Затем на каждом следующем уровне оба добавляют карту №1.
        string input = "1\n2\nd\n" + "3\n3\nd\n" + "1\nd\n1\nd\n" + "1\nd\n1\nd\n";
        var selectorOutput = new StringWriter();
        var selector = new ConsoleSquadSelector(new StringReader(input), selectorOutput);
        var (game, output, _) = Build(selector);
        game.StartNew("Alice", "Bob");

        GameOutcome? outcome = game.Run();

        Assert.NotNull(outcome);
        Assert.Equal(new[] { "warrior", "archer", "warrior", "warrior" }, game.Players[0].Deck.CardIds);
        Assert.Equal(new[] { "tank", "tank", "warrior", "warrior" }, game.Players[1].Deck.CardIds);
        Assert.Contains("ALICE: соберите отряд", selectorOutput.ToString());
        Assert.Contains("Воин [Броня]", output.ToString());
        Assert.Contains("Танк [Шипы]", output.ToString());
        Assert.Contains("УРОВЕНЬ 3: Замок", output.ToString());
    }
}
