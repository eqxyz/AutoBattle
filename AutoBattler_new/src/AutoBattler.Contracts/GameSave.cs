namespace AutoBattler.Contracts;

/// <summary>Данные для файла сохранения.</summary>
public sealed class GameSave
{
    /// <summary>Версия формата сохранения.</summary>
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;
    public DateTime SavedAtUtc { get; init; }

    /// <summary>Id уровня, с которого продолжим.</summary>
    public int NextLevelId { get; init; }

    public List<PlayerSave> Players { get; init; } = new();
}

/// <summary>Сохранение одного игрока.</summary>
public sealed class PlayerSave
{
    public string Name { get; init; } = "";
    public int Health { get; init; }
    public int DeckCapacity { get; init; }
    public List<string> DeckCardIds { get; init; } = new();
}
