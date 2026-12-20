using AutoBattler.Contracts;

namespace AutoBattler.Game;

/// <summary>переводит игроков в данные сохранения и обратно</summary>
public static class GameSaveMapper
{
    /// <summary>собирает сохранение из игроков</summary>
    public static GameSave ToSave( 
        IEnumerable<Player> players, //последовательность игроков
        int nextLevelId, // номер уровня,с которого начать
        DateTime savedAtUtc) // дата и время сохранения
    {
        GameSave save = new GameSave()
        {
            NextLevelId = nextLevelId, // записывает номер следующего уровня из параметра в свойство сохранения
            SavedAtUtc = savedAtUtc, //записывает время из параметра
            Players = players.Select(ToPlayerSave).ToList() // формирует список данных игроков
        };
        return save;
    }

    /// <summary>данные одного игрока для сохранения</summary>
    public static PlayerSave ToPlayerSave(Player player)
    {
        PlayerSave save = new PlayerSave()
        {
            Name = player.Name, // копирует имя игрока
            Health = player.Health, // копирует его текущее здоровье
            DeckCapacity = player.Deck.Capacity, // сохраняет вместимость колоды
            DeckCardIds = player.Deck.CardIds.ToList() // сохраняет список ИД карт
        };
        return save;
    }

    /// <summary>восстанавливает игрока из сохранения</summary>
    /// <exception cref="ArgumentException">Неверные данные.</exception>
    public static Player ToPlayer(PlayerSave save, IDeckFactory deckFactory) 
    {
        IDeck deck = deckFactory.Restore(save.DeckCapacity, save.DeckCardIds); // восстанавливается колода в рестор передаются вместимось и ИД карт
        return new Player(save.Name, save.Health, deck); //  создается игрок
    }
}

