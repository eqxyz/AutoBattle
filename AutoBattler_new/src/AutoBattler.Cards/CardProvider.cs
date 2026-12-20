
using System.Text.Json;
using AutoBattler.Cards.Abilities;
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

public class CardProvider : ICardProvider
{
    private static readonly JsonSerializerOptions JsonOptions =//класс с настройками преобр json
        new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly List<Card> _cards;

    private CardProvider(List<Card> cards)//приватный конструктор с защитой от создания непроверенной карты 
    {
        _cards = cards;//полученый список карт из FromJson сохраняем в поле _cards
    }

    //читаем карты из файла
    //в переменную json попадает текст файла
    public static CardProvider LoadFromFile(string path)
    {
        if (!File.Exists(path))
            throw new ConfigurationException($"Файл карт не найден: {path}");

        try
        {
            string json = File.ReadAllText(path);//читаем весь текст файла
            return FromJson(json);//метожд прочитал файл и передал следующему методу
        }
        catch (IOException ex)
        {
            throw new ConfigurationException($"Ошибка чтения файла: {ex.Message}", ex);
        }
    }

    //метод получает json и превращает в обьект Card
    public static CardProvider FromJson(string json)
    {
        CardsFileDto? file;//переменная file типа CardsFileDto может содерж null

        try
        {
            file = JsonSerializer.Deserialize<CardsFileDto>(json, JsonOptions);//преобр json во временный обьект, в которых просто наход значения 
        }
        catch (JsonException ex)//если в json какая то ошибка
        {
            throw new ConfigurationException($"Ошибка в cards.json: {ex.Message}", ex);
        }

        if (file == null || file.Cards == null || file.Cards.Count == 0)//проверка трех случаев
            throw new ConfigurationException("Список карт пуст.");


        List<Card> cards = new List<Card>();//создаем пустой список для будущих обьектов

        HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);//коллекция чтобы не было дубликатов
        //StringComparer чтобы сравнивать строки без учета регистра

        for (int i = 0; i < file.Cards.Count; i++)//проходим по всем картам в json
        {
            CardDto? dto = file.Cards[i];//берем карту из списка DTO по идексу i и и сохраняеи в переменную

            if (dto == null)
                throw new ConfigurationException($"cards[{i}]: пустая карта.");

            if (string.IsNullOrWhiteSpace(dto.Id))
                throw new ConfigurationException($"cards[{i}]: нет id.");

            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ConfigurationException($"cards[{i}]: нет name.");

            if (dto.Health <= 0)
                throw new ConfigurationException($"cards[{i}]: health должен быть больше 0.");

            if (dto.Damage <= 0)
                throw new ConfigurationException($"cards[{i}]: damage должен быть больше 0.");

            if (dto.Ability == null)
                throw new ConfigurationException($"cards[{i}]: нет ability.");

            //пдготовка данных
            string id = dto.Id.Trim();//удаляем пробелы
            string name = dto.Name.Trim();
            string abilityType = dto.Ability.Type?.Trim().ToLowerInvariant() ?? "";//переводим в нижний регистр

            if (!ids.Add(id))//ids.Add(id) доабвляет ID в HashSet если его еще нет
                throw new ConfigurationException($"ID карты '{id}' повторяется.");


            if (!AbilityFactory.IsKnown(abilityType))//проверка типа способности, обращаемся к AbilityFactory.cs
                throw new ConfigurationException($"Неизвестная способность: {abilityType}.");


            if (dto.Ability.Value <= 0)
                throw new ConfigurationException("Значение способности должно быть больше 0.");

            Card card = new Card( //создаем настоящий обьект Card
                id,
                name,
                dto.Health,
                dto.Damage,
                new AbilityData(abilityType, dto.Ability.Value)//создаем обьект AbilityData с описанием способности
                //н/р new AbilityData("armor", 5) – данные для создания способности
            );

            cards.Add(card);//обьект добавляется в список
        }

        return new CardProvider(cards);//создаем CardProvider и передаем ему список готовых карт(переход в его констркутор)
    }

    //возвращаем все карты
    public IReadOnlyList<Card> GetAll()//чтобы другой класс получивший все карты не смог изменить их 
    {
        return _cards.AsReadOnly();//отдаем список только для чтения
    }

    //ищем карту по ID
    public Card GetById(string id)
    {
        if (id == null)//проверка что пользователь передал ID
            throw new ArgumentNullException(nameof(id));//nameof автомат. возвр навазние переменной в виде строки

        Card? card = _cards.FirstOrDefault(//ищет первый элемент, подходящий под условие
            c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase)//лямбда выражение,
            //c - текущая карта сравнивается с ее id чтобы найти карту без учета регистра
        );

        if (card == null)//если FirstOrDefault ничего не нашел
            throw new KeyNotFoundException($"Карта '{id}' не найдена.");

        return card;
    }

    //возвращает карты, доступные на уровне
    //на 1 доступны только warrior и archer
    //на 2 из 1 + mage
    public IReadOnlyList<Card> GetAvailableFor(LevelInfo level)
    {
        if (level == null)
            throw new ArgumentNullException(nameof(level));

        if (level.AvailableCardIds == null || level.AvailableCardIds.Count == 0)//првоеряем два условия 
        //возвращаем все, т.к пустой список => отсутсвие ограничений по картам
            return GetAll();

        return _cards//берем все имеющиеся карты по фильтру
            //проверяем есть ли id текущей карты в списке разрешенных id 
            .Where(c => level.AvailableCardIds.Contains(c.Id, StringComparer.OrdinalIgnoreCase))//без учета регистра
            .ToList();//создаем список отфильтрованных карт
    }
}
