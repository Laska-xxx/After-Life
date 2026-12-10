using System;
using System.Collections.Generic;
using System.Linq;

namespace Battle
{
    public class TurnQueue
    {
        private List<BattleUnit> _units;
        private readonly List<BattleUnit> _pendingUnits = new List<BattleUnit>();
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
                .ToList();
        }

        public void AddUnit(BattleUnit unit)
        {
            if (unit == null)
                throw new ArgumentNullException(nameof(unit));
            if (_units.Contains(unit) || _pendingUnits.Contains(unit))
                throw new ArgumentException("Участник уже находится в очереди.", nameof(unit));
            _pendingUnits.Add(unit);
        }

        public bool TryGetNext(out BattleUnit unit)
        {
            unit = null;
            if (!_units.Concat(_pendingUnits).Any(participant => participant.IsAlive))
                return false;

            while (true)
            {
                if (_nextIndex == _units.Count)
                {
                    _units = _units.Concat(_pendingUnits).OrderByDescending(participant => participant.Speed)
                        .ThenBy(participant => participant.Team).ToList();
                    _pendingUnits.Clear();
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

        public IReadOnlyList<BattleUnit> GetUpcoming(int count)
        {
            return GetUpcomingTurns(count).Select(turn => turn.Unit).ToList();
        }

        public IReadOnlyList<BattleTurn> GetUpcomingTurns(int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            var upcoming = new List<BattleTurn>();
            if (!_units.Concat(_pendingUnits).Any(unit => unit.IsAlive))
                return upcoming;

            int index = _nextIndex;
            int cycle = Cycle;
            var units = _units.ToList();
            var pending = _pendingUnits.ToList();
            while (upcoming.Count < count)
            {
                if (index == units.Count)
                {
                    units = units.Concat(pending).OrderByDescending(unit => unit.Speed).ThenBy(unit => unit.Team).ToList();
                    pending.Clear();
                    index = 0;
                    cycle++;
                }

                var unit = units[index++];
                if (unit.IsAlive)
                    upcoming.Add(new BattleTurn(unit, cycle));
            }

            return upcoming;
        }
    }
}
