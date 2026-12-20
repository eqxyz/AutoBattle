
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

///<summary>создаёт колоды, в том числе из списка id для загрузки сохранения</summary>
public class DeckFactory : IDeckFactory
{
    //провайдер карт, чтобы по ID находить нужную карту
    private readonly ICardProvider _cards;

    //фабрика бойцов, которая передаётся в каждую новую колоду
    private readonly UnitFactory _units;

    public DeckFactory(ICardProvider cards, UnitFactory? units = null)//конструктор 
    {
        if (cards == null)//проверяем что провайдер карт передан
        //без провайдера нувозмодно будет восстанавливать колодоу по ID
        {
            throw new ArgumentNullException(nameof(cards));
        }

        _cards = cards;//сохраняем переданный CardProvider в поле

        if (units == null)//проверяем передали ли фабрику бойцов
        {
            _units = new UnitFactory();//если нет создаем новую
        }
        else
        {
            _units = units;//если передали то сохраняем в поле
        }
    }

    //создаёт пустую колоду заданной вместимости
    public IDeck Create(int capacity)
    {
        return new Deck(capacity, _units);
    }

    //восстанавливает колоду из сохранения
    public IDeck Restore(int capacity, IEnumerable<string> cardIds)
    {
        if (cardIds == null)
        {
            throw new ArgumentNullException(nameof(cardIds));
        }

        //создаём пустую колоду нужного размера
        Deck deck = new Deck(capacity, _units);

        //проходим по каждому ID из сохранения
        foreach (string id in cardIds)
        {
            Card card;

            try
            {
                //пытаемся найти карту по ID
                card = _cards.GetById(id);
            }
            catch (KeyNotFoundException)
            {
                //если карты с таким ID нет, сохранение неисправно
                throw new ArgumentException(
                    $"Неизвестная карта '{id}'.", nameof(cardIds));
            }

            //проверяем, вмещается ли карта в колоду
            if (deck.IsFull)
            {
                throw new ArgumentException(
                    "Карт больше, чем вмещает колода.", nameof(cardIds));
            }

            //добавляем карту в колоду
            deck.Add(card);
        }

        return deck;
    }
}
