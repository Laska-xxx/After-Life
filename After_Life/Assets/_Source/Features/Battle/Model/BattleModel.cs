using System;
using System.Collections.Generic;
using System.Linq;

namespace Features.Battle.Model
{
    public class BattleModel
    {
        private readonly BattleUnit[] _units;

        public IReadOnlyList<BattleUnit> Units { get; }
        public bool HeroesDefeated =>
            !_units.Any(unit => unit.Team == BattleTeam.Heroes && unit.IsAlive);

        public bool EnemiesDefeated =>
            !_units.Any(unit => unit.Team == BattleTeam.Enemies && unit.IsAlive);
        public bool IsFinished => HeroesDefeated || EnemiesDefeated;

        public BattleModel(IEnumerable<BattleUnit> units)
        {
            if (units == null)
                throw new ArgumentNullException(nameof(units));

            _units = units.ToArray();

            if (_units.Any(unit => unit == null))
                throw new ArgumentException("Участник боя не может быть null.", nameof(units));

            if (_units.Distinct().Count() != _units.Length)
                throw new ArgumentException("Участник добавлен в бой повторно.", nameof(units));

            Units = Array.AsReadOnly(_units);
        }
    }
}
