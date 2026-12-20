namespace AutoBattler.Contracts;

///<summary>выбор отряда игроком</summary>
public interface ISquadSelector
{
    ///<summary>игрок собирает отряд. Метод заканчивается, когда отряд полный и игрок подтвердил</summary>
    void EditDeck(string playerName, IDeck deck, IReadOnlyList<Card> availableCards);
}
