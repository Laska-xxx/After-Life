using System;
using System.Collections.Generic;
using System.Linq;

namespace Battle
{
    public class BattleModel
    {
        private readonly List<BattleUnit> _units;

        public IReadOnlyList<BattleUnit> Units { get; }
        public bool HeroesDefeated =>
            !_units.Any(unit => unit.Team == BattleTeam.Heroes && unit.IsAlive && !unit.IsCaptured);

        public bool EnemiesDefeated =>
            !_units.Any(unit => unit.Team == BattleTeam.Enemies && unit.IsAlive);
        public bool IsFinished => HeroesDefeated || EnemiesDefeated;

        public BattleModel(IEnumerable<BattleUnit> units)
        {
            if (units == null)
                throw new ArgumentNullException(nameof(units));

            _units = units.ToList();

            if (_units.Any(unit => unit == null))
                throw new ArgumentException("Участник боя не может быть null.", nameof(units));

            if (_units.Distinct().Count() != _units.Count)
                throw new ArgumentException("Участник добавлен в бой повторно.", nameof(units));

            Units = _units.AsReadOnly();
        }

        public void AddUnit(BattleUnit unit)
        {
            if (unit == null)
                throw new ArgumentNullException(nameof(unit));
            if (_units.Contains(unit))
                throw new ArgumentException("Участник уже находится в бою.", nameof(unit));
            _units.Add(unit);
        }
    }
}
