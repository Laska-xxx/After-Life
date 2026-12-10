using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Defense Reduction", fileName = "DefenseReductionEffect")]
    public class DefenseReductionEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Range(1, 100)] public int Percent { get; private set; } = 15;
        [field: SerializeField, Min(1)] public int Duration { get; private set; } = 2;
        [field: SerializeField] public bool CanCleanse { get; private set; } = true;
        [field: SerializeField] public bool OnlyLastHit { get; private set; }
        [field: SerializeField] public bool RequireExistingBleeding { get; private set; }
        public override bool IsConfigured => base.IsConfigured && Percent > 0 && Percent <= 100 && Duration > 0;
        public override bool CanApply(AbilityContext context, BattleUnit target) => base.CanApply(context, target) &&
            (!OnlyLastHit || context.IsLastHit) && (!RequireExistingBleeding || context.WasBleeding(target));

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.ApplyDefenseReduction(Percent, Duration, CanCleanse);
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: защита -{Percent}% · {Duration} цикл.");
        }
    }
}
