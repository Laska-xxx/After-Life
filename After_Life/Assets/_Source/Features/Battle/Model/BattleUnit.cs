using System;

namespace Features.Battle.Model
{
    public class BattleUnit
    {
        public BattleTeam Team { get; }
        public int MaxHealth { get; }
        public int CurrentHealth { get; private set; }
        public int Defense { get; }
        public int Speed { get; }
        public int Attack { get; }
        public bool IsAlive => CurrentHealth > 0;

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
    }
}
