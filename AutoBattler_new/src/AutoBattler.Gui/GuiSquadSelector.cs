using Avalonia.Threading;
using AutoBattler.Contracts;

namespace AutoBattler.Gui;

///<summary> Выбор отряда в окне (вместо ConsoleSquadSelector). Вызывается из потока игры: 
///показывает экран выбора и ждёт, пока игрок нажмёт «Готово».
///</summary>
public sealed class GuiSquadSelector : ISquadSelector
{
    private readonly MainWindow _window;//ссылка на главное окно, через которое показываем экран выбора

    public GuiSquadSelector(MainWindow window)//получаем главное окно при создании объекта
    {
        _window = window;//сохраняем переданное окно
    }

    public void EditDeck(string playerName, IDeck deck, IReadOnlyList<Card> availableCards)//показывает выбор отряда и ожидает завершения выбора
    {
        var done = new ManualResetEventSlim();//создаем событие, через которое окно сообщит об окончании выбора

        //окном можно управлять только из его потока
        Dispatcher.UIThread.Invoke(() => _window.ShowSelect(playerName, deck, availableCards, done));//передаем данные в главное окно и показываем экран выбора

        //поток игры спит, пока окно не вызовет done.Set()
        done.Wait();//останавливаем игровой поток, пока игрок не нажмет кнопку Готово
    }
}
