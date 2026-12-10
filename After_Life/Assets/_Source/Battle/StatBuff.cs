using System;

namespace Battle
{
    public class StatBuff
    {
        private bool _activeThisTurn;

        public object Source { get; }
        public int AttackPercent { get; }
        public int DefensePercent { get; }
        public int RemainingCycles { get; private set; }
        public bool IsExpired { get; private set; }

        public StatBuff(object source, int attackPercent, int defensePercent, int cycles)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            AttackPercent = attackPercent;
            DefensePercent = defensePercent;
            RemainingCycles = cycles;
        }

        public void BeginTurn()
        {
            IsExpired = RemainingCycles == 0;
            _activeThisTurn = !IsExpired;
            if (_activeThisTurn) RemainingCycles--;
        }

        public int DisplayCycles => RemainingCycles + (_activeThisTurn ? 1 : 0);
    }
}
