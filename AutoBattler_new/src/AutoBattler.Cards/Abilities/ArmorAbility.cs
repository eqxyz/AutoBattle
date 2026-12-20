using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>броня: уменьшает входящий урон на Value, но оставляет минимум 1 урона</summary>
public class ArmorAbility : AbilityBase
{
    //сила брони из json
    public ArmorAbility(int value) : base(value){}

    public override string Name => "Броня";

    public override string Description => $"Получает на {Value} урона меньше от каждого удара (но не меньше 1).";

    //уменьшаем входящий урон, но не ниже 1
    public override int ModifyIncomingDamage(IUnit owner, IUnit attacker, int damage)
    {
        int result = damage - Value;

        if (result < 1)
        {
            result = 1;
        }

        return result;
    }
}