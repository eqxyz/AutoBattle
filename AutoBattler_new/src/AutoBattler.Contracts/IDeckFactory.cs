namespace AutoBattler.Contracts;

///<summary>создаёт колоды</summary>
public interface IDeckFactory
{
    ///<summary>пустая колода</summary>
    IDeck Create(int capacity);

    ///<summary>собирает колоду по списку id карт (для загрузки сохранения)</summary>
    IDeck Restore(int capacity, IEnumerable<string> cardIds);
}
