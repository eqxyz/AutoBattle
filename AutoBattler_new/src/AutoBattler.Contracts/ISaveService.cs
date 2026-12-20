namespace AutoBattler.Contracts;

/// <summary>Сохранение и загрузка игры.</summary>
public interface ISaveService
{
    bool HasSave { get; }
    void Save(GameSave save);

    /// <summary>Загружает сохранение.</summary>
    /// <exception cref="SaveDataException">Файла нет, он повреждён или другой версии.</exception>
    GameSave Load();

    void Delete();
}
