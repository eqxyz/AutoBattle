namespace AutoBattler.Contracts;

/// <summary>Источник карт (cards.json)</summary>
public interface ICardProvider
{
    IReadOnlyList<Card> GetAll();//список карт, доступных только для чтения

    /// <exception cref="KeyNotFoundException">такой карты нет</exception>
    Card GetById(string id);

    /// <summary>карты доступные на уровне</summary>
    IReadOnlyList<Card> GetAvailableFor(LevelInfo level);
}
