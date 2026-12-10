using System;
using System.Collections.Generic;
using System.Linq;

namespace Battle
{
    public class BattleUnit
    {
        private int _confusionCycles;
        private bool _confusionActiveThisTurn;
        private int _defenseReductionCycles;
        private bool _defenseReductionActive;
        private bool _confusionCanCleanse = true;
        private bool _defenseReductionCanCleanse = true;
        private readonly List<StatBuff> _statBuffs = new List<StatBuff>();
        private readonly List<BleedingStack> _bleeding = new List<BleedingStack>();
        public const int MaxBleedingStacks = 10;

        public BattleTeam Team { get; }
        public int MaxHealth { get; }
        public int CurrentHealth { get; private set; }
        public int BaseDefense { get; }
        public int Defense => (int)((long)BaseDefense * (100 + DefenseBuffPercent) * (100 - DefenseReductionPercent) / 10000);
        public int Speed { get; }
        public int BaseAttack { get; }
        public int CriticalChance { get; }
        public int CriticalDamagePercent { get; }
        public int Attack => (int)((long)BaseAttack * (100 + AttackBuffPercent) / 100);
        public int AttackBuffPercent => _statBuffs.Count == 0 ? 0 : _statBuffs.Max(buff => buff.AttackPercent);
        public int DefenseBuffPercent => _statBuffs.Count == 0 ? 0 : _statBuffs.Max(buff => buff.DefensePercent);
        public IReadOnlyList<StatBuff> StatBuffs => _statBuffs.AsReadOnly();
        public IReadOnlyList<BleedingStack> Bleeding => _bleeding.AsReadOnly();
        public bool HasBleeding => _bleeding.Count > 0;
        public bool CanCleanseConfusion => HasConfusion && _confusionCanCleanse;
        public bool CanCleanseDefenseReduction => HasDefenseReduction && _defenseReductionCanCleanse;
        public bool CanCleanseBleeding => _bleeding.Any(stack => stack.CanCleanse);
        public bool IsAlive => CurrentHealth > 0;
        public bool IsSummoned { get; }
        public bool IsStructure { get; }
        public bool IsCaptured { get; internal set; }
        public bool IsOnBoat { get; internal set; }
        public bool IsTargetable => IsAlive && !IsCaptured;
        public bool CanAct => IsTargetable && !IsOnBoat && !IsStructure;
        public int ActiveFromCycle { get; internal set; } = 1;
        public int DamageTakenPercent { get; internal set; } = 100;
        public float WrongTargetChance { get; private set; }
        public int ConfusionCycles => _confusionCycles + (_confusionActiveThisTurn ? 1 : 0);
        public bool HasConfusion => ConfusionCycles > 0;
        public int DefenseReductionPercent { get; private set; }
        public int DefenseReductionCycles => _defenseReductionCycles + (_defenseReductionActive ? 1 : 0);
        public bool HasDefenseReduction => DefenseReductionCycles > 0;

        public BattleUnit(BattleTeam team, int maxHealth, int defense, int speed, int attack = 0, bool summoned = false, bool structure = false,
            int criticalChance = 5, int criticalDamagePercent = 150)
        {
            if (!Enum.IsDefined(typeof(BattleTeam), team))
                throw new ArgumentOutOfRangeException(nameof(team));

            if (maxHealth <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxHealth));

            if (defense < 0)
                throw new ArgumentOutOfRangeException(nameof(defense));

            if (speed < 0)
                throw new ArgumentOutOfRangeException(nameof(speed));

            if (attack < 0)
                throw new ArgumentOutOfRangeException(nameof(attack));
            if (criticalChance < 0 || criticalChance > 100)
                throw new ArgumentOutOfRangeException(nameof(criticalChance));
            if (criticalDamagePercent < 100)
                throw new ArgumentOutOfRangeException(nameof(criticalDamagePercent));

            Team = team;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            BaseDefense = defense;
            Speed = speed;
            BaseAttack = attack;
            CriticalChance = structure ? 0 : criticalChance;
            CriticalDamagePercent = criticalDamagePercent;
            IsSummoned = summoned;
            IsStructure = structure;
        }

        public void TakeDamage(int damage)
        {
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage));

            CurrentHealth -= Math.Min(CurrentHealth, damage);
        }

        public void ApplyConfusion(float wrongTargetChance, int cycles, bool canCleanse = true)
        {
            if (wrongTargetChance < 0f || wrongTargetChance > 1f)
                throw new ArgumentOutOfRangeException(nameof(wrongTargetChance));
            if (cycles <= 0)
                throw new ArgumentOutOfRangeException(nameof(cycles));
            _confusionCanCleanse = !HasConfusion ? canCleanse : _confusionCanCleanse && canCleanse;
            WrongTargetChance = wrongTargetChance;
            _confusionCycles = Math.Max(_confusionCycles, cycles);
        }

        public void Heal(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (IsAlive)
                CurrentHealth += Math.Min(MaxHealth - CurrentHealth, amount);
        }

        public void BeginTurn()
        {
            foreach (var buff in _statBuffs) buff.BeginTurn();
            _statBuffs.RemoveAll(buff => buff.IsExpired);
            // Ослабление защиты действует и между ходами, поэтому не снимается в CompleteTurn.
            _defenseReductionActive = _defenseReductionCycles > 0;
            if (_defenseReductionActive)
                _defenseReductionCycles--;
            else
                DefenseReductionPercent = 0;

            _confusionActiveThisTurn = _confusionCycles > 0;
            if (_confusionActiveThisTurn)
                _confusionCycles--;
            else
                WrongTargetChance = 0f;
        }

        public void CompleteTurn()
        {
            _confusionActiveThisTurn = false;
            if (_confusionCycles == 0)
                WrongTargetChance = 0f;
        }

        public void ClearConfusion()
        {
            _confusionCycles = 0;
            _confusionActiveThisTurn = false;
            WrongTargetChance = 0f;
            _confusionCanCleanse = true;
        }

        public void ApplyDefenseReduction(int percent, int cycles, bool canCleanse = true)
        {
            if (percent <= 0 || percent > 100)
                throw new ArgumentOutOfRangeException(nameof(percent));
            if (cycles <= 0)
                throw new ArgumentOutOfRangeException(nameof(cycles));
            _defenseReductionCanCleanse = !HasDefenseReduction ? canCleanse : _defenseReductionCanCleanse && canCleanse;
            DefenseReductionPercent = Math.Max(DefenseReductionPercent, percent);
            _defenseReductionCycles = Math.Max(DefenseReductionCycles, cycles);
            _defenseReductionActive = false;
        }

        public void ApplyStatBuff(object source, int attackPercent, int defensePercent, int cycles)
        {
            if (attackPercent < 0 || defensePercent < 0 || cycles <= 0)
                throw new ArgumentOutOfRangeException(nameof(cycles));
            _statBuffs.RemoveAll(buff => buff.Source == source);
            _statBuffs.Add(new StatBuff(source, attackPercent, defensePercent, cycles));
        }

        public void ApplyBleeding(int count, decimal damage, int cycles, bool canCleanse = true)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (!IsAlive) return;
            for (int i = 0; i < count; i++) AddBleeding(new BleedingStack(damage, cycles, canCleanse));
        }

        public void AddBleeding(BleedingStack stack)
        {
            if (stack == null) throw new ArgumentNullException(nameof(stack));
            if (!IsAlive) return;
            if (_bleeding.Count == MaxBleedingStacks)
                _bleeding.Remove(_bleeding.OrderBy(item => item.RemainingCycles).First());
            _bleeding.Add(stack);
        }

        public int TickBleeding()
        {
            int damage = checked((int)Math.Floor(_bleeding.Sum(stack => stack.Damage)));
            foreach (var stack in _bleeding) stack.Tick();
            _bleeding.RemoveAll(stack => stack.RemainingCycles <= 0);
            return damage;
        }

        public void AmplifyBleeding(int percent)
        {
            if (percent < 0) throw new ArgumentOutOfRangeException(nameof(percent));
            foreach (var stack in _bleeding) stack.Amplify(percent);
        }

        public void ClearBleeding(bool onlyRemovable = false) => _bleeding.RemoveAll(stack => !onlyRemovable || stack.CanCleanse);

        public void ClearDefenseReduction()
        {
            DefenseReductionPercent = 0;
            _defenseReductionCycles = 0;
            _defenseReductionActive = false;
            _defenseReductionCanCleanse = true;
        }
    }
}
