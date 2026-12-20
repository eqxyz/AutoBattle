namespace AutoBattler.Contracts;

/// <summary>Ошибка в cards.json или levels.json.</summary>
public class ConfigurationException : Exception
{
    public ConfigurationException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Ошибка при загрузке сохранения.</summary>
public class SaveDataException : Exception
{
    public SaveDataException(string message, Exception? inner = null) : base(message, inner) { }
}
