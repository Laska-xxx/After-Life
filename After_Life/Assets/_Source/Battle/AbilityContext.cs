using System;

namespace Battle
{
    public class AbilityContext
    {
        public BattleController Battle { get; }
        public BattleUnit User { get; }
        public DamageCalculator DamageCalculator { get; }
        public Random Random { get; }

        public AbilityContext(BattleController battle, BattleUnit user, DamageCalculator damageCalculator, Random random)
        {
            Battle = battle;
            User = user;
            DamageCalculator = damageCalculator;
            Random = random;
        }
    }
}
