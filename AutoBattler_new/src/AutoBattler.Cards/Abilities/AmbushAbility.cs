using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>засада: добавляет Value урона по цели с полным здоровьем</summary>
public class AmbushAbility : AbilityBase
{
    //бонус к урону из json
    public AmbushAbility(int value) : base(value){}

    public override string Name => "Засада";

    public override string Description => $"+{Value} урона по цели с полным здоровьем.";

    //добавляем урон, если цель не потеряла здоровье
    public override int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage)
    {
        if (target.CurrentHealth == target.MaxHealth)
        {
            return damage + Value;
        }

        return damage;
    }
}