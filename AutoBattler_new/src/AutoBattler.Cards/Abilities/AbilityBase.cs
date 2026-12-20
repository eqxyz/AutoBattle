
using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>базовый класс для способностей. по умолчанию ничего не меняет, каждая способность переопределяет нужный метод</summary>
public abstract class AbilityBase : IAbility
{
    //пустой результат для методов, которые не добавляют удары
    //IReadOnlyList чтобы нельзя было изменить н/р в SplashAbility
    private static readonly IReadOnlyList<AbilityStrike> NoStrikes = Array.Empty<AbilityStrike>();

    //value — число из cards.json, оно должно быть больше 0
    protected AbilityBase(int value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Значение способности должно быть больше 0");
        }

        Value = value;
    }

    //название способности
    public abstract string Name { get; }

    //описание для логов
    public abstract string Description { get; }

    ///<summary>число способности из cards.json</summary>
    protected int Value { get; }

    //изменяет исходящий урон. по умолчанию не меняет
    public virtual int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage)
    {
        return damage;
    }

    //изменяет входящий урон. по умолчанию не меняет
    public virtual int ModifyIncomingDamage(IUnit owner, IUnit attacker, int damage)
    {
        return damage;
    }

    //дополнительные удары после атаки. по умолчанию их нет
    public virtual IReadOnlyList<AbilityStrike> OnAttack(IUnit owner, IUnit target, IReadOnlyList<IUnit> enemies)
    {
        return NoStrikes;
    }

    //дополнительные удары после получения урона. по умолчанию их нет
    public virtual IReadOnlyList<AbilityStrike> OnDamaged(IUnit owner, IUnit attacker)
    {
        return NoStrikes;
    }
}
