using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

///<summary>делает бойцов из карт</summary>
public class UnitFactory
{
    private int _nextId = 1;//счетчик ID для каждого созданного бойца

    ///<summary>создаёт бойца из карты</summary>
    public IUnit Create(Card card)
    {
        if (card == null)
        {
            throw new ArgumentNullException(nameof(card));
        }

        IAbility ability = AbilityFactory.Create(card.Ability);//создаем способность

        Unit unit = new Unit(_nextId, card, ability);//создаем обьект бойца,передвая id,карту,способность 

        _nextId++;

        return unit;
    }
}