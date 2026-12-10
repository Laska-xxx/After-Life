using System;

namespace Battle
{
    public class DamageCalculator
    {
        public int Calculate(int baseDamage, int defense, int damagePercent = 100, int criticalDamagePercent = 100)
        {
            if (baseDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(baseDamage));

            if (defense < 0)
                throw new ArgumentOutOfRangeException(nameof(defense));
            if (damagePercent < 0)
                throw new ArgumentOutOfRangeException(nameof(damagePercent));
            if (criticalDamagePercent < 100)
                throw new ArgumentOutOfRangeException(nameof(criticalDamagePercent));

            double damage = baseDamage * (double)damagePercent * criticalDamagePercent / (100.0 * (100.0 + defense));

            return (int)Math.Floor(damage);
        }
    }
}
