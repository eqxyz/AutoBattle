using AutoBattler.Cards;
using AutoBattler.Cards.Selection;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class ConsoleSquadSelectorTests
{
    //список доступных карт для тестов
    private static readonly IReadOnlyList<Card> Available = TestData.Cards().GetAll();

    //хелпер для запуска селектора с заданным вводом и вместимостью колоды
    private static (IDeck Deck, string Output) Run(string input, int capacity, Action<IDeck>? prepare = null)
    {
        IDeck deck = new DeckFactory(TestData.Cards()).Create(capacity);
        prepare?.Invoke(deck); //выполняем подготовку колоды если она передана
        var output = new StringWriter();
        new ConsoleSquadSelector(new StringReader(input), output).EditDeck("Alice", deck, Available);
        return (deck, output.ToString());
    }

    //проверяем что выбор карт по номеру заполняет колоду и команда d завершает
    [Fact]
    public void ChoosingCardsByNumber_FillsDeckAndDoneFinishes()
    {
        var (deck, output) = Run("1\n2\nd\n", capacity: 2);

        Assert.Equal(new[] { "warrior", "archer" }, deck.CardIds); //выбраны правильные карты
        Assert.Contains("ALICE: соберите отряд", output); //имя игрока выведено
    }

    //проверяем что если колода не полная, команда d просит продолжить
    [Fact]
    public void Done_WhenSquadNotFull_AsksToContinue()
    {
        var (deck, output) = Run("d\n1\nd\n", capacity: 1);

        Assert.Contains("не заполнен", output); //выведено предупреждение
        Assert.Single(deck.Cards); //карта все-таки добавлена
    }

    //проверяем что неверный ввод (номера нет или буквы) выводит ошибку и игнорируется
    [Fact]
    public void InvalidInput_IsReportedAndIgnored()
    {
        var (deck, output) = Run("9\nabc\n1\nd\n", capacity: 1);

        Assert.Contains("Карты с номером 9 нет", output); //ошибка номера
        Assert.Contains("Неизвестная команда", output); //ошибка текста
        Assert.Equal(new[] { "warrior" }, deck.CardIds); //добавилась только валидная карта
    }

    //проверяем что нельзя добавить карту в уже заполненный отряд
    [Fact]
    public void AddingToFullSquad_IsRejected()
    {
        var (deck, output) = Run("1\n2\nd\n", capacity: 1);

        Assert.Contains("Отряд заполнен", output); //предупреждение о полном отряде
        Assert.Equal(new[] { "warrior" }, deck.CardIds); //вторая карта не добавилась
    }

    //проверяем что команда удаления убирает карту из отряда
    [Fact]
    public void RemoveCommand_RemovesCardFromSquad()
    {
        var (deck, _) = Run("1\n2\nr1\n2\nd\n", capacity: 2);

        Assert.Equal(new[] { "archer", "archer" }, deck.CardIds); //первая карта удалена
    }

    //проверяем что ошибки при удалении (плохой номер или формат) выводятся на экран
    [Fact]
    public void RemoveWithBadNumber_IsReported()
    {
        var (deck, output) = Run("1\nr5\nrx\nd\n", capacity: 1);

        Assert.Contains("нет места с номером 5", output); //номер вне диапазона
        Assert.Contains("Формат", output); //неверный формат команды
        Assert.Single(deck.Cards); //колода не сломалась
    }

    //проверяем что карты которые уже лежат в колоде сохраняются и отображаются в списке
    [Fact]
    public void ExistingCardsInDeck_AreKeptAndShown()
    {
        var (deck, output) = Run("3\nd\n", capacity: 2, prepare: d => d.Add(Available[0]));

        Assert.Equal(new[] { "warrior", "tank" }, deck.CardIds); //старая карта не потерялась
        Assert.Contains("1) Warrior", output); //она есть в выводе
    }

    //проверяем что если ввод заканчивается до подтверждения отряда, выбрасывается исключение
    [Fact]
    public void InputEndsBeforeConfirmation_Throws()
    {
        Assert.Throws<EndOfStreamException>(() => Run("1\n", capacity: 2));
    }

    //проверяем что русские буквы работают как команды (у - удалить, г - готово)
    [Fact]
    public void RussianLetters_WorkAsCommands()
    {
        var (deck, _) = Run("1\n2\nу1\n2\nг\n", capacity: 2);

        Assert.Equal(new[] { "archer", "archer" }, deck.CardIds); //у1 удалила первую карту
    }

    //проверяем что русское слово готово завершает выбор когда отряд полон
    [Fact]
    public void RussianWordDone_FinishesWhenSquadIsFull()
    {
        var (deck, _) = Run("1\nготово\n", capacity: 1);

        Assert.Equal(new[] { "warrior" }, deck.CardIds);
    }

    //проверяем что в списке карт отображается название и описание способности
    [Fact]
    public void CardList_ShowsAbilityNameAndDescription()
    {
        var (_, output) = Run("1\nd\n", capacity: 1);

        Assert.Contains("[Броня]", output); //название способности
        Assert.Contains("[Снайпер]", output);
        Assert.Contains("Получает на 5 урона меньше", output); //описание способности
    }
}