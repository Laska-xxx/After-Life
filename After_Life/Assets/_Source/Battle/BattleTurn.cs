namespace Battle
{
    public class BattleTurn
    {
        public BattleUnit Unit { get; }
        public int Cycle { get; }
        public bool IsExtra { get; }

        public BattleTurn(BattleUnit unit, int cycle, bool extra = false)
        {
            Unit = unit;
            Cycle = cycle;
            IsExtra = extra;
        }
    }
}
