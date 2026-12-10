namespace Battle
{
    public abstract class EnemyBehaviour
    {
        public virtual string GetIntent(int cycle) => string.Empty;
        public abstract void AfterAttack(BattleController battle, BattleUnit attacker, BattleUnit target, int cycle);
    }
}
