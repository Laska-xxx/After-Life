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
            int baseDamage = Formula.Calculate(context.User, target);
            bool critical = baseDamage > 0 && context.IsCritical(target);
            int damage = context.Battle.DealDamage(target, baseDamage, critical ? context.User.CriticalDamagePercent : 100);
            context.Battle.AddLog($"{context.Battle.GetUnitName(context.User)} → {context.Battle.GetUnitName(target)}: {damage}" +
                (critical ? " · КРИТ!" : string.Empty));
        }
    }
}
