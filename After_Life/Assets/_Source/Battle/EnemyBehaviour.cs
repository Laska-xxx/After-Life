using System.Linq;
using Battle.Data;

namespace Battle
{
    public class EnemyBehaviour
    {
        public virtual string GetIntent(BattleController battle, BattleUnit unit, int cycle) => string.Empty;
        public virtual AbilityConfigSO ChooseAbility(BattleController battle, BattleUnit unit, int cycle) =>
            battle.GetConfig(unit).Skills.FirstOrDefault(ability => battle.CanUseAbility(unit, ability)) ?? battle.GetConfig(unit).BasicAttack;
        public virtual void AfterAction(BattleController battle, BattleUnit unit, int cycle) { }
    }
}
