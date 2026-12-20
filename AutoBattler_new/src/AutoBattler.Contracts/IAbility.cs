namespace AutoBattler.Contracts;

///<summary>Способность бойца, сама ничего не меняет, только возвращает значения и применяет их <see cref="IBattleService"/></summary>
public interface IAbility
{
    string Name { get; }

    ///<summary>Описание для игрока</summary>
    string Description { get; }

    ///<summary>меняет урон, который наносит владелец</summary>
    int ModifyOutgoingDamage(IUnit owner, IUnit target, int damage);

    ///<summary>меняет урон, который получает владелец</summary>
    int ModifyIncomingDamage(IUnit owner, IUnit attacker, int damage);

    ///<summary>дополнительные удары после атаки владельца.В enemies живые враги</summary>
    IReadOnlyList<AbilityStrike> OnAttack(IUnit owner, IUnit target, IReadOnlyList<IUnit> enemies);

    ///<summary>Дополнительные удары, когда владельца ударили и он выжил</summary>
    ///чтобы испольняющий код не мог изменить список, а только прочитать
    IReadOnlyList<AbilityStrike> OnDamaged(IUnit owner, IUnit attacker);
}
