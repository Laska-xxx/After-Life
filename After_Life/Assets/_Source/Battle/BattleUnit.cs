using System;

namespace Battle
{
    public class BattleUnit
    {
        private int _confusionCycles;
        private bool _confusionActiveThisTurn;
        private int _defenseReductionCycles;
        private bool _defenseReductionActive;

        public BattleTeam Team { get; }
        public int MaxHealth { get; }
        public int CurrentHealth { get; private set; }
        public int BaseDefense { get; }
        public int Defense => (int)((long)BaseDefense * (100 - DefenseReductionPercent) / 100);
        public int Speed { get; }
        public int Attack { get; }
        public bool IsAlive => CurrentHealth > 0;
        public bool IsSummoned { get; }
        public float WrongTargetChance { get; private set; }
        public int ConfusionCycles => _confusionCycles + (_confusionActiveThisTurn ? 1 : 0);
        public bool HasConfusion => ConfusionCycles > 0;
        public int DefenseReductionPercent { get; private set; }
        public int DefenseReductionCycles => _defenseReductionCycles + (_defenseReductionActive ? 1 : 0);
        public bool HasDefenseReduction => DefenseReductionCycles > 0;

        public BattleUnit(BattleTeam team, int maxHealth, int defense, int speed, int attack = 0, bool summoned = false)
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

            Team = team;
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
            BaseDefense = defense;
            Speed = speed;
            Attack = attack;
            IsSummoned = summoned;
        }

        public void TakeDamage(int damage)
        {
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage));

            CurrentHealth -= Math.Min(CurrentHealth, damage);
        }

        public void ApplyConfusion(float wrongTargetChance, int cycles)
        {
            if (wrongTargetChance < 0f || wrongTargetChance > 1f)
                throw new ArgumentOutOfRangeException(nameof(wrongTargetChance));
            if (cycles <= 0)
                throw new ArgumentOutOfRangeException(nameof(cycles));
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
        }

        public void ApplyDefenseReduction(int percent, int cycles)
        {
            if (percent <= 0 || percent > 100)
                throw new ArgumentOutOfRangeException(nameof(percent));
            if (cycles <= 0)
                throw new ArgumentOutOfRangeException(nameof(cycles));
            DefenseReductionPercent = Math.Max(DefenseReductionPercent, percent);
            _defenseReductionCycles = Math.Max(DefenseReductionCycles, cycles);
            _defenseReductionActive = false;
        }

        public void ClearDefenseReduction()
        {
            DefenseReductionPercent = 0;
            _defenseReductionCycles = 0;
            _defenseReductionActive = false;
        }
    }
}
