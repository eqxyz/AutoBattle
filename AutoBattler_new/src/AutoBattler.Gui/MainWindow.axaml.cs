using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using AutoBattler.Cards;
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;
using AutoBattler.Game;

namespace AutoBattler.Gui;

///<summary>Единственное окно игры. Показывает три экрана меню, выбор отряда, бой </summary>
public partial class MainWindow : Window
{
    private CardProvider? _cards;
    private LevelProvider? _levels;
    private SaveService? _saves;
    private string _startError = "";

    //Экран выбора отряда
    private string _playerName = "";
    private IDeck? _deck;
    private IReadOnlyList<Card> _available = new List<Card>();
    private ManualResetEventSlim? _selectDone;//GuiSquadSelector вызывает ShowSelect() и передает сюда обьект done
    //игровой поток ждет пока игрок выберет карты, игрок нажимает готово, вызывается Done_Click() и там выполняется _selectDone.Set()

    private ManualResetEventSlim? _continueDone;//используется для ожидания ответа игрока после завершения уровня
    private bool _continueAnswer;

    //cтроки бойцов на экране боя. Ключ: номер бойца (UnitId).
    private Dictionary<int, UnitRow> _rows = new Dictionary<int, UnitRow>();

    private class UnitRow//хранит все элементы интерфейса которые относяться к одному бойцу 
    {
        public StackPanel Panel;//панель внутри которой нахрдлиться боец
        public Border Box;//рамка бойца
        public TextBlock Icon;//иконка бойцыа
        public TextBlock Dmg;//текст с нанесенным уроном
        public ProgressBar Bar;//полоска здоровья
        public TextBlock Hp;//текст с ткущим здоровьем

        public UnitRow(StackPanel panel, Border box, TextBlock icon, TextBlock dmg, ProgressBar bar, TextBlock hp)//конструктор
        {
            Panel = panel;
            Box = box;
            Icon = icon;
            Dmg = dmg;
            Bar = bar;
            Hp = hp;
        }
    }

    private const double UnitWidth = 150;
    private volatile bool _fast;

    public MainWindow()//конструктор, вызывается из App.axaml 
    {
        InitializeComponent();//загружает разметку Mainwindow.axaml
        LoadConfig();//загружает карты, уровни и настройки сохранений
        ShowMenu();//показывает главное меню
    }


    // Запуск: читаем cards.json и levels.json
    private void LoadConfig()//загружает карты через CardProvider, уровни через LevelProvider и создает SaveService
    {
        string configDir = Path.Combine(Directory.GetCurrentDirectory(), "config");//получаем путь к папке config

        try
        {
            _cards = CardProvider.LoadFromFile(Path.Combine(configDir, "cards.json"));
            //Path.Combine() – собирает путь к файлу
            //CardProvider.LoadFromFile() читает cards.json, создаёт объект CardProvider и возвращает его

            _levels = LevelProvider.LoadFromFile(Path.Combine(configDir, "levels.json"), _cards);//загружает уровни из levels.json

            string savePath = Path.Combine(Directory.GetCurrentDirectory(), "saves", "save.json");//получаем путь к файлу сохранения

            _saves = new SaveService(savePath);//создаем SaveService – объект, который отвечает за сохранение игры
        }
        catch (ConfigurationException ex)
        {
            _startError = "Ошибка конфигурации: " + ex.Message;//сохраняем текст ошибки конфигурации
        }
    }


    // Экран 1: меню
    private void ShowMenu(string message = "")//отображает главное меню
    {
        if (message != "")//проверяем что сообщение не пустое
        {
            MessageText.Text = message;//меняем текст элемента интерфейса
        }
        else
        {
            MessageText.Text = _startError;
        }

        NewGameButton.IsEnabled = _saves != null;//проверяем доступность кнопки новой игры
        ContinueButton.IsEnabled = _saves != null && _saves.HasSave;//проверяем доступность продолжения
        //сохранение доступно если оно существует и если HasSave сообщает что сохранение найдено 
        ShowOnly(MenuPanel);//показываем меню и скрываем остальные элементы
    }


    //параметры метода - это параметры которые Avalonia передаёт при нажатии кнопки
    //sender – обьект который вызвал событие
    //RoutedEventArgs - тип данных, описывающий событие интерфейса, e - информация о произошедшем событии
    private void NewGame_Click(object? sender, RoutedEventArgs e)//метод вызывается когда пользователь нажимает кнопку Новая игра в главном меню
    {
        //получаем имена игроков из текстовых полей, если поле пустое, используем имя по умолчанию
        string first = NameOrDefault(Name1Box.Text, "Игрок 1");
        string second = NameOrDefault(Name2Box.Text, "Игрок 2");

        GameManager game = CreateGame();//создаем GameManager, который управляет игровым процессом и получает необходимые зависимости
        try
        {
            game.StartNew(first, second);//создаем новую игру и передаем ей имена двух игроков
        }
        catch (Exception ex)//если при создании новой игры позникает ошибка
        {
            ShowMenu("Не удалось начать игру: " + ex.Message);//возвращаем главное меню и показываем текст ошибки
            return;//прекращаем выполнение метода чтобы игра не запускалась
        }

        RunGame(game);//запускаем игровой процесс для создания игры
    }

    private void Continue_Click(object? sender, RoutedEventArgs e)//Этот метод вызывается когда пользователь нажимает кнопку Продолжить в главном меню
    {
        GameManager game = CreateGame();//создаем GameManager который управляет игровым процессом и получает необходимые зависимости
        try
        {
            game.Resume();//загружаем сохранение и восстанавливаем состояние игры
        }
        catch (SaveDataException ex)
        {
            ShowMenu("Не удалось загрузить сохранение: " + ex.Message);//возвращаем главное меню и показываем причину ошибки
            return;//прекращаем выполнение метода чтобы не запускать игру с ошибкой
        }

        RunGame(game);//если сохранение загрузилось успешно, запускаем игровой процесс
    }

    private static string NameOrDefault(string? text, string fallback)//проверяет введенное имя и возвращает имя по умолчанию если поле пустое
    {
        if (string.IsNullOrWhiteSpace(text))//проверяем равна ли строка null, пустая ли она или состоит только из пробелов
        {
            return fallback;//возвращаем имя по умолчанию
        }

        return text.Trim();//убираем пробелы и возвр результат
    }

    private GameManager CreateGame()//создает GameManager и передает ему все обьекты, которые нужны для управления игрой
    {
        //проверяем загрузилилсь ли карты, уровни и сервис сохранений
        if (_cards == null || _levels == null || _saves == null)
        {
            throw new InvalidOperationException("Не удалось загрузить конфигурацию игры.");
        }

        //создаем GameManager и передаем ему объекты через конструктор
        GameManager game = new GameManager(
            _cards,
            _levels,
            new DeckFactory(_cards),
            new GuiSquadSelector(this),
            new BattleService(),
            new GuiBattleRenderer(this),
            _saves);

        return game;//возвр созданный GameManager тому методу, который вызвал CreateGame()
    }

    //RunGame() запускает игровой процесс
    //игра выполняется в отдельном потоке, чтобы графический интерфейс не зависал во время боя
    private async void RunGame(GameManager game)
    {
        ShowOnly(BattlePanel);//показываем экран боя и скрываем остальные панели

        GameOutcome? outcome = null;//переменная для хранения результата игры, пока что он отсутств
        string? error = null;//переменная для хранения текста ошибки
        try
        {
            //запускаем game.Run() в отдельном потоке, чтобы интерфейс продолжал работать
            //AskContinue передается в игру как метод для получения ответа игрока после завершения уровня
            outcome = await Task.Run(() => game.Run(AskContinue));
            //await ожидает завершения игры, не блокируя графический интерфейс
            //после завершения результат записывается в outcome
        }
        catch (Exception ex)//если во время игры произошла ошибка
        {
            error = ex.Message;//сохр текст ошибки
        }

        if (error != null)//проверяем произошла ли ошибка
            ShowMenu("Ошибка: " + error);//возвр главное меню и показываем ошибку

        else if (outcome == null)//если ошибки нет, но результат отсутствует
            ShowMenu("Игра сохранена. Нажмите «Продолжить сохранённую игру», чтобы вернуться.");

        //если outcome не равен null игра завершилась: итог уже показан на экране боя, там же находится кнопка В меню
    }

    // Экран 2: выбор отряда

    /// <summary>Показывает выбор отряда. Когда игрок нажмёт Готово будет вызван done.Set()</summary>
    public void ShowSelect(string playerName, IDeck deck, IReadOnlyList<Card> available, ManualResetEventSlim done)//показывает экран выбора карт для игрока
    {
        _playerName = playerName;
        _deck = deck;
        _available = available;
        _selectDone = done;

        RefreshSelect();//обновляем экран выбора: отображаем доступные карты и текущее содержимое колоды
        ShowOnly(SelectPanel);//показываем панель выбора карт и скрываем остальные панели
    }

    private void RefreshSelect()//обновляет экран выбора карт и текущий состав отряда
    {
        if (_deck == null) return;//если колода еще не создана прекращаем выполнение метода

        //показываем имя игрока,количество выбранных карт и вместимость колоды
        SelectTitle.Text = $"{_playerName}: соберите отряд ({_deck.Count}/{_deck.Capacity})";
        DoneButton.IsEnabled = _deck.IsFull;//кнопка Готово активна только тогда когда колода заполнена

        CardsPanel.Children.Clear();//удаляем старые кнопки доступных карт чтобы создать их заново
        foreach (Card card in _available)//перебираем все карты доступные игроку для выбора
        {
            IAbility ability = AbilityFactory.Create(card.Ability);//создаем способность для текущей картв
            //формируем текст кнопки
            string text = $"{card.Name}: здоровье {card.Health}, урон {card.Damage}\n" +
                          $"{ability.Name}: {ability.Description}";

            //создаем кнопку для карты и добавл ее на экран
            //при нажатии вызывается AddCard(card) который добавляет эту карту в колоду
            CardsPanel.Children.Add(MakeButton(text, () => AddCard(card)));
        }

        SquadPanel.Children.Clear();//удаляем старые кнопки выбранных карт, чтобы обновить состав отряда
        for (int i = 0; i < _deck.Count; i++)//перебираем все карты которые наход в колоде игрока
        {
            int index = i;
            //при нажатии вызывается RemoveCard(index), который удаляет карту из колоды
            SquadPanel.Children.Add(MakeButton($"{i + 1}. {_deck.Cards[i].Name}", () => RemoveCard(index)));
        }
    }

    private void AddCard(Card card)
    {
        if (_deck == null || _deck.IsFull) return;
        _deck.Add(card);
        RefreshSelect();
    }

    private void RemoveCard(int index)//удаляем карту из отряда по ее индексу
    {
        if (_deck == null) return;

        //копируем карты из колоды в обычный список
        //исходная колода не изменяется, создается новй список
        List<Card> cards = _deck.Cards.ToList();

        cards.RemoveAt(index);//удаляем из списка карту
        _deck.Clear();//очищаем исх колоду
        foreach (Card card in cards)//перебираем оставш карты
        {
             _deck.Add(card);//добавляем каждую карту обратно в колоду
        }

        RefreshSelect();//обновляем экарн, чтобы карта исчезла из отряда
    }

    private void Done_Click(object? sender, RoutedEventArgs e)//вызывается при нажатии кнопки готово
    {
        //проверяем что колода существует и заполнена и что обьект создан
        if (_deck != null && _deck.IsFull && _selectDone != null)
        {
            _selectDone.Set();//подаем сигнал игровому потоку, что игрок закончил выбирать карты
        }
    }

    private static Button MakeButton(string text, Action onClick)//создает кнопку с заданным текстом и действием при нажатии
    {
        //создаем новую кнопку и настраиваем ее внешний вид
        Button button = new Button
        {
            //помещаем внутрь кнопки текст и разрешаем переносить его на несколько строк
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Stretch,//растягиваем кнопку по ширине доступного пространства
            HorizontalContentAlignment = HorizontalAlignment.Left//выравниваем содержимое кнопки по левому краю
        };
        button.Click += (_, _) => onClick();//при нажатии на кнопку выполняем действие, которое передали в метод
        return button;//возвращаем созданную кнопку, чтобы ее можно было добавить на экран
    }


    // Экран 3: бой (эти методы вызывает GuiBattleRenderer)
    public void ShowLevelIntro(LevelInfo level, PlayerStatus first, PlayerStatus second)//подготавливает экарн перед началом уровня
    {
        //отображаем номер и название уровня, размер отряда и штраф за каждого выжившего
        LevelText.Text = $"Уровень {level.Id}: {level.Name}  " +
                         $"(отряд из {level.SquadSize}, штраф за каждого выжившего: {level.DamagePerSurvivor})";
        
        //показываем имя 1 и 2 игрока и их текущее здоровье
        Player1Text.Text = $"{first.Name} (здоровье {first.Health})";
        Player2Text.Text = $"{second.Name} (здоровье {second.Health})";

        //удаляем старые элементы отряда 1 и 2 игрока
        Squad1Panel.Children.Clear();
        Squad2Panel.Children.Clear();

        //очищаем словарь с элементами интерфейса бойцов предыдущего боя
        _rows.Clear();
        LogText.Text = "";//очищаем журнал событий предыдущего боя
        HideButtons();//скрываем кнопки, которые больше не нужны на этом этапе
        ShowOnly(BattlePanel);//показываем экран боя и скрываем остальные панели
    }


    //отображает на экране боя двух игроков и их отряды
    public void ShowRoster(PlayerStatus first, IReadOnlyList<UnitSnapshot> firstSquad,PlayerStatus second, IReadOnlyList<UnitSnapshot> secondSquad)
    {
        //отображает имя и ткущее здоровье 1 и 2 игрока
        Player1Text.Text = $"{first.Name} (здоровье {first.Health})";
        Player2Text.Text = $"{second.Name} (здоровье {second.Health})";

        //очищаем панель 1 и 2 игрока от старых бойцов
        Squad1Panel.Children.Clear();
        Squad2Panel.Children.Clear();

        _rows.Clear();//очищаем словарь с элементами интерфейса бойцов предыдущего боя

        //перебираем бойцов первого отряда и создаем для каждого строку на экране
        foreach (UnitSnapshot unit in firstSquad){
            AddUnitRow(Squad1Panel, unit, BattleSide.First);
        }
        foreach (UnitSnapshot unit in secondSquad) {
            AddUnitRow(Squad2Panel, unit, BattleSide.Second);
        }
        AddLog("Начало боя!");//добавляем в журнал сообдение о начале боя
        ShowOnly(BattlePanel);//показываем экран боя
    }

    /// <summary>Боец на поле: сверху здоровье, ниже полоска, затем модель и название</summary>
    private void AddUnitRow(StackPanel panel, UnitSnapshot unit, BattleSide side)
    {
        TextBlock hp = new TextBlock//создает текстовыый элемент для отображения текущего и максимального здоровья бойца
        {
            Text = $"{unit.CurrentHealth}/{unit.MaxHealth}",//н/р 80/100
            HorizontalAlignment = HorizontalAlignment.Center,//выравнивание текста по центру
            FontWeight = FontWeight.Bold//делаем текст жирным
        };
        ProgressBar bar = new ProgressBar//создаем полоску здоровья бойца
        {
            Minimum = 0,// мин. значение на полоске
            Maximum = unit.MaxHealth,//макс. знач на полоске(равно макс хп бойца)
            Value = unit.CurrentHealth,//текущее заполнение(сколько щас у бойца)
            MinWidth = 0,
            Width = UnitWidth - 20,//ширина полоски немного меньше ширины карточки бойца
            Height = 10
        };

        //создаем текстовый элемент с иконкой, которая выбирается по имени бойца
        TextBlock icon = new TextBlock { Text = IconFor(unit.Name), FontSize = 40, HorizontalAlignment = HorizontalAlignment.Center };
        
        TextBlock dmg = new TextBlock//создаем текстовый элемент для отображения нанесенного урона
        {
            FontSize = 20,//размер текста урона
            FontWeight = FontWeight.Bold,//жирный текст
            Foreground = Brushes.Red,//красный текст текста 
            HorizontalAlignment = HorizontalAlignment.Right,//распологаем урон справа
            VerticalAlignment = VerticalAlignment.Top//распологаем урон сверху
        };

        Grid face = new Grid();//создаем сетку, в которой будутнаходиться иконки игроков и текст с уроном
        face.Children.Add(icon);//добавляем иконку в сетку 
        face.Children.Add(dmg);//добавляем текст урона поверх иконки


        TextBlock name = new TextBlock//текстовы элемент с именем бойца и назв его способности
        {
            Text = $"{unit.Name} · {unit.AbilityName}",
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,//разрешаем перенос текста на след строку
            TextAlignment = TextAlignment.Center,//выравниваем текст по центру
            HorizontalAlignment = HorizontalAlignment.Center
        };

        //создаем вертикальную панель,в которую складываем все элементы бойца
        StackPanel stack = new StackPanel { Spacing = 2 };
        stack.Children.Add(hp);//добавляем текст здоровья
        stack.Children.Add(bar);//добавляем полоску здоровья
        stack.Children.Add(face);//добавляем икнонку и отображение здоровья
        stack.Children.Add(name);//добавляем имя и способность

        //создаем рамку вокруг всей карточки бойца
        Border box = new Border
        {
            Width = UnitWidth,//задаем ширину карточки
            Padding = new Thickness(4),//добавляем внутренние отступы
            CornerRadius = new CornerRadius(6),//закругляем углы рамки
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = stack//помещаем внутрь рамки сощданную панель со всеми элементами бойца
        };


        if (side == BattleSide.Second)//ели боец второго игрока то распологаем карточку справа
        {
            box.HorizontalAlignment = HorizontalAlignment.Right;
        }

        panel.Children.Add(box);//добавляем готовкую карточку бойца на панель соотв игрока
        
        //сохраняем ссылки на элементы интерфейса бойца в словаре по его UnitID
        //это позволит находить и обновлять здоровье, полоску, иконку и отображение урона во время боя
        _rows[unit.UnitId] = new UnitRow(panel, box, icon, dmg, bar, hp);
    }

    /// <summary>модельки бойцов: эмодзи по названию карты</summary>
    private static string IconFor(string cardName)//возвр икнонку в зависимости от имени игрока
    {
        switch (cardName)
        {
            case "Воин":
                return "⚔️";
            case "Лучник":
                return "🏹";
            case "Маг":
                return "✨";
            case "Танк":
                return "🛡️";
            case "Разбойник":
                return "🥷";
            default:
                return "👤";
        }
    }

    ///<summary>сбрасывает подсветку и смещение у всех бойцов</summary>
    private void ResetHighlights()
    {
        foreach (UnitRow row in _rows.Values)//перебирает все обьекты UnitRow сохраненные в словаре _rows
        {
            row.Box.Background = null;//убираем цветную подсветку карточки бойца
            row.Box.RenderTransform = null;//убираем визуальное смещение карточки, возвр ее на исходное место
            row.Box.ZIndex = 0;//возвр стандартный порядок отображения карточки
            row.Dmg.Text = "";//очищаем текст с нанесенным уроном
        }
    }

    /// <summary>фаза 1: атакующий выбегает к врагу, цель подсвечивается. Здоровье ещё не меняется.</summary>
    public void ShowAttackStart(AttackEvent attack)//показывает начало атаки бойца на другого
    {
        ResetHighlights();//сначала убираем визуальные эффекты предыдущей атаки


        //по UnitId находим элементы интерфейса атакующего и цели в словаре _rows
        _rows.TryGetValue(attack.Attacker.UnitId, out UnitRow? attacker);
        _rows.TryGetValue(attack.Target.UnitId, out UnitRow? target);

        //если оба бойца найдены на экране, выполняем их визуальное перемещение
        if (attacker != null && target != null)
        {
            //вычисляем горизонтальное расстояние, на которое должен переместиться атакующий
            double dx = Arena.Bounds.Width - 2 * UnitWidth - 10;
            //если атакует второй игрок, перемещаем бойца в противоположную сторону
            if (attack.AttackerSide == BattleSide.Second) dx = -dx;

            double rowStep = attacker.Box.Bounds.Height + 6;   //высота бойца + промежуток между бойцами
            int attackerIndex = attacker.Panel.Children.IndexOf(attacker.Box);//получаем номер позиции атакующего на его панели
            int targetIndex = target.Panel.Children.IndexOf(target.Box);//получаем номер позиции цели на ее панели
            double dy = (targetIndex - attackerIndex) * rowStep;//вычисляем вертикальное смещение, чтобы атакующий оказался напротив цели

            attacker.Box.RenderTransform = new TranslateTransform(dx, dy);//перемещаем карточку атакующего по горизонтали и вертикали
            attacker.Box.ZIndex = 1;//показываем атакующего поверх остальных карточек
        }

        //подвсечиваем карточку атакующего золотым цветом, если он найдет 
        if (attacker != null) attacker.Box.Background = Brushes.Gold;

        //подсвечиваем карточку цели красным цветом, если она найдена
        if (target != null) target.Box.Background = Brushes.LightCoral;

        string line;

        if (attack.Kind == AttackKind.AbilityStrike)//проверяем, является ли атака применением способности
        {
            //формируем сообщение об атаке с использованием способности
            line = $"[{attack.Turn}] Способность «{attack.Attacker.AbilityName}»: " +
                   $"{attack.Attacker.Name} → {attack.Target.Name}, урон {attack.DamageDealt}";
        }
        else
        {
            //формируем сообщение об обычной атаке
            line = $"[{attack.Turn}] {attack.Attacker.Name} → {attack.Target.Name}, урон {attack.DamageDealt}";

            //если во время атаки сработали дополнительные эффекты, добавляем их названия в сообщение
            if (attack.Triggered.Count > 0) line += $"  ({string.Join(", ", attack.Triggered)})";
        }

        //если цель погибла от этой атаки, добавляем соответствующее сообщение
        if (attack.TargetDied) line += "  — погибает";
        AddLog(line);//добавляем сформированное сообщение в журнал боя
    }


    /// <summary>Фаза 2: удар. Цель теряет здоровье, над ней показывается "−урон", атакующий возвращается</summary>
    public void ShowAttackHit(AttackEvent attack)//показывает результат атаки на экарне
    {
        //ищем карточку атакующего в словаре по его номеру
        if (_rows.TryGetValue(attack.Attacker.UnitId, out UnitRow? attacker))
        {
            attacker.Box.RenderTransform = null;//убираем перемещение карточки и возвр атакующего на исходное место
            attacker.Box.ZIndex = 0;//возвращаем стандартны порядокотображения карточки
        }


        //ищем карточку цели, чтобы обновить ее состояние после удара
        if (_rows.TryGetValue(attack.Target.UnitId, out UnitRow? target))
        {
            target.Bar.Value = attack.Target.CurrentHealth;//обновляем заполнение полоски здоровья
            target.Hp.Text = $"{attack.Target.CurrentHealth}/{attack.Target.MaxHealth}";//обновляем текст с ткущ и макс здоровьем
            target.Dmg.Text = $"-{attack.DamageDealt}";//показыв кол-во полученного урона над бойцом
            
            //если боец погиб, меняем его внешний вид
            if (attack.TargetDied)
            {
                target.Icon.Text = "💀";
                target.Box.Opacity = 0.45;//делаем карточку полупрозрачной
            }
        }
    }

    /// <summary>Галочка "Быстро" читается из потока игры, поэтому хранится в поле</summary>
    public bool Fast
    {
        get
        {
            return _fast;//возвр текущее значение поля _fast
        }
    }

    private void Fast_Click(object? sender, RoutedEventArgs e)//обработчик нажатия или изменения сост кнопки Быстро
    {
        _fast = FastBox.IsChecked == true;//проверяет установлена ли галочка и записываем результат в поле _fast
    }

    public void ShowBattleResult(BattleResult result, PlayerStatus winner, PlayerStatus loser, int healthLost)
    {
        ResetHighlights();//сбрасываем подсветку бойцов
        TextBlock loserText = Player1Text;//выбираем текстовое поле проигравшего, изнчально просто указываем Player1Text

        if (result.Loser == BattleSide.Second)//проверяем кто проиграл
        //если проиграл 2 игрок то меняем ссылку на Player2Text, если условие не сработало остается также Player1Text
        {
            loserText = Player2Text;
        }

        //Записываем в выбранное текстовое поле имя проигравшего и его оставшееся здоровье
        loserText.Text = $"{loser.Name} (здоровье {loser.Health})";

        AddLog("");//делаем отступ
        AddLog($"{winner.Name} побеждает в бою! Выжившие: {string.Join(", ", result.WinnerSurvivors.Select(s => s.Name))}");//выводим победителя
        AddLog($"{loser.Name} теряет здоровье: {healthLost} ({loser.Health + healthLost} → {loser.Health})");//выводит проигравшего
    }

    //метод вызывается когда заканчивается вся игра
    public void ShowGameOver(GameOutcome outcome)
    {
        //обновнляем информацию о здоровье обоих игроков 
        Player1Text.Text = $"{outcome.First.Name} (здоровье {outcome.First.Health})";
        Player2Text.Text = $"{outcome.Second.Name} (здоровье {outcome.Second.Health})";

        AddLog("");
        AddLog("ИГРА ОКОНЧЕНА");
        if (outcome.WinnerName != null)//проверяем есть ли победитель
        {
            AddLog($"ПОБЕДИТЕЛЬ ИГРЫ: {outcome.WinnerName}!");
        }
        else
        {
            AddLog("НИЧЬЯ!");
        }

        BackToMenuButton.IsVisible = true;//показываем кнопку возврата в главное меню
    }

    private void AddLog(string line)//добвляем сообщение в журнал боя
    {
        LogText.Text += line + "\n";//добавляем текст в конец журнала и переходим на новую строку

        //прокручиваем журнал вниз после обновления размера текста
        Dispatcher.UIThread.Post(() => LogScroll.ScrollToEnd(), DispatcherPriority.Background);
    }

    // Вопрос после уровня: «дальше» или «сохранить и выйти»

    /// <summary>вызывается из потока игры. Ждёт клика и возвращает true, если играем дальше</summary>
    public bool AskContinue()//показывает кнопки продолжения игры и ожидает ответа игрока
    {
        ManualResetEventSlim done = new ManualResetEventSlim();//создаем событие, через которое игровой поток будет ждать ответа игрока
        Dispatcher.UIThread.Invoke(() =>
        {
            _continueDone = done;//сохраняем событие, чтобы обработчик кнопок мог сообщить об ответе
            NextButton.IsVisible = true;//показываем кнопку продолжения
            SaveExitButton.IsVisible = true;//показываем кнопку сохранения и выхода
        });

        done.Wait();//останавливаем игровой поток, пока игрок не нажмет одну из кнопок
        return _continueAnswer;//возвращаем ответ игрока продолжать игру или нет
    }

    private void Next_Click(object? sender, RoutedEventArgs e)//обрабатывает нажатие кнопки продолжения игры 
    {
        Answer(true);//передаем ответ что игрок хочет продолжить игру
    }

    private void SaveExit_Click(object? sender, RoutedEventArgs e)//обрабатывает нажатие кнопки сохранения и выхода
    {
        Answer(false);//передаем ответ, что игрок не хочет продолжать игру
    }

    private void Answer(bool playOn)//сохраняет ответ игрока и сообщает игровому потоку что ожидание завершено
    {
        _continueAnswer = playOn;//запоминаем выбор игрока
        HideButtons();//скрываем кнопки продолжения и сохранения
        if (_continueDone != null)//проверяем, существует ли объект ожидания
        {
            _continueDone.Set();//отправляем сигнал игровому потоку, что игрок ответил
        }
    }

    private void BackToMenu_Click(object? sender, RoutedEventArgs e)//обрабатывает нажатие кнопки возврата в главное меню
    {
        ShowMenu();//показываем главное меню
    }

    private void HideButtons()//скрывает кнопки, которые больше не нужны на текущем этапе игры
    {
        NextButton.IsVisible = false;//скрываем кнопку продолжения игры
        SaveExitButton.IsVisible = false;//скрываем кнопку сохранения и выхода
        BackToMenuButton.IsVisible = false;//скрываем кнопку возврата в меню
    }

    // ------------------------------------------------------------------

    private void ShowOnly(Control panel)//показывает только переданную панель а остальное скрывает 
    {
        MenuPanel.IsVisible = panel == MenuPanel;//показывает мен если передана MenuPanel
        SelectPanel.IsVisible = panel == SelectPanel;//показывает выбор отряда, если передана SelectPanel
        BattlePanel.IsVisible = panel == BattlePanel;//показывает экарн боя если передана Battlepanel
    }
}
