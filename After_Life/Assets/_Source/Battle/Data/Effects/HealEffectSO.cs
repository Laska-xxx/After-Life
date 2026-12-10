using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Heal", fileName = "HealEffect")]
    public class HealEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Range(0, 100)] public int MaxHealthPercent { get; private set; } = 20;
        [field: SerializeField, Min(0)] public int FlatAmount { get; private set; }
        public override bool IsConfigured => base.IsConfigured && MaxHealthPercent >= 0 && MaxHealthPercent <= 100 &&
            FlatAmount >= 0 && (MaxHealthPercent > 0 || FlatAmount > 0);
        public override bool CanApply(AbilityContext context, BattleUnit target) => base.CanApply(context, target) && target.CurrentHealth < target.MaxHealth;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            int amount = checked((int)((long)target.MaxHealth * MaxHealthPercent / 100 + FlatAmount));
            int before = target.CurrentHealth;
            target.Heal(amount);
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: лечение +{target.CurrentHealth - before} HP");
        }
    }
}
