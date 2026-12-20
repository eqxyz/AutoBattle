using AutoBattler.Cards;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class UnitTests
{
    //Проверяем что новый боец стартует с полным здоровьем и характеристиками из карты
    [Fact]
    public void NewUnit_HasFullHealthAndCardStats()
    {
        Unit unit = TestData.MakeUnit(1, health: 80, damage: 12);

        //d начале боя текущее hp = максимальному
        Assert.Equal(80, unit.CurrentHealth);
        Assert.Equal(80, unit.MaxHealth);
        //урон и имя берутся из карты
        Assert.Equal(12, unit.Damage);
        Assert.True(unit.IsAlive);
        Assert.Equal("Card c1", unit.Name);
    }

    //Проверяем что TakeDamage списывает здоровье и возвращает сколько урона реально снято
    [Fact]
    public void TakeDamage_ReducesHealthAndReturnsDealtDamage()
    {
        Unit unit = TestData.MakeUnit(1, health: 100);

        int dealt = unit.TakeDamage(30);

        //снято 30, осталось 70
        Assert.Equal(30, dealt);
        Assert.Equal(70, unit.CurrentHealth);
    }

    //если урона больше чем hp, то здоровье не уходит в минус, а боец умирает
    [Fact]
    public void TakeDamage_Overkill_StopsAtZeroAndUnitDies()
    {
        Unit unit = TestData.MakeUnit(1, health: 20);

        int dealt = unit.TakeDamage(50);

        //реально снято только 20 (сколько было) hp = 0, боец мёртв
        Assert.Equal(20, dealt);
        Assert.Equal(0, unit.CurrentHealth);
        Assert.False(unit.IsAlive);
    }

    //jтрицательный урон => ошибка, значит должно быть исключение
    [Fact]
    public void TakeDamage_NegativeAmount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TestData.MakeUnit(1).TakeDamage(-1));
    }

    //снимок хранит состояние на момент вызова и не меняется после
    [Fact]
    public void ToSnapshot_CopiesCurrentStateAndDoesNotChangeLater()
    {
        Unit unit = TestData.MakeUnit(7, health: 100, damage: 15, type: "thorns");
        unit.TakeDamage(40); //hp с 100 -> 60

        UnitSnapshot snapshot = unit.ToSnapshot();
        unit.TakeDamage(10); //hp c  60 -> 50, но снимок уже сделан

        //снимок показывает состояние на момент вызова HP = 60, а не 50
        Assert.Equal(7, snapshot.UnitId);
        Assert.Equal(60, snapshot.CurrentHealth);
        Assert.Equal(100, snapshot.MaxHealth);
        Assert.Equal(15, snapshot.Damage);
        Assert.Equal("Шипы", snapshot.AbilityName);
        Assert.True(snapshot.IsAlive);
    }

    //конструктор не принимает null вместо карты или способности
    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        //null вместо карты
        Assert.Throws<ArgumentNullException>(() => new Unit(1, null!, new Abilities.ArmorAbility(1)));
        //null вместо способности
        Assert.Throws<ArgumentNullException>(() => new Unit(1, TestData.MakeCard(), null!));
    }
}