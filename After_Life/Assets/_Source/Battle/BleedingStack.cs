using System;

namespace Battle
{
    public class BleedingStack
    {
        public decimal Damage { get; private set; }
        public int RemainingCycles { get; private set; }
        public bool CanCleanse { get; }

        public BleedingStack(decimal damage, int cycles, bool canCleanse = true)
        {
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (cycles <= 0) throw new ArgumentOutOfRangeException(nameof(cycles));
            Damage = damage;
            RemainingCycles = cycles;
            CanCleanse = canCleanse;
        }

        public void Tick() => RemainingCycles--;
        public void Amplify(int percent) => Damage *= 1 + percent / 100m;
        public BleedingStack Copy() => new BleedingStack(Damage, RemainingCycles, CanCleanse);
    }
}
