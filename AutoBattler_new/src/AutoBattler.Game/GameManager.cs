using AutoBattler.Contracts;

namespace AutoBattler.Game;

/// <summary>Ведёт игру по уровням: выбор отрядов, бой, штраф, сохранение. Правила лежат в <see cref="GameRules"/>.</summary>
public class GameManager
{
    private ICardProvider _cards;
    private ILevelProvider _levels;
    private IDeckFactory _deckFactory;
    private ISquadSelector _selector;
    private IBattleService _battle;
    private IBattleRenderer _renderer;
    private ISaveService _saves;
    private List<Player> _players = new List<Player>();
    private LevelInfo? _nextLevel;

    public GameManager(
        ICardProvider cards,
        ILevelProvider levels,
        IDeckFactory deckFactory,
        ISquadSelector selector,
        IBattleService battle,
        IBattleRenderer renderer,
        ISaveService saves)
    {
        if (cards == null) throw new ArgumentNullException(nameof(cards));
        _cards = cards;
        if (levels == null) throw new ArgumentNullException(nameof(levels));
        _levels = levels;
        if (deckFactory == null) throw new ArgumentNullException(nameof(deckFactory));
        _deckFactory = deckFactory;
        if (selector == null) throw new ArgumentNullException(nameof(selector));
        _selector = selector;
        if (battle == null) throw new ArgumentNullException(nameof(battle));
        _battle = battle;
        if (renderer == null) throw new ArgumentNullException(nameof(renderer));
        _renderer = renderer;
        if (saves == null) throw new ArgumentNullException(nameof(saves));
        _saves = saves;
    }

    /// <summary>Игроки.</summary>
    public IReadOnlyList<Player> Players => _players;

    /// <summary>Следующий уровень (null, если игра закончена).</summary>
    public LevelInfo? NextLevel => _nextLevel;

    /// <summary>Новая игра с первого уровня.</summary>
    public void StartNew(string firstName, string secondName)
    {
        LevelInfo first = _levels.GetFirst();

        List<Player> players = new List<Player>
        {
            new Player(firstName, first.StartingHealth, _deckFactory.Create(first.SquadSize)),
            new Player(secondName, first.StartingHealth, _deckFactory.Create(first.SquadSize))
        };

        _players.Clear();
        _players.AddRange(players);
        _nextLevel = first;
        Save(first.Id);
    }

    /// <summary>Продолжает игру из сохранения.</summary>
    /// <exception cref="SaveDataException">Сохранение повреждено или не подходит.</exception>
    public void Resume()
    {
        GameSave save = _saves.Load();
        if (save.Players.Count != 2)
            throw new SaveDataException($"В сохранении должно быть ровно 2 игрока, найдено {save.Players.Count}.");

        LevelInfo level;
        try
        {
            level = _levels.GetById(save.NextLevelId);
        }
        catch (KeyNotFoundException ex)
        {
            throw new SaveDataException($"В сохранении указан неизвестный уровень {save.NextLevelId}.", ex);
        }

        List<Player> restored = new List<Player>();
        foreach (PlayerSave playerSave in save.Players)
        {
            if (playerSave.Health <= 0)
                throw new SaveDataException($"У игрока '{playerSave.Name}' в сохранении не осталось здоровья.");

            try
            {
                restored.Add(GameSaveMapper.ToPlayer(playerSave, _deckFactory));
            }
            catch (ArgumentException ex)
            {
                throw new SaveDataException($"Сохранение не согласуется с данными игры: {ex.Message}", ex);
            }
        }

        _players.Clear();
        _players.AddRange(restored);
        _nextLevel = level;
    }

    /// <summary>Играет уровни до конца. Если continueAfterLevel вернёт false, ставит игру на паузу.</summary>
    /// <returns>Итог игры или null, если пауза.</returns>
    public GameOutcome? Run(Func<bool>? continueAfterLevel = null)
    {
        if (_players.Count != 2 || _nextLevel == null)
            throw new InvalidOperationException("Call StartNew or Resume before Run.");

        LevelInfo? level = _nextLevel;
        while (level != null)
        {
            PlayLevel(level);

            LevelInfo? next = _levels.GetNext(level.Id);
            if (next == null || GameRules.IsGameOver(_players[0], _players[1], next))
            {
                _nextLevel = null;
                _saves.Delete();
                GameOutcome outcome = GameRules.DetermineOutcome(_players[0], _players[1]);
                _renderer.ShowGameOver(outcome);
                return outcome;
            }

            level = next;
            _nextLevel = next;
            Save(next.Id);

            if (continueAfterLevel != null && !continueAfterLevel()) return null;
        }

        throw new InvalidOperationException("There is no level to play.");
    }

    private void PlayLevel(LevelInfo level)
    {
        Player first = _players[0];
        Player second = _players[1];

        _renderer.ShowLevelIntro(level, first.ToStatus(), second.ToStatus());

        IReadOnlyList<Card> available = _cards.GetAvailableFor(level);
        foreach (Player player in _players)
        {
            if (player.Deck.Capacity != level.SquadSize) player.Deck.Resize(level.SquadSize);
            _selector.EditDeck(player.Name, player.Deck, available);
        }

        IReadOnlyList<IUnit> firstSquad = first.Deck.CreateSquad();
        IReadOnlyList<IUnit> secondSquad = second.Deck.CreateSquad();

        _renderer.ShowRoster(first.ToStatus(), Snapshots(firstSquad), second.ToStatus(), Snapshots(secondSquad));

        BattleResult result = _battle.Fight(firstSquad, secondSquad);
        foreach (AttackEvent attack in result.Events) _renderer.ShowAttack(attack);

        Player winner = result.Winner == BattleSide.First ? first : second;
        Player loser = result.Winner == BattleSide.First ? second : first;
        int healthLost = loser.TakeDamage(GameRules.CalculatePenalty(result, level));

        _renderer.ShowBattleResult(result, winner.ToStatus(), loser.ToStatus(), healthLost);
    }

    private void Save(int nextLevelId)
    {
        _saves.Save(GameSaveMapper.ToSave(_players, nextLevelId, DateTime.UtcNow));
    }

    private static List<UnitSnapshot> Snapshots(IReadOnlyList<IUnit> squad)
    {
        return squad.Select(u => u.ToSnapshot()).ToList();
    }
}

