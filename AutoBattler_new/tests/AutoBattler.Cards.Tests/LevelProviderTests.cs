using AutoBattler.Cards;
using AutoBattler.Contracts;
using Xunit;

namespace AutoBattler.Cards.Tests;

public class LevelProviderTests
{
    //вспомогательный метод для генерации json-строки одного уровня
    private static string Level(int id, int squad, string extra = "") =>
        "{ \"id\": " + id + ", \"name\": \"L" + id + "\", \"squadSize\": " + squad +
        ", \"startingHealth\": 30, \"damagePerSurvivor\": 5" + extra + " }";

    //вспомогательный метод для создания провайдера из набора уровней
    private static LevelProvider Load(params string[] levels) =>
        LevelProvider.FromJson("{ \"levels\": [ " + string.Join(", ", levels) + " ] }", TestData.Cards());

    //проверяем что уровни загружаются и сортируются по id
    [Fact]
    public void FromJson_LoadsLevelsSortedById()
    {
        LevelProvider provider = Load(Level(2, 3), Level(1, 2));

        Assert.Equal(new[] { 1, 2 }, provider.GetAll().Select(l => l.Id)); //сортировка сработала
        Assert.Equal(1, provider.GetFirst().Id); //первый уровень имеет id 1
        Assert.Equal(30, provider.GetFirst().StartingHealth); //здоровье подтянулось
        Assert.Equal(5, provider.GetFirst().DamagePerSurvivor); //урон подтянулся
    }

    //проверяем что GetNext возвращает следующий уровень или null если текущий последний
    [Fact]
    public void GetNext_ReturnsFollowingLevelOrNullForLast()
    {
        LevelProvider provider = Load(Level(1, 2), Level(2, 3));

        Assert.Equal(2, provider.GetNext(1)!.Id); //после 1 идет 2
        Assert.Null(provider.GetNext(2)); //после 2 ничего нет
    }

    //проверяем что запрос несуществующего уровня по id или next выбрасывает исключение
    [Fact]
    public void GetById_Unknown_Throws()
    {
        Assert.Throws<KeyNotFoundException>(() => Load(Level(1, 2)).GetById(99));
        Assert.Throws<KeyNotFoundException>(() => Load(Level(1, 2)).GetNext(99));
    }

    //проверяем что список доступных карт (availableCardIds) необязателен
    [Fact]
    public void FromJson_AvailableCardIdsAreOptional()
    {
        LevelProvider provider = Load(
            Level(1, 2, ", \"availableCardIds\": [\"warrior\"]"),
            Level(2, 3));

        Assert.Equal(new[] { "warrior" }, provider.GetById(1).AvailableCardIds); //список есть
        Assert.Null(provider.GetById(2).AvailableCardIds); //списка нет
    }

    //проверяем что размер отряда не может уменьшаться на следующих уровнях
    [Fact]
    public void FromJson_SquadSizeCannotShrink()
    {
        var ex = Assert.Throws<ConfigurationException>(() => Load(Level(1, 3), Level(2, 2)));
        Assert.Contains("squadSize", ex.Message); //в ошибке указано поле
    }

    //проверяем что дубликаты id уровней вызывают ошибку
    [Fact]
    public void FromJson_DuplicateIds_Throws()
    {
        Assert.Throws<ConfigurationException>(() => Load(Level(1, 2), Level(1, 3)));
    }

    //проверяем что ссылка на несуществующую карту в уровне вызывает ошибку
    [Fact]
    public void FromJson_UnknownCardInLevel_Throws()
    {
        var ex = Assert.Throws<ConfigurationException>(
            () => Load(Level(1, 2, ", \"availableCardIds\": [\"dragon\"]")));
        Assert.Contains("dragon", ex.Message); //в ошибке указана плохая карта
    }

    //проверяем что размер отряда (squadSize) должен быть больше нуля
    [Fact]
    public void FromJson_SquadSizeMustBePositive()
    {
        Assert.Throws<ConfigurationException>(() => Load(Level(1, 0)));
    }

    //проверяем что урон за выжившего (damagePerSurvivor) должен быть больше нуля
    [Fact]
    public void FromJson_DamagePerSurvivorMustBePositive()
    {
        string bad = "{ \"id\": 1, \"name\": \"L\", \"squadSize\": 2, \"startingHealth\": 30, \"damagePerSurvivor\": 0 }";
        Assert.Throws<ConfigurationException>(() => Load(bad));
    }

    //проверяем что битый json или пустой список уровней вызывают ошибку
    [Fact]
    public void FromJson_BrokenJsonOrEmptyList_Throws()
    {
        Assert.Throws<ConfigurationException>(() => LevelProvider.FromJson("{ oops", TestData.Cards()));
        Assert.Throws<ConfigurationException>(() => LevelProvider.FromJson("{ \"levels\": [] }", TestData.Cards()));
    }

    //проверяем что попытка загрузить несуществующий файл вызывает ошибку
    [Fact]
    public void LoadFromFile_MissingFile_Throws()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        Assert.Throws<ConfigurationException>(() => LevelProvider.LoadFromFile(path, TestData.Cards()));
    }
}