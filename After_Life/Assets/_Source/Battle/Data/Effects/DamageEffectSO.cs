using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Damage", fileName = "DamageEffect")]
    public class DamageEffectSO : AbilityEffectSO
    {
        [field: SerializeField] public DamageFormulaSO Formula { get; private set; }
        public override bool IsConfigured => base.IsConfigured && Formula != null;
        public override bool CanApply(AbilityContext context, BattleUnit target) => target.IsTargetable;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            int damage = context.Battle.DealDamage(target, Formula.Calculate(context.User, target));
            context.Battle.AddLog($"{context.Battle.GetUnitName(context.User)} → {context.Battle.GetUnitName(target)}: {damage}");
        }
    }
}
