using System;
using System.Collections.Generic;
using System.Linq;
using Battle.Data;

namespace Battle
{
    public class AbilityContext
    {
        private readonly HashSet<BattleUnit> _bleedingBeforeAbility;
        private readonly Dictionary<BattleUnit, bool> _criticalHits = new Dictionary<BattleUnit, bool>();
        private int _criticalHitIndex = -1;
        public BattleController Battle { get; }
        public BattleUnit User { get; }
        public DamageCalculator DamageCalculator { get; }
        public Random Random { get; }
        public AbilityConfigSO Ability { get; }
        public int HitIndex { get; internal set; }
        public bool IsLastHit => HitIndex == (Ability != null ? Ability.HitCount : 1) - 1;
        public bool WasBleeding(BattleUnit unit) => _bleedingBeforeAbility.Contains(unit);

        public bool IsCritical(BattleUnit target)
        {
            if (_criticalHitIndex != HitIndex)
            {
                _criticalHits.Clear();
                _criticalHitIndex = HitIndex;
            }
            if (!_criticalHits.TryGetValue(target, out bool critical))
            {
                critical = User.CriticalChance == 100 || User.CriticalChance > 0 && Random.NextDouble() < User.CriticalChance / 100.0;
                _criticalHits.Add(target, critical);
            }
            return critical;
        }

        public AbilityContext(BattleController battle, BattleUnit user, DamageCalculator damageCalculator, Random random, AbilityConfigSO ability = null)
        {
            Battle = battle;
            User = user;
            DamageCalculator = damageCalculator;
            Random = random;
            Ability = ability;
            _bleedingBeforeAbility = new HashSet<BattleUnit>(battle.Model.Units.Where(unit => unit.HasBleeding));
        }
    }
}
