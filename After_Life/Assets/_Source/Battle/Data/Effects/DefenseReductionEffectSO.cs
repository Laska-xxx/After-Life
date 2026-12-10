using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Defense Reduction", fileName = "DefenseReductionEffect")]
    public class DefenseReductionEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Range(1, 100)] public int Percent { get; private set; } = 15;
        [field: SerializeField, Min(1)] public int Duration { get; private set; } = 2;
        public override bool IsConfigured => base.IsConfigured && Percent > 0 && Percent <= 100 && Duration > 0;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.ApplyDefenseReduction(Percent, Duration);
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: защита -{Percent}% · {Duration} цикл.");
        }
    }
}
