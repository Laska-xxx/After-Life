using System;

namespace Battle
{
    public class BattleUnit
    {
        private int _confusionCycles;
        private bool _confusionActiveThisTurn;

        public BattleTeam Team { get; }
        public int MaxHealth { get; }
        public int CurrentHealth { get; private set; }
        public int Defense { get; }
        public int Speed { get; }
        public int Attack { get; }
        public bool IsAlive => CurrentHealth > 0;
        public float WrongTargetChance { get; private set; }
        public int ConfusionCycles => _confusionCycles + (_confusionActiveThisTurn ? 1 : 0);
        public bool HasConfusion => ConfusionCycles > 0;

        public BattleUnit(BattleTeam team, int maxHealth, int defense, int speed, int attack = 0)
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
            Defense = defense;
            Speed = speed;
            Attack = attack;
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

        public void BeginTurn()
        {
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
    }
}
