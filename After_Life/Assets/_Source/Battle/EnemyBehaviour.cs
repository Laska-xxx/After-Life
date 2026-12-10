namespace Battle
{
    public abstract class EnemyBehaviour
    {
        public virtual string GetIntent(int cycle) => string.Empty;
        public virtual bool TryTakeTurn(BattleController battle, BattleUnit unit, int cycle) => false;
        public virtual void AfterAttack(BattleController battle, BattleUnit attacker, BattleUnit target, int cycle) { }
    }
}
