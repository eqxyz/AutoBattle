
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

///<summary>колода игрока, карт не больше чем вместимость</summary>
public class Deck : IDeck
{
    //список карт, которые сейчас лежат в колоде
    private readonly List<Card> _cards = new List<Card>();

    //фабрика, которая создаёт бойцов из карт
    private readonly UnitFactory _unitFactory;

    public Deck(int capacity, UnitFactory unitFactory)//конструктор вызывается при создании новой колоды
    {
        if (capacity < 1)//проверяем что вместимость не <1 
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity), "Вместимость должна быть не менее 1");
        }

        if (unitFactory == null)//проверяем что фабрика бойцов существует 
        {
            throw new ArgumentNullException(nameof(unitFactory));
        }

        _unitFactory = unitFactory;//сохраняем фабрику в поле
        Capacity = capacity;//сохраняем вместимость
    }

    //максимальное количество карт
    public int Capacity { get; private set; }

    //текущее количество карт
    public int Count
    {
        get { return _cards.Count; }
    }

    //заполнена ли колода
    public bool IsFull
    {
        get { return _cards.Count >= Capacity; }
    }

    //возвращает карты которые находяться в колоде
    public IReadOnlyList<Card> Cards//создается обертка, которая не позовлит изменить сам список
    //чтобы другие классы не могли добавл или удал карты в обход методов Deck
    {
        get { return _cards.AsReadOnly(); }
    }

    //возвращает список ID карт для сохранения прогресса
    public IReadOnlyList<string> CardIds
    {
        get
        {
            List<string> ids = new List<string>();//создаем пустой список строк

            foreach (Card card in _cards)//перебираем все карты в колоде
            {
                ids.Add(card.Id);//берем ID ткущекй карты и добавляем в список
            }

            return ids;//возвр список
        }
    }

    //добавляет карту в колоду
    public void Add(Card card)
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));//проверяем что передали существующую карту 
        }

        if (IsFull)
        {
            throw new InvalidOperationException("Колода заполнена");//заполнена ли колода
        }

        _cards.Add(card);//добавляем карту 
    }

    //удаляет карту по ID
    public bool Remove(string cardId)
    {
        //ищем индекс карты в списке
        int index = _cards.FindIndex(card => card.Id == cardId);//возвращает первый индекс который подходит под условие

        //если не нашли, значит удалять нечего
        if (index < 0)
        {
            return false;
        }

        _cards.RemoveAt(index);//удаляем карту по индексу

        return true;//карта успешна удалена
    }

    //очищает колоду от всех карт
    public void Clear()
    {
        _cards.Clear();//удаляем все элементы списка .Clear встроенный метод списка
    }

    //изменяет максимальную вместимость колоды
    public void Resize(int newCapacity)
    {
        if (newCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(newCapacity), "Вместимость должна быть не менее 1");
        }

        //нельзя сделать колоду меньше, чем количество карт в ней
        if (newCapacity < _cards.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(newCapacity), "Новая емкость меньше, чем количество карт");
        }

        Capacity = newCapacity;
    }

    //создаёт отряд бойцов из карт в колоде
    public IReadOnlyList<IUnit> CreateSquad()
    {
        if (_cards.Count == 0)//проверяем пустая ли колода
        {
            throw new InvalidOperationException(
                "Невозможно создать отряд из пустой колоды");
        }

        List<IUnit> units = new List<IUnit>();//создаем пустой список вкоторый будем складывать бойцов

        //создаём бойца из каждой карты
        foreach (Card card in _cards)
        {
            IUnit unit = _unitFactory.Create(card);//используется UnitFactory для выдачи бойцу:ID, способности,
            //создает обьект Unit, вовзроащает через IUnit
            units.Add(unit);//добавляем бойца в список
        }

        return units;//возвращаем отряд
    }
}
