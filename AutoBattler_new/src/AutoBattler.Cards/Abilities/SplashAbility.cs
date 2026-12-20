using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>всплеск: после атаки бьёт следующего живого врага на урон, равный Value</summary>
public class SplashAbility : AbilityBase
{
    //урон всплеска из json
    public SplashAbility(int value) : base(value){}//вызывается конструктор родительского класса и передается value 

    public override string Name => "Всплеск";

    public override string Description => $"После атаки наносит {Value} урона следующему живому врагу.";

    //ищем первого живого врага, кроме основной цели, и наносим ему урон
    public override IReadOnlyList<AbilityStrike> OnAttack(IUnit owner, IUnit target, IReadOnlyList<IUnit> enemies)
    {
        foreach (IUnit enemy in enemies)//перебираем противников по очереди
        {
            if (enemy.IsAlive && enemy.Id != target.Id)//противник должен быть жив и не совпадать с осн. целью атаки
            {
                AbilityStrike strike = new AbilityStrike(enemy, Value);//создается обьект доп.удара

                return new List<AbilityStrike> { strike };//возвращаем список с одним доп ударом
            }
        }

        //если подходящих врагов нет, возвращаем результат базового метода
        return base.OnAttack(owner, target, enemies);
    }
}