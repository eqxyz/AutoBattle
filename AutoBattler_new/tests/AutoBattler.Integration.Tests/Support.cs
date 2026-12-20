using AutoBattler.Contracts;

namespace AutoBattler.Integration.Tests;

internal static class RepoPaths
{
    /// <summary>Ищет папку config с настоящим cards.json, поднимаясь вверх от папки тестов.</summary>
    public static string ConfigDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "config");
            if (File.Exists(Path.Combine(candidate, "cards.json"))) return candidate;
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("config/cards.json was not found above " + AppContext.BaseDirectory);
    }

    public static string CardsJson => Path.Combine(ConfigDir(), "cards.json");
    public static string LevelsJson => Path.Combine(ConfigDir(), "levels.json");
}

/// <summary>Заполняет колоду по кругу из доступных карт. У каждого игрока своё смещение.</summary>
internal sealed class AutoPickSelector : ISquadSelector
{
    public void EditDeck(string playerName, IDeck deck, IReadOnlyList<Card> availableCards)
    {
        int offset = playerName == "Alice" ? 0 : 1;
        while (!deck.IsFull)
            deck.Add(availableCards[(offset + deck.Count) % availableCards.Count]);
    }
}
