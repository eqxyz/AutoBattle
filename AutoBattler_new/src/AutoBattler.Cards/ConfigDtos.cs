namespace AutoBattler.Cards;

//классы для чтения данных из JSON
//из них создаются Card и LevelInfo

//корневой объект json-файла с картами
internal class CardsFileDto
{
    //список карт, может отсутствовать в json
    //но и сама карта также может быть пустой
    public List<CardDto?>? Cards { get; set; }
}

//описание одной карты в json
internal class CardDto
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public int Health { get; set; }
    public int Damage { get; set; }
    public AbilityDto? Ability { get; set; } // способность может отсутствовать
}

//описание способности
internal class AbilityDto
{
    public string? Type { get; set; } //тип способности, например armor или sniper
    public int Value { get; set; } //значение способности
}

//корневой объект json-файла с уровнями
internal class LevelsFileDto
{
    //список уровней, может отсутствовать в json
    public List<LevelDto?>? Levels { get; set; }
}

//описание одного уровня
internal class LevelDto
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int SquadSize { get; set; }
    public int StartingHealth { get; set; }
    public int DamagePerSurvivor { get; set; }//урон за каждого выжившего бойца
    public List<string>? AvailableCardIds { get; set; }//доступные карты на уровне
}