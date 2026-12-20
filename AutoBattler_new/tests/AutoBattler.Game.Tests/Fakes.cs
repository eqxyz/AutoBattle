using AutoBattler.Contracts;

namespace AutoBattler.Game.Tests;

// Заглушки для тестов, не зависят от модуля карт.

internal sealed class NoAbility : IAbility
{
    public string Name => "None";
    public string Description => "Does nothing.";
    public int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage) => damage;
    public int ModifyIncomingDamage(IUnit owner, IUnit attacker, int damage) => damage;
    public IReadOnlyList<AbilityStrike> OnAttack(IUnit owner, IUnit target, IReadOnlyList<IUnit> enemies) =>
        Array.Empty<AbilityStrike>();
    public IReadOnlyList<AbilityStrike> OnDamaged(IUnit owner, IUnit attacker) => Array.Empty<AbilityStrike>();
}

/// <summary>Способность, поведение которой задаётся в тесте. Записывает порядок вызовов.</summary>
internal sealed class ScriptedAbility : IAbility
{
    private readonly List<string>? _calls;

    public ScriptedAbility(string name, List<string>? calls = null)
    {
        Name = name;
        _calls = calls;
    }

    public string Name { get; }
    public string Description => "Scripted.";
    public Func<IUnit, IUnit, int, int>? Outgoing { get; init; }
    public Func<IUnit, IUnit, int, int>? Incoming { get; init; }
    public Func<IUnit, IUnit, IReadOnlyList<IUnit>, IReadOnlyList<AbilityStrike>>? AttackStrikes { get; init; }
    public Func<IUnit, IUnit, IReadOnlyList<AbilityStrike>>? DamagedStrikes { get; init; }

    public int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage)
    {
        _calls?.Add(Name + ".Outgoing");
        return Outgoing?.Invoke(owner, target, damage) ?? damage;
    }

    public int ModifyIncomingDamage(IUnit owner, IUnit attacker, int damage)
    {
        _calls?.Add(Name + ".Incoming");
        return Incoming?.Invoke(owner, attacker, damage) ?? damage;
    }

    public IReadOnlyList<AbilityStrike> OnAttack(IUnit owner, IUnit target, IReadOnlyList<IUnit> enemies)
    {
        _calls?.Add(Name + ".OnAttack");
        return AttackStrikes?.Invoke(owner, target, enemies) ?? Array.Empty<AbilityStrike>();
    }

    public IReadOnlyList<AbilityStrike> OnDamaged(IUnit owner, IUnit attacker)
    {
        _calls?.Add(Name + ".OnDamaged");
        return DamagedStrikes?.Invoke(owner, attacker) ?? Array.Empty<AbilityStrike>();
    }
}

internal sealed class TestUnit : IUnit
{
    public TestUnit(int id, string name, int health, int damage, IAbility? ability = null)
    {
        Id = id;
        Name = name;
        MaxHealth = health;
        CurrentHealth = health;
        Damage = damage;
        Ability = ability ?? new NoAbility();
    }

    public int Id { get; }
    public string Name { get; }
    public int MaxHealth { get; }
    public int CurrentHealth { get; private set; }
    public int Damage { get; }
    public bool IsAlive => CurrentHealth > 0;
    public IAbility Ability { get; }

    public int TakeDamage(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        int dealt = Math.Min(amount, CurrentHealth);
        CurrentHealth -= dealt;
        return dealt;
    }

    public UnitSnapshot ToSnapshot() => new(Id, Name, CurrentHealth, MaxHealth, Damage, Ability.Name);
}

internal sealed class FakeDeck : IDeck
{
    private readonly List<Card> _cards = new();
    private readonly Func<int> _nextId;

    public FakeDeck(int capacity, Func<int> nextId)
    {
        Capacity = capacity;
        _nextId = nextId;
    }

    public int Capacity { get; private set; }
    public int Count => _cards.Count;
    public bool IsFull => _cards.Count >= Capacity;
    public IReadOnlyList<Card> Cards => _cards;
    public IReadOnlyList<string> CardIds => _cards.Select(c => c.Id).ToList();

    public void Add(Card card)
    {
        if (IsFull) throw new InvalidOperationException("full");
        _cards.Add(card);
    }

    public bool Remove(string cardId)
    {
        int index = _cards.FindIndex(c => c.Id == cardId);
        if (index < 0) return false;
        _cards.RemoveAt(index);
        return true;
    }

    public void Clear() => _cards.Clear();

    public void Resize(int newCapacity)
    {
        if (newCapacity < _cards.Count) throw new ArgumentOutOfRangeException(nameof(newCapacity));
        Capacity = newCapacity;
    }

    public IReadOnlyList<IUnit> CreateSquad()
    {
        if (_cards.Count == 0) throw new InvalidOperationException("empty");
        return _cards.Select(c => (IUnit)new TestUnit(_nextId(), c.Name, c.Health, c.Damage)).ToList();
    }
}

internal sealed class FakeDeckFactory : IDeckFactory
{
    private readonly ICardProvider _cards;
    private int _nextId = 1;

    public FakeDeckFactory(ICardProvider cards) => _cards = cards;

    public IDeck Create(int capacity) => new FakeDeck(capacity, () => _nextId++);

    public IDeck Restore(int capacity, IEnumerable<string> cardIds)
    {
        var deck = new FakeDeck(capacity, () => _nextId++);
        foreach (string id in cardIds)
        {
            Card card;
            try
            {
                card = _cards.GetById(id);
            }
            catch (KeyNotFoundException)
            {
                throw new ArgumentException("Unknown card " + id);
            }

            deck.Add(card);
        }

        return deck;
    }
}

internal sealed class FakeCardProvider : ICardProvider
{
    private readonly List<Card> _cards;

    public FakeCardProvider(params Card[] cards) => _cards = cards.ToList();

    public IReadOnlyList<Card> GetAll() => _cards;

    public Card GetById(string id) =>
        _cards.FirstOrDefault(c => c.Id == id) ?? throw new KeyNotFoundException(id);

    public IReadOnlyList<Card> GetAvailableFor(LevelInfo level) =>
        level.AvailableCardIds is { Count: > 0 } ids ? _cards.Where(c => ids.Contains(c.Id)).ToList() : _cards;
}

internal sealed class FakeLevelProvider : ILevelProvider
{
    private readonly List<LevelInfo> _levels;

    public FakeLevelProvider(params LevelInfo[] levels) => _levels = levels.ToList();

    public IReadOnlyList<LevelInfo> GetAll() => _levels;
    public LevelInfo GetFirst() => _levels[0];

    public LevelInfo GetById(int id) =>
        _levels.FirstOrDefault(l => l.Id == id) ?? throw new KeyNotFoundException(id.ToString());

    public LevelInfo? GetNext(int currentLevelId)
    {
        int index = _levels.FindIndex(l => l.Id == currentLevelId);
        if (index < 0) throw new KeyNotFoundException(currentLevelId.ToString());
        return index + 1 < _levels.Count ? _levels[index + 1] : null;
    }
}

/// <summary>Выбирает карты по заранее заданному списку для каждого игрока.</summary>
internal sealed class FakeSelector : ISquadSelector
{
    private readonly Dictionary<string, string[]> _picks;

    public FakeSelector(Dictionary<string, string[]> picks) => _picks = picks;

    public List<string> Calls { get; } = new();

    public void EditDeck(string playerName, IDeck deck, IReadOnlyList<Card> availableCards)
    {
        Calls.Add(playerName);
        string[] ids = _picks.TryGetValue(playerName, out string[]? picked)
            ? picked
            : availableCards.Select(c => c.Id).ToArray();

        foreach (string id in ids)
        {
            if (deck.IsFull) break;
            deck.Add(availableCards.First(c => c.Id == id));
        }
    }
}

internal sealed class InMemorySaveService : ISaveService
{
    private GameSave? _save;

    public bool HasSave => _save is not null;
    public int SaveCount { get; private set; }

    public void Save(GameSave save)
    {
        _save = save;
        SaveCount++;
    }

    public GameSave Load() => _save ?? throw new SaveDataException("No save.");

    public void Delete() => _save = null;
}

internal sealed class RecordingRenderer : IBattleRenderer
{
    public int Intros { get; private set; }
    public int Rosters { get; private set; }
    public int Attacks { get; private set; }
    public List<(PlayerStatus Winner, PlayerStatus Loser, int Lost)> Results { get; } = new();
    public GameOutcome? Outcome { get; private set; }

    public void ShowLevelIntro(LevelInfo level, PlayerStatus first, PlayerStatus second) => Intros++;

    public void ShowRoster(PlayerStatus first, IReadOnlyList<UnitSnapshot> firstSquad,
                           PlayerStatus second, IReadOnlyList<UnitSnapshot> secondSquad) => Rosters++;

    public void ShowAttack(AttackEvent attack) => Attacks++;

    public void ShowBattleResult(BattleResult result, PlayerStatus winner, PlayerStatus loser, int healthLost) =>
        Results.Add((winner, loser, healthLost));

    public void ShowGameOver(GameOutcome outcome) => Outcome = outcome;
}
