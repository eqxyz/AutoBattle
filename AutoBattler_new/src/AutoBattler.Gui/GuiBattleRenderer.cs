using Avalonia.Threading;
using AutoBattler.Contracts;

namespace AutoBattler.Gui;

/// <summary>
/// Показ боя в окне (вместо BattleConsoleRenderer). Вызывается из потока игры,
/// сам ничего не считает: передаёт данные окну и делает паузы, чтобы бой можно было разглядеть.
/// </summary>
public sealed class GuiBattleRenderer : IBattleRenderer
{
    private const int PauseMs = 650;//пауза после каждой фазы атаки в обычном режиме
    private const int FastPauseMs = 100;//пауза после каждой фазы атаки в быстром режиме
    private const int RosterPauseMs = 1200;//пауза после отображения отрядов перед началом боя

    private readonly MainWindow _window;//ссылка на главное окно для отображения боя

    public GuiBattleRenderer(MainWindow window)//получаем главное окно при создании обьекта
    {
        _window = window;
    }

    public void ShowLevelIntro(LevelInfo level, PlayerStatus first, PlayerStatus second)//показывает информацию о начале уровня
    {
        Dispatcher.UIThread.Invoke(() => _window.ShowLevelIntro(level, first, second));//передаем информацю об уровне и игроках в главное меню
    }

    public void ShowRoster(PlayerStatus first, IReadOnlyList<UnitSnapshot> firstSquad,
                           PlayerStatus second, IReadOnlyList<UnitSnapshot> secondSquad)//показывает бойцов обоих игроков перед началом боя
    {
        Dispatcher.UIThread.Invoke(() => _window.ShowRoster(first, firstSquad, second, secondSquad));//передаем данные об игроках и их отрядах в главное окно
        Thread.Sleep(RosterPauseMs);//делаем паузу после удара
    }

    public void ShowAttack(AttackEvent attack)//отображает одну атаку в две визуальные фазы
    {
        // Фаза 1: атакующий выбегает
        // Фаза 2: удар. Между ними пауза чтобы было видно что происходит
        Dispatcher.UIThread.Invoke(() => _window.ShowAttackStart(attack));
        Thread.Sleep(_window.Fast ? FastPauseMs : PauseMs);//ждем 100 или 650 миллисекунд в зависимости от режима скорости

        Dispatcher.UIThread.Invoke(() => _window.ShowAttackHit(attack));//показываем результат удара
        Thread.Sleep(_window.Fast ? FastPauseMs : PauseMs);//делаем паузу после удара
    }

    public void ShowBattleResult(BattleResult result, PlayerStatus winner, PlayerStatus loser, int healthLost)//показывает результат отдельного боя
    {
        Dispatcher.UIThread.Invoke(() => _window.ShowBattleResult(result, winner, loser, healthLost));//передаем результат боя в главное меню
    }

    public void ShowGameOver(GameOutcome outcome)//показываем итог всей игры
    {
        Dispatcher.UIThread.Invoke(() => _window.ShowGameOver(outcome));//передаем итог игры в главное окно
    }
}
