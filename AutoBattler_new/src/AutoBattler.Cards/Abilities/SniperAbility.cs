using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>снайпер: добавляет Value урона по цели, у которой осталось половина здоровья или меньше</summary>
public class SniperAbility : AbilityBase
{
    //бонус к урону из json
    public SniperAbility(int value) : base(value){}

    public override string Name => "Снайпер";

    public override string Description => $"+{Value} урона по цели, у которой осталась половина здоровья или меньше.";

    //добавляем урон, если у цели осталось половина здоровья или меньше
    public override int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage)
    {
        if (target.CurrentHealth * 2 <= target.MaxHealth)//проверяем половина здоровья или меньше
        {
            return damage + Value;
        }

        return damage;
    }
}