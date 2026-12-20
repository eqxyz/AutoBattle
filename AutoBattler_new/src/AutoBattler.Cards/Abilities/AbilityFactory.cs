
using AutoBattler.Contracts;

namespace AutoBattler.Cards.Abilities;

///<summary>создаёт способность по строке из JSON (armor, thorns и т.д.)</summary>
public static class AbilityFactory
{
    //словарь фабрик: строка из JSON и способ создания способности
    //создаем словарь типа ключ - название способности, значение - функция создания способности
    private static readonly Dictionary<string, Func<int, IAbility>> Creators =
        new Dictionary<string, Func<int, IAbility>>(StringComparer.OrdinalIgnoreCase)
        {
            ["armor"] = value => new ArmorAbility(value),
            ["sniper"] = value => new SniperAbility(value),
            ["ambush"] = value => new AmbushAbility(value),
            ["splash"] = value => new SplashAbility(value),
            ["thorns"] = value => new ThornsAbility(value)
        };

    ///<summary>проверяет, существует ли такая способность</summary>
    public static bool IsKnown(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            return false;
        }

        return Creators.ContainsKey(type.Trim());
    }

    ///<summary>создаёт способность по данным карты</summary>
    public static IAbility Create(AbilityData data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        if (!IsKnown(data.Type))
        {
            throw new ConfigurationException($"Неизвестный тип способности '{data.Type}'.");
        }

        try
        {
            return Creators[data.Type.Trim()](data.Value);
            //Creators['armor'] - находим в словаре создание Armor
            //data.Value - вызываем найденную функцию и передаем число 5
            //функция выполняет new ArmorAbility(5) и полчуаем готовый обьект способности
            
        }
        catch (ArgumentOutOfRangeException ex)
        {
            //оборачиваем ошибку значения в исключение конфигурации
            throw new ConfigurationException(
                $"Неверное значение способности '{data.Type}': {data.Value}.", ex);
        }
    }
}
