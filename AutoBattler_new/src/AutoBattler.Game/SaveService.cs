using System.Text.Json;
using AutoBattler.Contracts; // типы данных сохранения и интерфейс ISaveService

namespace AutoBattler.Game;

/// <summary>сохраняет игру в JSON, сначала пишет во временный файл, потом заменяет основной</summary>
public class SaveService : ISaveService

{
    private static JsonSerializerOptions JsonOptions = //поле хранит настройки которые используются и при записи и при чтении
        new JsonSerializerOptions(JsonSerializerDefaults.Web) 
            { WriteIndented = true }; //форматирование json в веб-стиле , файл в читаемом формате

    private string _path;

    public SaveService(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) //null пустая или из пробелов
            throw new ArgumentException("Путь сохранения обязателен", nameof(filePath)); //если имя изменится,подхватит новое
        _path = filePath;
    }

    public bool HasSave => File.Exists(_path); //.NET проверяте

    public void Save(GameSave save) //собирает данные сохранения и передаёт объект параметром save
    {
        if (save == null) 
            throw new ArgumentNullException(nameof(save));

        string? directory = Path.GetDirectoryName(Path.GetFullPath(_path)); // определение и создание папки
        if (!string.IsNullOrEmpty(directory))   
            Directory.CreateDirectory(directory);

        string temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(save, JsonOptions));
        File.Move(temporary, _path, overwrite: true);
    }

    public GameSave Load()
    {
        if (!File.Exists(_path)) 
            throw new SaveDataException("Файл сохранения не найден.");

        GameSave? save;
        try
        {
            save = JsonSerializer.Deserialize<GameSave>(File.ReadAllText(_path), JsonOptions);
        }
        catch (JsonException ex) //json поврежден
        {
            throw new SaveDataException($"Файл сохранения повреждён: {ex.Message}", ex);
        }
        catch (IOException ex)  // проблема с чтением файла
        {
            throw new SaveDataException($"Не удалось прочитать файл сохранения: {ex.Message}", ex);
        }

        if (save == null) throw new SaveDataException("Файл сохранения пуст.");
        if (save.Version != GameSave.CurrentVersion) // версии сохранения отличаются
            throw new SaveDataException($"Версия сохранения {save.Version} не поддерживается (нужна {GameSave.CurrentVersion}).");
        if (save.Players == null) throw new SaveDataException("В сохранении нет игроков.");

        foreach (PlayerSave? player in save.Players)
        {
            if (player == null || player.DeckCardIds == null || string.IsNullOrWhiteSpace(player.Name))
                throw new SaveDataException("В сохранении есть неверная запись игрока.");
        }

        return save;
    }

    public void Delete()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }
}

