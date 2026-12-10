using System;
using System.Collections.Generic;
using Battle.Data;

namespace Battle
{
    public class AbilityState
    {
        private readonly List<BattleUnit> _preparedTargets = new List<BattleUnit>();
        private int _readyCycle;

        public AbilityConfigSO Config { get; }
        public BattleUnit Owner { get; }
        public int UseCount { get; private set; }
        public int PreparationRemaining { get; private set; }
        public bool IsPreparing { get; private set; }
        public IReadOnlyList<BattleUnit> PreparedTargets => _preparedTargets.AsReadOnly();
        public bool IsExhausted => Config.MaxUsesPerBattle > 0 && UseCount >= Config.MaxUsesPerBattle;
        public bool IsAllowed => !Owner.IsSummoned || Config.AvailableToSummoned;

        public AbilityState(BattleUnit owner, AbilityConfigSO config)
        {
            Owner = owner ?? throw new ArgumentNullException(nameof(owner));
            Config = config != null ? config : throw new ArgumentNullException(nameof(config));
        }

        public int GetCooldownRemaining(int cycle) => Math.Min(Config.CooldownCycles, Math.Max(0, _readyCycle - cycle));
        public bool IsReady(int cycle) => IsAllowed && !IsExhausted && !IsPreparing && cycle >= _readyCycle;

        internal void StartPreparation(IEnumerable<BattleUnit> targets)
        {
            _preparedTargets.Clear();
            _preparedTargets.AddRange(targets);
            PreparationRemaining = Config.PreparationTurns;
            IsPreparing = true;
        }

        internal bool AdvancePreparation()
        {
            PreparationRemaining--;
            return PreparationRemaining <= 0;
        }

        internal void ClearPreparation()
        {
            _preparedTargets.Clear();
            PreparationRemaining = 0;
            IsPreparing = false;
        }

        internal void MarkUsed(int cycle)
        {
            UseCount++;
            _readyCycle = Config.CooldownCycles == 0 ? cycle : checked(cycle + Config.CooldownCycles + 1);
        }
    }
}
