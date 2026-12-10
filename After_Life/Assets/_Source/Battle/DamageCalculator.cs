using System;

namespace Battle
{
    public class DamageCalculator
    {
        public int Calculate(int baseDamage, int defense, int damagePercent = 100)
        {
            if (baseDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(baseDamage));

            if (defense < 0)
                throw new ArgumentOutOfRangeException(nameof(defense));
            if (damagePercent < 0)
                throw new ArgumentOutOfRangeException(nameof(damagePercent));

            double damage = baseDamage * (double)damagePercent / (100.0 + defense);

            return (int)Math.Floor(damage);
        }
    }
}
