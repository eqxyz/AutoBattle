using Avalonia;//сама библиотека
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace AutoBattler.Gui;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);//вызывается Initialize() и выполняется AvaloniaXamlLoader
    //загрузчик нахолит разметку App.xaml и она загружается в приложение

    //метод вызывается после завершении инициализации фреймворка
    public override void OnFrameworkInitializationCompleted()
    {
        //Проверяем, запущено ли приложение в обычном оконном режиме. Если да получаем объект управления окном в переменную desktop
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();//создаем главное окно AutoBattler и назн его осн окном

        base.OnFrameworkInitializationCompleted();//Вызываем исходный метод родительского класса Application, чтобы завершить стандартную инициализацию Avalonia
    }
}
