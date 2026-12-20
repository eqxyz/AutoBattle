using System.Text.Json;
using AutoBattler.Contracts;

namespace AutoBattler.Cards;

///<summary>читает уровни из levels.json и проверяет их</summary>
public class LevelProvider : ILevelProvider
{
    //настройки json может знать только этот класс
    //readonly чтобы не заменить обьект после инициализации
    private static readonly JsonSerializerOptions JsonOptions =
        new JsonSerializerOptions(JsonSerializerDefaults.Web);
    

    //список всех уровней, отсортированных по ID
    private readonly List<LevelInfo> _levels;

    //создать провайдер можно только через LoadFromFile или FromJson
    //чтобы другой класс не создал LevelProvider с непроверенными уровнями
    private LevelProvider(List<LevelInfo> levels)
    {
        _levels = levels;
    }

    ///<summary>читает уровни из файла</summary>
    public static LevelProvider LoadFromFile(string path, ICardProvider cards)
    {
        if (!File.Exists(path))
            throw new ConfigurationException($"Файл уровней не найден: {path}");

        string json;

        try
        {
            //читаем весь текст файла
            json = File.ReadAllText(path);
        }
        catch (IOException ex)
        {
            throw new ConfigurationException($"Не удалось прочитать файл уровней: {ex.Message}", ex);
        }

        //передаем текст и источник карт для проверки
        return FromJson(json, cards);
    }

    ///<summary>читает уровни из текста json</summary>
    public static LevelProvider FromJson(string json, ICardProvider cards)
    {
        if (cards == null)
            throw new ArgumentNullException(nameof(cards));

        LevelsFileDto? file;//получаем текст json

        try
        {
            //превращаем json в DTO-объекты
            file = JsonSerializer.Deserialize<LevelsFileDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new ConfigurationException($"levels.json содержит ошибку: {ex.Message}", ex);
        }

        if (file == null || file.Levels == null || file.Levels.Count == 0)
            throw new ConfigurationException("В levels.json должен быть непустой список 'levels'.");


        //связь LevelProvider и CardsProvider
        //собираем ID всех существующих карт
        HashSet<string> knownCards = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Card card in cards.GetAll())//вызываем GetAll() через интерф iCardProvider
        //получаем все карты и сбираем их ID
        {
            knownCards.Add(card.Id);
        }

        //проверяем повторяющиеся ID уровней
        HashSet<int> ids = new HashSet<int>();//коллеция для проверки уникальности ID
        List<LevelInfo> levels = new List<LevelInfo>();//коллекция для проверки обьектов

        for (int i = 0; i < file.Levels.Count; i++)//проходим по всем уровням из JSON
        {
            LevelDto? dto = file.Levels[i];//получаем текущий уровень
            string place = $"levels[{i}]";//формируем его индекс

            //проверяем данные уровня
            if (dto == null)
                throw new ConfigurationException($"{place}: пустая запись уровня.");

            if (string.IsNullOrWhiteSpace(dto.Name))
                throw new ConfigurationException($"{place}: нужно поле 'name'.");

            if (dto.SquadSize < 1)
                throw new ConfigurationException($"{place} (id {dto.Id}): 'squadSize' должно быть не меньше 1.");

            if (dto.StartingHealth < 1)
                throw new ConfigurationException($"{place} (id {dto.Id}): 'startingHealth' должно быть не меньше 1.");

            if (dto.DamagePerSurvivor < 1)
                throw new ConfigurationException($"{place} (id {dto.Id}): 'damagePerSurvivor' должно быть не меньше 1.");

            if (!ids.Add(dto.Id))
                throw new ConfigurationException($"{place}: id уровня {dto.Id} повторяется.");

            //проверяем, что все указанные карты существуют
            if (dto.AvailableCardIds != null)
            {
                //проходим по всем ID карт, разрешенных на уровне
                foreach (string cardId in dto.AvailableCardIds)
                {
                    //проверчем каждый ID через knownCards.Contains.
                    if (!knownCards.Contains(cardId))
                        throw new ConfigurationException($"{place} (id {dto.Id}): неизвестная карта '{cardId}'.");
                }
            }

            //копируем список доступных карт
            List<string>? availableCardIds = null;

            if (dto.AvailableCardIds != null)
            {
                availableCardIds = new List<string>(dto.AvailableCardIds);
            }

            //создаем полноценный объект уровня
            LevelInfo level = new LevelInfo(
                dto.Id,
                dto.Name.Trim(),
                dto.SquadSize,
                dto.StartingHealth,
                dto.DamagePerSurvivor,
                availableCardIds
            );

            levels.Add(level);
        }

        //сортируем уровни по возрастанию ID
        levels.Sort((first, second) => first.Id.CompareTo(second.Id));

        //проверяем, что размер отряда не уменьшается с ростом уровня
        for (int i = 1; i < levels.Count; i++)
        {
            if (levels[i].SquadSize < levels[i - 1].SquadSize)
            {
                throw new ConfigurationException(
                    $"Уровень {levels[i].Id}: 'squadSize' не может быть меньше, чем на уровне {levels[i - 1].Id}.");
            }
        }

        return new LevelProvider(levels);//после всех проверок создается провайдер
    }

    //методы которыми будут пользоваться другме части программы
    ///<summary>возвращает все уровни только для чтения</summary>
    public IReadOnlyList<LevelInfo> GetAll()
    {
        return _levels.AsReadOnly();
    }

    ///<summary>возвращает первый уровень</summary>
    public LevelInfo GetFirst()
    {
        return _levels[0];
    }

    ///<summary>ищет уровень по ID</summary>
    public LevelInfo GetById(int id)
    {
        foreach (LevelInfo level in _levels)
        {
            if (level.Id == id)
                return level;
        }

        throw new KeyNotFoundException($"Уровень {id} не найден.");
    }

    ///<summary>возвращает следующий уровень или null, если текущий последний</summary>
    public LevelInfo? GetNext(int currentLevelId)
    {
        int index = _levels.FindIndex(level => level.Id == currentLevelId);

        if (index < 0)
            throw new KeyNotFoundException($"Уровень {currentLevelId} не найден.");

        //если текущий уровень последний, следующего нет
        if (index + 1 >= _levels.Count)
            return null;

        return _levels[index + 1];
    }
}
