
namespace AutoBattler.Contracts;

///<summary>сторона в бою</summary>
public enum BattleSide
{
    First,
    Second
}

///<summary>тип атаки</summary>
public enum AttackKind
{
    ///<summary>обычная атака</summary>
    Normal,

    ///<summary>удар от способности, например всплеск или шипы</summary>
    AbilityStrike
}

///<summary>карта из cards.json</summary>
public record Card(string Id, string Name, int Health, int Damage, AbilityData Ability);//record для хранения значений

///<summary>способность карты: тип и сила</summary>
public record AbilityData(string Type, int Value);

///<summary>удар от способности: цель и величина урона</summary>
public record AbilityStrike(IUnit Target, int Damage);

///<summary>уровень из levels.json. пустой AvailableCardIds означает, что разрешены все карты</summary>
public record LevelInfo(
    int Id,
    string Name,
    int SquadSize,
    int StartingHealth,
    int DamagePerSurvivor,
    IReadOnlyList<string>? AvailableCardIds = null);

///<summary>копия состояния бойца в определённый момент боя</summary>
public record UnitSnapshot(
    int UnitId, string Name, int CurrentHealth, int MaxHealth, int Damage, string AbilityName)
{
    ///<summary>проверяет, жив ли боец</summary>
    public bool IsAlive => CurrentHealth > 0;
}

///<summary>событие атаки в журнале боя. цель содержит состояние после удара</summary>
public record AttackEvent(
    int Turn,
    BattleSide AttackerSide,
    UnitSnapshot Attacker,
    UnitSnapshot Target,
    int DamageDealt,
    AttackKind Kind = AttackKind.Normal,
    IReadOnlyList<string>? AbilitiesTriggered = null)
{
    ///<summary>определяет сторону, которую атаковали</summary>
    public BattleSide TargetSide => AttackerSide == BattleSide.First ? BattleSide.Second : BattleSide.First;

    ///<summary>проверяет, погибла ли цель</summary>
    public bool TargetDied => !Target.IsAlive;

    ///<summary>возвращает названия сработавших способностей</summary>
    public IReadOnlyList<string> Triggered => AbilitiesTriggered ?? Array.Empty<string>();
}

///<summary>результат боя</summary>
public record BattleResult(
    BattleSide Winner,
    IReadOnlyList<UnitSnapshot> FirstSurvivors,
    IReadOnlyList<UnitSnapshot> SecondSurvivors,
    IReadOnlyList<AttackEvent> Events)
{
    ///<summary>определяет проигравшую сторону</summary>
    public BattleSide Loser => Winner == BattleSide.First ? BattleSide.Second : BattleSide.First;

    ///<summary>возвращает выживших победителя</summary>
    public IReadOnlyList<UnitSnapshot> WinnerSurvivors =>
        Winner == BattleSide.First ? FirstSurvivors : SecondSurvivors;
}

///<summary>имя и здоровье игрока для отображения</summary>
public record PlayerStatus(string Name, int Health);

///<summary>итог игры. если WinnerName равен null, значит ничья</summary>
public record GameOutcome(PlayerStatus First, PlayerStatus Second, string? WinnerName)
{
    ///<summary>проверяет, закончилась ли игра ничьей</summary>
    public bool IsDraw => WinnerName == null;
}
