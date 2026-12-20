
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;

namespace AutoBattler.Cards.Selection;

///<summary>выбор отряда в консоли. команды: номер карты, r1 (убрать), d (готово). русские у и г тоже работают</summary>
public class ConsoleSquadSelector : ISquadSelector
{
    private TextReader _input;//объект, из которого класс будет читать ввод игрока
    private TextWriter _output;//объект, через который класс будет выводить информацию игроку.

    public ConsoleSquadSelector(TextReader input, TextWriter output)//конструктор получает 2 обьекта
    {
        if (input == null)//проверяем что источник ввода передали
        {
            throw new ArgumentNullException(nameof(input));
        }

        _input = input;//сохраняем переданный обьект в поле

        if (output == null)
        {
            throw new ArgumentNullException(nameof(output));
        }

        _output = output;
    }

    public void EditDeck(string playerName, IDeck deck, IReadOnlyList<Card> availableCards)//получает 3 параметра
    {
        if (playerName == null)
        {
            throw new ArgumentNullException(nameof(playerName));
        }

        if (deck == null)
        {
            throw new ArgumentNullException(nameof(deck));
        }

        if (availableCards == null)
        {
            throw new ArgumentNullException(nameof(availableCards));
        }

        if (availableCards.Count == 0)
        {
            throw new ArgumentException("Нет карт для выбора.", nameof(availableCards));
        }

        while (true)//начинаем бесконечный цикл
        {
            PrintState(playerName, deck, availableCards);//перед каждым выводом показывает текущее состояние

            string? line = _input.ReadLine();//читаем строку которую ввел игрок

            if (line == null)//Если ввод закончился а игрок не подтвердил отряд
            {
                throw new EndOfStreamException("Ввод закончился, а отряд не подтверждён.");
            }

            string command = line.Trim().ToLowerInvariant();//переводим буквы в нижн регистр и удаляем пробелы

            if (command == "d" || command == "done" || command == "г" || command == "готово")
            {
                if (deck.IsFull)//достаточно одного совпадения в условии выше
                {
                    return;
                }

                _output.WriteLine($"Отряд ещё не заполнен ({deck.Count}/{deck.Capacity}).");
            }
            else if (command.StartsWith("r") || command.StartsWith("у"))//если с r или у
            {
                RemoveCard(deck, command);//удаляем карту
            }
            else
            {
                AddCard(deck, availableCards, command);//все остальное считаем попыткой добавить карту
            }
        }
    }

    private void AddCard(IDeck deck, IReadOnlyList<Card> availableCards, string command)//получаем колоду, список доступных карт, команду
    {
        int number;//тут хранится номер карты

        if (!int.TryParse(command, out number))//преобразование строки в целое число, out number – результат преобразования
        {
            _output.WriteLine("Неизвестная команда. Введите номер карты, r<номер> или d.");//если не получилось вызываем ошибку
            return;//и далее выходим из AddCard
        }

        if (number < 1 || number > availableCards.Count)//проверяем доступна ли карта с таким номером
        {
            _output.WriteLine($"Карты с номером {number} нет.");
            return;
        }

        if (deck.IsFull)//проверяем не заполнена ли колода
        {
            _output.WriteLine("Отряд заполнен. Уберите карту командой r<номер> или введите d.");
            return;
        }

        deck.Add(availableCards[number - 1]);//добавление карты полученной по индексу из списка доступных карт
    }

    private void RemoveCard(IDeck deck, string command)//получает колоду и команду удаления
    {
        int number;//переменная номера карты которую нужно убрать

        if (!int.TryParse(command.Substring(1).Trim(), out number))//получаем часть строки начиная с индекса 1(r1, нам нужна только цифра после)
        //затем убираются лишние пробелы и строка преобр в число
        {
            _output.WriteLine("Формат: r<номер>, например r1.");//если преобр не удалось выводим сообщение
            return;//и выходим из метода
        }

        if (number < 1 || number > deck.Count)//проверяем существует ли такая позиция в текущ колоде
        {
            _output.WriteLine($"В отряде нет места с номером {number}.");
            return;
        }

        deck.Remove(deck.Cards[number - 1].Id);//из списка карт в колоде выбираем ID нужной и просим колоду удалить эту карту
    }

    private void PrintState(string playerName, IDeck deck, IReadOnlyList<Card> availableCards)//отображение информации
    {
        _output.WriteLine();
        _output.WriteLine("----------------------------------------");
        _output.WriteLine($"{playerName.ToUpperInvariant()}: соберите отряд ({deck.Count}/{deck.Capacity})");//имя игрока и сост колоды
        _output.WriteLine("Доступные карты:");

        for (int i = 0; i < availableCards.Count; i++)//цикл по всем доступным картам
        {
            Card card = availableCards[i];//получаем текущую карту из списка
            IAbility ability = AbilityFactory.Create(card.Ability);//получаем способность карты

            _output.WriteLine(//выводим информацию о карте выравнивая ее
                $"  {i + 1}) {card.Name,-10} здоровье {card.Health,-4} урон {card.Damage,-3} [{ability.Name}]");

            _output.WriteLine($"       {ability.Description}");
        }

        _output.WriteLine("Ваш отряд:");

        if (deck.Count == 0)//если в колоде нет карт выводим пусто
        {
            _output.WriteLine("  (пусто)");
        }

        for (int i = 0; i < deck.Count; i++)//проходим по всем картам которые игрок уже выбрал
        {
            _output.WriteLine($"  {i + 1}) {deck.Cards[i].Name}");
        }

        _output.WriteLine("Команды: номер карты: добавить | r<номер> (или у<номер>): убрать | d (или г): готово");
        _output.Write("> ");
    }
}
