using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Confusion", fileName = "ConfusionEffect")]
    public class ConfusionEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Range(0f, 1f)] public float WrongTargetChance { get; private set; } = .25f;
        [field: SerializeField, Min(1)] public int Duration { get; private set; } = 1;
        [field: SerializeField] public bool CanCleanse { get; private set; } = true;
        public override bool IsConfigured => base.IsConfigured && WrongTargetChance >= 0f && WrongTargetChance <= 1f && Duration > 0;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.ApplyConfusion(WrongTargetChance, Duration, CanCleanse);
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: растерянность ({Duration} цикл.)");
        }
    }
}
