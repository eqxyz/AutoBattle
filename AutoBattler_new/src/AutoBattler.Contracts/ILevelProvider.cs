namespace AutoBattler.Contracts;

/// <summary>источник уровней (levels.json)</summary>
public interface ILevelProvider
{
    ///<summary>все уровни по порядку</summary>
    IReadOnlyList<LevelInfo> GetAll();

    LevelInfo GetFirst();

    LevelInfo GetById(int id);

    ///<summary>Следующий уровень или null, если этот последний</summary>
    LevelInfo? GetNext(int currentLevelId);
}
