using System;

namespace Features.Battle.Model
{
    public class DamageCalculator
    {
        public int Calculate(int baseDamage, int defense)
        {
            if (baseDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(baseDamage));

            if (defense < 0)
                throw new ArgumentOutOfRangeException(nameof(defense));

            double damage = baseDamage * 100.0 / (100.0 + defense);

            return (int)Math.Floor(damage);
        }
    }
}
