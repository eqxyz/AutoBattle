using AutoBattler.Contracts;

namespace AutoBattler.Game;

/// <summary>игрок- имя, здоровье и колода</summary>
public class Player
{
    public Player(string name, int health, IDeck deck)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Требуется имя игрока", nameof(name));
        if (health < 0) throw new ArgumentOutOfRangeException(nameof(health), "Здоровье не может быть отрицательным");
        Name = name.Trim();
        Health = health;
        if (deck == null) throw new ArgumentNullException(nameof(deck));
        Deck = deck;
    }

    public string Name { get; }
    public int Health { get; private set; }
    public IDeck Deck { get; }
    public bool IsAlive => Health > 0;

    /// <summary>отнимает здоровье, не ниже 0</summary>
    /// <returns>сколько реально потеряно</returns>
    public int TakeDamage(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Урон не может быть отрицательным");
        int lost = Math.Min(amount, Health);
        Health -= lost;
        return lost;
    }

    /// <summary>имя и здоровье для экрана</summary>
    public PlayerStatus ToStatus() => new PlayerStatus(Name, Health);
}

