using AutoBattler.Cards;
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class AbilityTests
{
    //проверяем что броня уменьшает входящий урон, но не ниже 1
    //не влияет на исходящий урон и не даёт контрудара
    [Fact]
    public void Armor_ReducesIncomingDamage_ButNeverBelowOne()
    {
        IAbility armor = new ArmorAbility(5);
        Unit owner = TestData.MakeUnit(1);
        Unit attacker = TestData.MakeUnit(2);

        //30 - 5 = 25, обычное уменьшение
        Assert.Equal(25, armor.ModifyIncomingDamage(owner, attacker, 30));
        //3 - 5 = -2, но урон не может быть меньше 1
        Assert.Equal(1, armor.ModifyIncomingDamage(owner, attacker, 3));
        //броня не влияет на исходящий урон
        Assert.Equal(30, armor.ModifyOutgoingDamage(owner, attacker, 30));
        //броня не наносит ответный удар
        Assert.Empty(armor.OnDamaged(owner, attacker));
    }

    //проверяем что снайпер добавляет урон только когда у цели половина здоровья или меньше
    [Fact]
    public void Sniper_AddsDamage_OnlyWhenTargetHasHalfHealthOrLess()
    {
        IAbility sniper = new SniperAbility(15);
        Unit owner = TestData.MakeUnit(1);
        Unit target = TestData.MakeUnit(2, health: 60);

        //при полном здоровье нет бонуса
        Assert.Equal(30, sniper.ModifyOutgoingDamage(owner, target, 30));

        //60 - 29 = 31 всё ещё больше половины поэтому бонуса нет
        target.TakeDamage(29);
        Assert.Equal(31, target.CurrentHealth);
        Assert.Equal(30, sniper.ModifyOutgoingDamage(owner, target, 30));

        //31 - 1 = 30 ровно половина => бонус применяется: 30 + 15 = 45
        target.TakeDamage(1);
        Assert.Equal(30, target.CurrentHealth);
        Assert.Equal(45, sniper.ModifyOutgoingDamage(owner, target, 30));
    }

    //Проверяем что засада добавляет урон только по цели с полным здоровьем
    [Fact]
    public void Ambush_AddsDamage_OnlyWhenTargetHasFullHealth()
    {
        IAbility ambush = new AmbushAbility(20);
        Unit owner = TestData.MakeUnit(1);
        Unit target = TestData.MakeUnit(2, health: 60);

        //цель с полным здоровьем => бонус применяется: 35 + 20 = 55
        Assert.Equal(55, ambush.ModifyOutgoingDamage(owner, target, 35));

        //цель потеряла 1 HP => бонуса больше нет
        target.TakeDamage(1);
        Assert.Equal(35, ambush.ModifyOutgoingDamage(owner, target, 35));
    }

    //Проверяем что сплэш бьёт следующего живого врага после цели, а не саму цель
    [Fact]
    public void Splash_HitsNextLivingEnemy_NotTheTarget()
    {
        IAbility splash = new SplashAbility(10);
        Unit owner = TestData.MakeUnit(1);
        Unit first = TestData.MakeUnit(2);
        Unit second = TestData.MakeUnit(3);
        Unit third = TestData.MakeUnit(4);

        //сплэш бьёт следующего живого врага после цели, а не саму цель
        var strikes = splash.OnAttack(owner, first, new IUnit[] { first, second, third });

        var strike = Assert.Single(strikes);
        Assert.Same(second, strike.Target);
        Assert.Equal(10, strike.Damage);
    }

    //Проверяем что сплэш пропускает мёртвых врагов и бьёт следующего живого
    [Fact]
    public void Splash_SkipsDeadEnemies()
    {
        IAbility splash = new SplashAbility(10);
        Unit owner = TestData.MakeUnit(1);
        Unit first = TestData.MakeUnit(2);
        Unit dead = TestData.MakeUnit(3);
        Unit third = TestData.MakeUnit(4);
        dead.TakeDamage(1000); //убиваем второго врага

        //мёртвый враг пропускается, сплэш попадает в третьего
        var strike = Assert.Single(splash.OnAttack(owner, first, new IUnit[] { first, dead, third }));

        Assert.Same(third, strike.Target);
    }

    //проверяем  если других врагов нет, сплэш ничего не делает
    [Fact]
    public void Splash_NoOtherEnemy_DoesNothing()
    {
        IAbility splash = new SplashAbility(10);
        Unit owner = TestData.MakeUnit(1);
        Unit only = TestData.MakeUnit(2);

        //других врагов нет поэтому сплэш ничего не делает
        Assert.Empty(splash.OnAttack(owner, only, new IUnit[] { only }));
    }

    //проверяем что шипы наносят ответный удар атакующему и не уменьшают входящий урон
    [Fact]
    public void Thorns_ReturnsStrikeAgainstAttacker()
    {
        IAbility thorns = new ThornsAbility(5);
        Unit owner = TestData.MakeUnit(1);
        Unit attacker = TestData.MakeUnit(2);

        //шипы наносят ответный удар атакующему
        var strike = Assert.Single(thorns.OnDamaged(owner, attacker));

        Assert.Same(attacker, strike.Target);
        Assert.Equal(5, strike.Damage);
        //шипы не уменьшают входящий урон
        Assert.Equal(30, thorns.ModifyIncomingDamage(owner, attacker, 30));
    }

    //проверяем нулевое и отрицательное значение способности отклоняются
    [Fact]
    public void ZeroValue_IsRejected()
    {
        //значение способности должно быть положительным
        Assert.Throws<ArgumentOutOfRangeException>(() => new ArmorAbility(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ThornsAbility(-1));
    }

    //проверяем что фабрика создаёт способность по типу без учёта регистра и возвращает корректное имя
    [Theory]
    [InlineData("armor", "Броня")]
    [InlineData("SNIPER", "Снайпер")]
    [InlineData("Ambush", "Засада")]
    [InlineData("splash", "Всплеск")]
    [InlineData("thorns", "Шипы")]
    public void Factory_CreatesAbilityByType_IgnoringCase(string type, string expectedName)
    {
        //фабрика создаёт способность по типу без учёта регистра
        IAbility ability = AbilityFactory.Create(new AbilityData(type, 5));

        Assert.Equal(expectedName, ability.Name);
        Assert.False(string.IsNullOrWhiteSpace(ability.Description));
        Assert.True(AbilityFactory.IsKnown(type));
    }

    //проверяем что неизвестный тип не считается известным и приводит к ConfigurationException.
    [Fact]
    public void Factory_UnknownType_ThrowsConfigurationException()
    {
        //неизвестный тип не считается известным и приводит к ошибке конфигурации
        Assert.False(AbilityFactory.IsKnown("fireball"));
        Assert.False(AbilityFactory.IsKnown(null));
        Assert.Throws<ConfigurationException>(() => AbilityFactory.Create(new AbilityData("fireball", 5)));
    }

    //проверяем что недопустимое значение на уровне фабрики оборачивается в ConfigurationException.
    [Fact]
    public void Factory_InvalidValue_ThrowsConfigurationException()
    {
        //нулевое значение оборачивается в ConfigurationException на уровне фабрики
        Assert.Throws<ConfigurationException>(() => AbilityFactory.Create(new AbilityData("armor", 0)));
    }
}