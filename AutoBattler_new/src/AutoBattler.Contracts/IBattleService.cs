namespace AutoBattler.Contracts;

/// <summary>Проводит бой. На экран ничего не выводит.</summary>
public interface IBattleService
{
    /// <summary>Проводит бой двух отрядов.</summary>
    /// <exception cref="ArgumentException">Отряд пустой или в нём есть мёртвые.</exception>
    BattleResult Fight(IReadOnlyList<IUnit> firstSquad, IReadOnlyList<IUnit> secondSquad);
}
