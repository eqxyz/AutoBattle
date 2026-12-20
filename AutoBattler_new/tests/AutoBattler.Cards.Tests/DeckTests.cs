using AutoBattler.Cards;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class DeckTests
{
    //вспомогательный метод для создания колоды с указанной вместимостью
    private static Deck NewDeck(int capacity = 3) => new(capacity, new UnitFactory());

    //проверяем что карты добавляются в том же порядке и что счетчики Count/IsFull работают верно
    [Fact]
    public void Add_PutsCardsInOrder_AndTracksCountAndIsFull()
    {
        Deck deck = NewDeck(2);

        deck.Add(TestData.MakeCard("a"));
        Assert.False(deck.IsFull); // 1 из 2 - не полная
        deck.Add(TestData.MakeCard("b"));

        Assert.Equal(2, deck.Count); //в колоде 2 карты
        Assert.True(deck.IsFull); //колода заполнена
        Assert.Equal(new[] { "a", "b" }, deck.CardIds); // порядок сохранен
    }

    //проверяем что при попытке добавить карту в заполненную колоду выбрасывается исключение
    [Fact]
    public void Add_WhenFull_Throws()
    {
        Deck deck = NewDeck(1);
        deck.Add(TestData.MakeCard("a")); //колода заполнена (вместимость 1)

        Assert.Throws<InvalidOperationException>(() => deck.Add(TestData.MakeCard("b")));
        Assert.Equal(1, deck.Count); //количество не изменилось
    }

    //проверяем что в колоду можно положить две одинаковые карты (дубликаты разрешены)
    [Fact]
    public void Add_AllowsDuplicates()
    {
        Deck deck = NewDeck(2);
        deck.Add(TestData.MakeCard("a"));
        deck.Add(TestData.MakeCard("a")); //вторая такая же карта

        Assert.Equal(new[] { "a", "a" }, deck.CardIds);
    }

    //проверяем что Remove удаляет только ОДНУ карту с указанным ID (первую найденную) если их несколько
    [Fact]
    public void Remove_RemovesOnlyOneMatchingCard()
    {
        Deck deck = NewDeck(3);
        deck.Add(TestData.MakeCard("a"));
        deck.Add(TestData.MakeCard("b"));
        deck.Add(TestData.MakeCard("a")); //две карты 'a'

        Assert.True(deck.Remove("a")); //удаляем одну 'a'

        Assert.Equal(new[] { "b", "a" }, deck.CardIds); //осталась вторая 'a'
    }

    //проверяем что если удалять несуществующий ID метод возвращает false и ничего не ломает
    [Fact]
    public void Remove_UnknownId_ReturnsFalse()
    {
        Deck deck = NewDeck();
        deck.Add(TestData.MakeCard("a"));

        Assert.False(deck.Remove("zzz")); //нет такой карты
        Assert.Equal(1, deck.Count); //колода не изменилась
    }

    //проверяем что Clear полностью очищает колоду
    [Fact]
    public void Clear_RemovesAllCards()
    {
        Deck deck = NewDeck();
        deck.Add(TestData.MakeCard("a"));

        deck.Clear();

        Assert.Equal(0, deck.Count); //колода пуста
    }

    //проверяем что после увеличения вместимости (Resize) в колоду можно добавить больше карт
    [Fact]
    public void Resize_Bigger_AllowsMoreCards()
    {
        Deck deck = NewDeck(1);
        deck.Add(TestData.MakeCard("a"));

        deck.Resize(3); //увеличиваем до 3

        Assert.Equal(3, deck.Capacity);
        Assert.False(deck.IsFull); //теперь не полная
        deck.Add(TestData.MakeCard("b")); //можно добавить еще
    }

    //проверяем что нельзя уменьшить вместимость колоды меньше чем в ней сейчас лежит карт
    [Fact]
    public void Resize_SmallerThanCardCount_Throws()
    {
        Deck deck = NewDeck(3);
        deck.Add(TestData.MakeCard("a"));
        deck.Add(TestData.MakeCard("b")); //лежит 2 карты

        Assert.Throws<ArgumentOutOfRangeException>(() => deck.Resize(1)); //нельзя сжать до 1
        Assert.Equal(3, deck.Capacity); //вместимость не изменилась
    }

    //проверяем что конструктор не принимает нулевую или отрицательную вместимость
    [Fact]
    public void Constructor_RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewDeck(0));
    }

    //проверяем что свойство Cards возвращает защищенную копию (ReadOnly) а не оригинальный список
    [Fact]
    public void Cards_IsReadOnlyView_NotTheInternalList()
    {
        Deck deck = NewDeck();
        deck.Add(TestData.MakeCard("a"));

        Assert.False(deck.Cards is List<Card>); //проверяем что это не оригинальный List<Card>
        Assert.Single(deck.Cards);
    }

    //проверяем что CreateSquad создает новых юнитов (с полным здоровьем и нужными статами) для каждой карты
    [Fact]
    public void CreateSquad_MakesOneFreshUnitPerCard_WithCardStatsAndAbility()
    {
        Deck deck = NewDeck();
        deck.Add(TestData.MakeCard("a", health: 80, damage: 12, type: "thorns"));
        deck.Add(TestData.MakeCard("b", health: 50, damage: 7, type: "armor"));

        IReadOnlyList<IUnit> squad = deck.CreateSquad();

        Assert.Equal(2, squad.Count);
        Assert.Equal(80, squad[0].CurrentHealth); //здоровье из карты 'a'
        Assert.Equal(12, squad[0].Damage); //урон из карты 'a'
        Assert.Equal("Шипы", squad[0].Ability.Name); //способность из карты 'a'
        Assert.Equal("Броня", squad[1].Ability.Name); //способность из карты 'b'
    }

    //проверяем что юниты из одной и той же карты независимы (урон одному не бьет по другому) и имеют разные ID
    [Fact]
    public void CreateSquad_UnitsOfTheSameCardAreIndependent_AndHaveUniqueIds()
    {
        Deck deck = NewDeck(2);
        Card card = TestData.MakeCard("a", health: 100);
        deck.Add(card);
        deck.Add(card); //две одинаковые карты

        IReadOnlyList<IUnit> squad = deck.CreateSquad();
        squad[0].TakeDamage(60); //бьем первого юнита

        Assert.Equal(40, squad[0].CurrentHealth); //первый потерял здоровье
        Assert.Equal(100, squad[1].CurrentHealth); //второй остался цел
        Assert.NotEqual(squad[0].Id, squad[1].Id); //у них разные ID
    }

    //проверяем что повторный вызов CreateSquad создает НОВЫХ юнитов с полным здоровьем (сбрасывает урон)
    [Fact]
    public void CreateSquad_CalledTwice_GivesFullHealthAgain()
    {
        Deck deck = NewDeck();
        deck.Add(TestData.MakeCard("a", health: 100));

        deck.CreateSquad()[0].TakeDamage(100); //убиваем первого юнита

        Assert.Equal(100, deck.CreateSquad()[0].CurrentHealth); //создаем отряд заново - здоровье должно быть полным
    }

    //проверяем что попытка создать отряд из пустой колоды выбрасывает исключение
    [Fact]
    public void CreateSquad_EmptyDeck_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => NewDeck().CreateSquad());
    }
}