namespace AutoBattler.Contracts;

/// <summary>Показывает игру на экране. Логики внутри нет.</summary>
public interface IBattleRenderer
{
    /// <summary>Уровень и здоровье игроков.</summary>
    void ShowLevelIntro(LevelInfo level, PlayerStatus first, PlayerStatus second);

    /// <summary>Отряды перед боем.</summary>
    void ShowRoster(PlayerStatus first, IReadOnlyList<UnitSnapshot> firstSquad,
                    PlayerStatus second, IReadOnlyList<UnitSnapshot> secondSquad);

    /// <summary>Одна атака.</summary>
    void ShowAttack(AttackEvent attack);

    /// <summary>Итог боя. Здоровье уже обновлено, healthLost: сколько потерял проигравший.</summary>
    void ShowBattleResult(BattleResult result, PlayerStatus winner, PlayerStatus loser, int healthLost);

    /// <summary>Итог игры.</summary>
    void ShowGameOver(GameOutcome outcome);
}
