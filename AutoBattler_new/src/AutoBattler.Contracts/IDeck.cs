namespace AutoBattler.Contracts;

///<summary>колода игрока</summary>
public interface IDeck
{
    ///<summary>максимальное количество карт в колоде</summary>
    int Capacity { get; }

    ///<summary>текущее количество карт в колоде</summary>
    int Count { get; }

    ///<summary>показывает заполнена ли колода</summary>
    bool IsFull { get; }

    ///<summary>список карт в колоде</summary>
    IReadOnlyList<Card> Cards { get; }//Только для чтения

    ///<summary>id карт по порядку для сохранения</summary>
    IReadOnlyList<string> CardIds { get; }

    ///<summary>добавляет карту в колоду</summary>
    void Add(Card card);

    ///<summary>удаляет одну карту по id</summary>
    bool Remove(string cardId);

    ///<summary>удаляет все карты из колоды</summary>
    void Clear();

    ///<summary>изменяет вместимость колоды</summary>
    void Resize(int newCapacity);

    ///<summary>создаёт бойцов, по одному на каждую карту</summary>
    IReadOnlyList<IUnit> CreateSquad();
}