
using System;
using System.Collections.Generic;
using System.Linq;
using AutoBattler.Contracts;

namespace AutoBattler.Game.Rendering;

///<summary>печатает игру в консоль</summary>
public class BattleConsoleRenderer : IBattleRenderer
{
    private const int Width = 40;
    private const int Column = 25;

    private readonly TextWriter _out;

    public BattleConsoleRenderer(TextWriter output)
    {
        if (output == null)
        {
            throw new ArgumentNullException("output");
        }

        _out = output;
    }

    public void ShowLevelIntro(LevelInfo level, PlayerStatus first, PlayerStatus second)
    {
        Line();
        Banner("AUTO BATTLER");
        Line();

        _out.WriteLine($"УРОВЕНЬ {level.Id}: {level.Name}");
        _out.WriteLine(Pad($"{first.Name} (здоровье {first.Health})") +
                       $"{second.Name} (здоровье {second.Health})");

        Line();
    }

    public void ShowRoster(PlayerStatus first, IReadOnlyList<UnitSnapshot> firstSquad,
                           PlayerStatus second, IReadOnlyList<UnitSnapshot> secondSquad)
    {
        _out.WriteLine();
        _out.WriteLine(Pad(first.Name.ToUpperInvariant()) + second.Name.ToUpperInvariant());
        _out.WriteLine();

        int rows = Math.Max(firstSquad.Count, secondSquad.Count);

        for (int i = 0; i < rows; i++)
        {
            _out.WriteLine(Pad(Title(firstSquad, i)) + Title(secondSquad, i));
            _out.WriteLine(Pad(Health(firstSquad, i)) + Health(secondSquad, i));
            _out.WriteLine();
        }

        Line();
        Banner("НАЧАЛО БОЯ");
        Line();
        _out.WriteLine();
    }

    public void ShowAttack(AttackEvent attack)
    {
        if (attack.Kind == AttackKind.AbilityStrike)
        {
            _out.WriteLine($"[{attack.Turn}] Способность «{attack.Attacker.AbilityName}»: {attack.Attacker.Name} → {attack.Target.Name}");
        }
        else
        {
            _out.WriteLine($"[{attack.Turn}] {attack.Attacker.Name} атакует: {attack.Target.Name}!");

            if (attack.Triggered.Count > 0)
            {
                _out.WriteLine($"    Способность: {string.Join(", ", attack.Triggered)}");
            }
        }

        _out.WriteLine($"    Урон: {attack.DamageDealt}");

        string dead = "";

        if (attack.TargetDied)
        {
            dead = "  -- ПОГИБАЕТ";
        }

        _out.WriteLine($"    {attack.Target.Name}: здоровье {attack.Target.CurrentHealth}/{attack.Target.MaxHealth}{dead}");
        _out.WriteLine();
    }

    public void ShowBattleResult(BattleResult result, PlayerStatus winner, PlayerStatus loser, int healthLost)
    {
        Line();

        _out.WriteLine($"{winner.Name.ToUpperInvariant()} ПОБЕЖДАЕТ В БОЮ!");
        _out.WriteLine($"Выжившие: {string.Join(", ", result.WinnerSurvivors.Select(s => s.Name))}");
        _out.WriteLine($"{loser.Name} теряет здоровье: {healthLost} ({loser.Health + healthLost} -> {loser.Health})");

        Line();
        _out.WriteLine();
    }

    public void ShowGameOver(GameOutcome outcome)
    {
        Line();
        Banner("ИГРА ОКОНЧЕНА");
        Line();

        _out.WriteLine($"{outcome.First.Name}: здоровье {outcome.First.Health}");
        _out.WriteLine($"{outcome.Second.Name}: здоровье {outcome.Second.Health}");

        if (outcome.WinnerName != null)
        {
            _out.WriteLine($"ПОБЕДИТЕЛЬ ИГРЫ: {outcome.WinnerName.ToUpperInvariant()}!");
        }
        else
        {
            _out.WriteLine("НИЧЬЯ!");
        }

        Line();
    }

    private void Line()
    {
        _out.WriteLine(new string('=', Width));
    }

    private void Banner(string text)
    {
        _out.WriteLine(text.PadLeft((Width + text.Length) / 2));
    }

    private static string Pad(string text)
    {
        return text.PadRight(Column);
    }

    private static string Title(IReadOnlyList<UnitSnapshot> squad, int index)
    {
        if (index < squad.Count)
        {
            return $"{squad[index].Name} [{squad[index].AbilityName}]";
        }

        return "";
    }

    private static string Health(IReadOnlyList<UnitSnapshot> squad, int index)
    {
        if (index < squad.Count)
        {
            return $"Здоровье: {squad[index].CurrentHealth}/{squad[index].MaxHealth}";
        }

        return "";
    }
}
