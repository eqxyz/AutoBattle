
using AutoBattler.Cards;
using AutoBattler.Cards.Selection;
using AutoBattler.Contracts;
using AutoBattler.Game;
using AutoBattler.Game.Rendering;

//Здесь создаются все объекты и передаются друг другу через конструкторы

try
{//настраиваем консоль для работы с UTF-8
    System.Console.OutputEncoding = System.Text.Encoding.UTF8;
    System.Console.InputEncoding = System.Text.Encoding.UTF8;
}
catch (IOException)
{
    //консоли нет, кодировка не нужна
}

string? configDir = FindConfigDirectory();//ищем папку config автоматически

if (configDir == null)//выводим сообщение об ошибке если папака не нашлась
{
    System.Console.Error.WriteLine("Папка 'config' не найдена");
    System.Console.Error.WriteLine("Запустите игру из папки репозитория (там, где лежит config)");
    return 1;
}

string savesDir = Path.Combine(GetSavesParent(configDir), "saves");//определяем путь к папке, где будут храниться сохранения
//Path.Combine обьединяет части пути и получиться /project/saves

CardProvider cardProvider;//обьявляем переменную для обьекта CardProvider
LevelProvider levelProvider;

try
{
    cardProvider = CardProvider.LoadFromFile(//загружаем карты
        Path.Combine(configDir, "cards.json"));//формирует путь к файлу

    levelProvider = LevelProvider.LoadFromFile(//загружаем уровни
        Path.Combine(configDir, "levels.json"),
        cardProvider);
}
catch (ConfigurationException ex)//если при конфигурации возникли ошибки
{
    System.Console.Error.WriteLine($"Ошибка конфигурации: {ex.Message}");
    return 1;
}

SaveService saveService = new SaveService(//обьялвяем переменную для хранения обьекта сохранения игры
    Path.Combine(savesDir, "save.json"));//формируем путь к файлу срхранения



GameManager CreateGame(){ //собирает все необх обьекты и передает в GameManager

    return new GameManager(
        cardProvider,
        levelProvider,
        new DeckFactory(cardProvider),//Создаем обьект DeckFactory, в который передаем cardProvider
        new ConsoleSquadSelector(System.Console.In, System.Console.Out),//создаем обьект консоли
        new BattleService(),
        new BattleConsoleRenderer(System.Console.Out),
        saveService);
}

string Ask(string question, string fallback)
{
    System.Console.Write($"{question} [{fallback}]: ");

    string? answer = System.Console.ReadLine();

    if (string.IsNullOrWhiteSpace(answer))
    {
        return fallback;
    }

    return answer.Trim();
}

bool AskContinue()
{
    System.Console.Write("Enter: следующий уровень, q: сохранить и выйти: ");

    string? answer = System.Console.ReadLine();

    if (answer == null)
    {
        return false;
    }

    if (answer.Trim().Equals("q", StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    return true;
}

void PlayGame(GameManager game)
{
    try
    {
        GameOutcome? outcome = game.Run(AskContinue);

        if (outcome == null)
        {
            System.Console.WriteLine("Игра сохранена. В следующий раз выберите «Продолжить».");
        }

        System.Console.Write("Нажмите Enter, чтобы вернуться в меню: ");
        System.Console.ReadLine();
    }
    catch (EndOfStreamException)
    {
        System.Console.WriteLine("Ввод закрыт. Прогресс сохраняется после каждого уровня.");
    }
}

void NewGame()
{
    string first = Ask("Имя игрока 1", "Игрок 1");
    string second = Ask("Имя игрока 2", "Игрок 2");

    GameManager game = CreateGame();

    game.StartNew(first, second);

    PlayGame(game);
}

void ContinueGame()
{
    GameManager game = CreateGame();

    try
    {
        game.Resume();
    }
    catch (SaveDataException ex)
    {
        System.Console.WriteLine($"Не удалось загрузить сохранение: {ex.Message}");
        return;
    }

    PlayGame(game);
}

while (true)
{
    if (!System.Console.IsOutputRedirected)
    {
        System.Console.Clear();
    }

    System.Console.WriteLine();
    System.Console.WriteLine("=== AUTO BATTLER ===");
    System.Console.WriteLine("1) Новая игра");

    if (saveService.HasSave)
    {
        System.Console.WriteLine("2) Продолжить сохранённую игру");
    }

    System.Console.WriteLine("3) Выход");
    System.Console.Write("> ");

    string? choice = System.Console.ReadLine();

    if (choice == null)
    {
        return 0;
    }

    string menuChoice = choice.Trim();

    if (menuChoice == "1")
    {
        NewGame();
    }
    else if (menuChoice == "2" && saveService.HasSave)
    {
        ContinueGame();
    }
    else if (menuChoice == "3")
    {
        return 0;
    }
    else
    {
        System.Console.WriteLine("Неизвестный выбор.");
    }
}

string GetSavesParent(string configPath)
{
    string fullPath = Path.GetFullPath(configPath);
    string trimmedPath = Path.TrimEndingDirectorySeparator(fullPath);

    DirectoryInfo configInfo = new DirectoryInfo(trimmedPath);

    if (configInfo.Parent == null)
    {
        return ".";
    }

    return configInfo.Parent.FullName;
}

string? FindConfigDirectory()
{
    string[] startDirectories =
    {
        AppContext.BaseDirectory,
        Directory.GetCurrentDirectory()
    };

    foreach (string start in startDirectories)
    {
        DirectoryInfo? dir = new DirectoryInfo(start);

        while (dir != null)
        {
            string candidate = Path.Combine(dir.FullName, "config");

            if (File.Exists(Path.Combine(candidate, "cards.json")))
            {
                return candidate;
            }

            dir = dir.Parent;
        }
    }

    return null;
}
