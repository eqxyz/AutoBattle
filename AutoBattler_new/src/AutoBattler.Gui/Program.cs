using Avalonia;

namespace AutoBattler.Gui;

internal static class Program//класс с которого начинается запуск приложения
{
    [STAThread]//указывает что главный поток приложения должен работать в однопоточном режиме
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);//настраиваем Avalonia и запускаем приложение в режиме обычного окна

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();//создаем и настраиваем приложение Avalonia
}
