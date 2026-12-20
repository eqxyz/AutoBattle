
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

///<summary>боец в бою. здоровье меняется только через TakeDamage</summary>
public class Unit : IUnit
{
    //ссылка на карту с исходными характеристиками бойца
    private readonly Card _card;

    public Unit(int id, Card card, IAbility ability)//конструктор класса, данные ищ UnitFactory
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        if (ability == null)
        {
            throw new ArgumentNullException(nameof(ability));
        }

        _card = card;//сохраняем переданную карту в поле _card
        Ability = ability;
        Id = id;

        //при создании бойца текущее здоровье равно максимальному
        CurrentHealth = card.Health;
    }

    //уникальный идентификатор бойца в бою
    public int Id { get; }

    //характеристики берутся из карты
    public string Name
    {
        get { return _card.Name; }
    }

    public int MaxHealth
    {
        get { return _card.Health; }
    }

    public int Damage
    {
        get { return _card.Damage; }
    }

    //текущее здоровье
    public int CurrentHealth { get; private set; }

    //боец жив, пока здоровье больше нуля
    public bool IsAlive
    {
        get { return CurrentHealth > 0; }
    }

    //способность бойца
    public IAbility Ability { get; }

    ///<summary>наносит бойцу урон и возвращает фактически снятое здоровье</summary>
    public int TakeDamage(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount), "Damage cannot be negative.");
        }

        //не позволяем здоровью уйти ниже нуля
        int dealt = amount;

        if (dealt > CurrentHealth)
        {
            dealt = CurrentHealth;
        }

        CurrentHealth = CurrentHealth - dealt;

        return dealt;
    }

    ///<summary>создаёт снимок текущего состояния бойца</summary>
    //передает другим частям программы отдельный обьект с информацией о бойце
    public UnitSnapshot ToSnapshot()
    {
        return new UnitSnapshot(
            Id,
            Name,
            CurrentHealth,
            MaxHealth,
            Damage,
            Ability.Name
        );
    }
}
