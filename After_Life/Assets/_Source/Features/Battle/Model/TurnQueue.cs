using System;
using System.Collections.Generic;
using System.Linq;

namespace Features.Battle.Model
{
    public class TurnQueue
    {
        private readonly BattleUnit[] _units;
        private int _nextIndex;

        public int Cycle { get; private set; } = 1;

        public TurnQueue(IEnumerable<BattleUnit> units)
        {
            if (units == null)
                throw new ArgumentNullException(nameof(units));

            var participants = units.ToArray();
            if (participants.Any(unit => unit == null))
                throw new ArgumentException("Участник боя не может быть null.", nameof(units));

            if (participants.Distinct().Count() != participants.Length)
                throw new ArgumentException("Участник добавлен в очередь повторно.", nameof(units));

            _units = participants.OrderByDescending(unit => unit.Speed)
                .ThenBy(unit => unit.Team)
                .ToArray();
        }

        public bool TryGetNext(out BattleUnit unit)
        {
            unit = null;
            if (!_units.Any(participant => participant.IsAlive))
                return false;

            while (true)
            {
                if (_nextIndex == _units.Length)
                {
                    _nextIndex = 0;
                    Cycle++;
                }

                var candidate = _units[_nextIndex++];

                if (candidate.IsAlive)
                {
                    unit = candidate;
                    return true;
                }
            }
        }
    }
}
