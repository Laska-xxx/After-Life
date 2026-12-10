namespace Battle
{
    public class BattleTurn
    {
        public BattleUnit Unit { get; }
        public int Cycle { get; }

        public BattleTurn(BattleUnit unit, int cycle)
        {
            Unit = unit;
            Cycle = cycle;
        }
    }
}
