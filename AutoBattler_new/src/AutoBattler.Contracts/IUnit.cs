namespace AutoBattler.Contracts;

///<summary>боец в бою</summary>
public interface IUnit
{   
    //свойства бойца
    int Id { get; }
    string Name { get; }
    int MaxHealth { get; }
    int CurrentHealth { get; }
    int Damage { get; }
    bool IsAlive { get; }

    ///<summary>способность бойца</summary>
    IAbility Ability { get; }//у каждого бойца должна быть способность

    ///<summary>Получает урон, здоровье не ниже 0</summary>
    ///<returns>Сколько урона реально получено</returns>
    ///<exception cref="ArgumentOutOfRangeException">Урон меньше 0</exception>
    int TakeDamage(int amount);

    ///<summary>копия состояния бойца</summary>
    UnitSnapshot ToSnapshot();
}
