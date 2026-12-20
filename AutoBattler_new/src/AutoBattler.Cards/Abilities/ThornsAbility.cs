using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>шипы: если владелец выжил после удара, наносит атакующему урон, равный Value</summary>
public class ThornsAbility : AbilityBase
{
    //урон шипов из json
    public ThornsAbility(int value) : base(value){}//вызывается конструктор родительского класса и передается value 

    public override string Name => "Шипы";

    public override string Description => $"Если выжил после удара, наносит {Value} урона атакующему.";

    //возвращаем ответный удар атакующему
    //принимает кто получил урон и кто нанес урон
    public override IReadOnlyList<AbilityStrike> OnDamaged(IUnit owner, IUnit attacker)
    {
        AbilityStrike strike = new AbilityStrike(attacker, Value);//создаем ответный удар

        return new List<AbilityStrike> { strike };
    }
}