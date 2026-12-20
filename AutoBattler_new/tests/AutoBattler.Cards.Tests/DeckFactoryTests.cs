using AutoBattler.Cards;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class DeckFactoryTests
{
    //проверяем что фабрика создает пустую колоду с заданной вместимостью
    [Fact]
    public void Create_GivesEmptyDeckWithCapacity()
    {
        IDeck deck = new DeckFactory(TestData.Cards()).Create(4);

        Assert.Equal(4, deck.Capacity); //вместимость правильная
        Assert.Equal(0, deck.Count); //колода пустая
    }

    //проверяем что Restore собирает колоду из ID карт в том же порядке
    [Fact]
    public void Restore_BuildsDeckFromCardIdsInOrder()
    {
        IDeck deck = new DeckFactory(TestData.Cards()).Restore(3, new[] { "tank", "warrior", "tank" });

        Assert.Equal(new[] { "tank", "warrior", "tank" }, deck.CardIds); //порядок сохранен
        Assert.Equal(180, deck.Cards[0].Health); //у первой карты здоровье танка
        Assert.Equal(3, deck.Capacity);
    }

    //проверяем что при восстановлении с несуществующим ID карты выбрасывается исключение
    [Fact]
    public void Restore_UnknownCardId_ThrowsArgumentException()
    {
        var factory = new DeckFactory(TestData.Cards());

        var ex = Assert.Throws<ArgumentException>(() => factory.Restore(2, new[] { "warrior", "ghost" }));
        Assert.Contains("ghost", ex.Message); //в тексте ошибки – есть имя плохой карты
    }

    //проверяем что нельзя восстановить колоду с картами больше ее вместимости
    [Fact]
    public void Restore_MoreCardsThanCapacity_ThrowsArgumentException()
    {
        var factory = new DeckFactory(TestData.Cards());

        Assert.Throws<ArgumentException>(() => factory.Restore(1, new[] { "warrior", "tank" }));
    }

    //проверяем что невалидная вместимость '0' при восстановлении вызывает ошибку
    [Fact]
    public void Restore_InvalidCapacity_ThrowsArgumentException()
    {
        var factory = new DeckFactory(TestData.Cards());

        Assert.Throws<ArgumentOutOfRangeException>(() => factory.Restore(0, Array.Empty<string>()));
    }

    //проверяем что колоды созданные одной фабрикой выдают юнитов с разными ID
    [Fact]
    public void DecksFromOneFactory_ProduceUnitsWithDifferentIds()
    {
        var factory = new DeckFactory(TestData.Cards());
        IDeck first = factory.Restore(1, new[] { "warrior" });
        IDeck second = factory.Restore(1, new[] { "warrior" });

        Assert.NotEqual(first.CreateSquad()[0].Id, second.CreateSquad()[0].Id); //ID уникальны
    }
}