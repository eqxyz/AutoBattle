using AutoBattler.Contracts;

namespace AutoBattler.Game;

/// <summary>проводит бой, бойцы бьют по очереди, цель: первый живой враг</summary>
public class BattleService : IBattleService
{
    public BattleResult Fight( // получает 2 отряда и возвразает результат
        IReadOnlyList<IUnit> firstSquad,
        IReadOnlyList<IUnit> secondSquad)
    {
        Validate(firstSquad, nameof(firstSquad)); // проверяет на пустоту и смерть
        Validate(secondSquad, nameof(secondSquad));

        List<AttackEvent> events = new List<AttackEvent>(); // события атак
        int turn = 0;
        BattleSide? winner = null; // в начале боя победителя нет,поэтому ?

        while (winner == null) // осн цикл боя
        {
            int rounds = Math.Max(firstSquad.Count, secondSquad.Count);
            for (int i = 0; i < rounds && winner == null; i++)
            {
                if (i < firstSquad.Count && firstSquad[i].IsAlive) 
                    winner = Attack(BattleSide.First, firstSquad[i], secondSquad);

                if (winner == null && i < secondSquad.Count && secondSquad[i].IsAlive)
                    winner = Attack(BattleSide.Second, secondSquad[i], firstSquad);
            }
        }

        return new BattleResult(winner.Value, Survivors(firstSquad), Survivors(secondSquad), events);

        BattleSide? FindWinner() // возвращает сторону победителя
        {
            if (!secondSquad.Any(u => u.IsAlive)) return BattleSide.First;
            if (!firstSquad.Any(u => u.IsAlive)) return BattleSide.Second;
            return null;
        }

        BattleSide? Attack(BattleSide side, IUnit attacker, IReadOnlyList<IUnit> enemies)
        {
            IUnit? target = enemies.FirstOrDefault(u => u.IsAlive);
            if (target == null) return side;

            List<string> triggered = new List<string>();
            int baseDamage = attacker.Damage;

            int afterOutgoing =  // модификатор атаки до нанесения
                attacker.Ability.ModifyOutgoingDamage(attacker, target, baseDamage);
            if (afterOutgoing != baseDamage) // атак способности
                triggered.Add(attacker.Ability.Name); // название в триггеред для рендера

            int afterIncoming = 
                target.Ability.ModifyIncomingDamage(target, attacker, afterOutgoing);
            if (afterIncoming != afterOutgoing) // зашитные способности
                triggered.Add(target.Ability.Name);

            int dealt = target.TakeDamage(Math.Max(1, afterIncoming)); // выбор урона
            events.Add(new AttackEvent(
                ++turn, 
                side,
                attacker.ToSnapshot(), // состояние атакующего
                target.ToSnapshot(), // состояние цели после получения урона
                dealt, 
                AttackKind.Normal, 
                triggered));

            BattleSide? outcome = FindWinner();
            if (outcome != null) return outcome;

            if (target.IsAlive)
            {
                outcome = ApplyStrikes(
                    OtherSide(side), 
                    target, 
                    target.Ability.OnDamaged(target, attacker));
                if (outcome != null) return outcome;
            }

            if (attacker.IsAlive)
            {
                List<IUnit> aliveEnemies = enemies.Where(u => u.IsAlive).ToList(); // осталвляет живых и добавляет в список
                outcome = ApplyStrikes(side, attacker, attacker.Ability.OnAttack(attacker, target, aliveEnemies));
                if (outcome != null) return outcome;
            }

            return null;
        }

        BattleSide? ApplyStrikes(BattleSide ownerSide, IUnit owner, IReadOnlyList<AbilityStrike> strikes) //применяет доп удары
        {
            foreach (AbilityStrike strike in strikes)
            {
                if (strike.Damage <= 0 || !strike.Target.IsAlive) continue;

                int dealt = strike.Target.TakeDamage(strike.Damage);
                events.Add(new AttackEvent(
                    ++turn, ownerSide, owner.ToSnapshot(), strike.Target.ToSnapshot(), dealt,
                    AttackKind.AbilityStrike, new[] { owner.Ability.Name }));

                BattleSide? outcome = FindWinner(); // после каждого удара проверяется победитель
                if (outcome != null) return outcome;
            }

            return null;
        }
    }

    private static BattleSide OtherSide(BattleSide side) // получает 1 сторону и возвращает противоположную
    {
        if (side == BattleSide.First)
        {
            return BattleSide.Second;
        }

        return BattleSide.First;
    }

    private static List<UnitSnapshot> Survivors(IReadOnlyList<IUnit> squad) // снимок живых бойцов
    {
        return squad.Where(u => u.IsAlive).Select(u => u.ToSnapshot()).ToList();
    }

    private static void Validate(IReadOnlyList<IUnit>? squad, string name)
    {
        if (squad == null) throw new ArgumentNullException(name);
        if (squad.Count == 0) throw new ArgumentException("Отряд пуст", name);
        if (squad.Any(u => !u.IsAlive)) throw new ArgumentException("Отряд содержит мертвых юнитов", name);
    }
}

