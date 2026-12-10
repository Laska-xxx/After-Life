using System.Collections.Generic;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Stat Buff", fileName = "StatBuffEffect")]
    public class StatBuffEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Min(0)] public int AttackPercent { get; private set; }
        [field: SerializeField, Min(0)] public int DefensePercent { get; private set; }
        [field: SerializeField, Min(1)] public int Duration { get; private set; } = 2;
        public override bool IsConfigured => base.IsConfigured && AttackPercent >= 0 && DefensePercent >= 0 &&
            (AttackPercent > 0 || DefensePercent > 0) && Duration > 0;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.ApplyStatBuff(this, AttackPercent, DefensePercent, Duration);
            var bonuses = new List<string>();
            if (AttackPercent > 0) bonuses.Add($"атака +{AttackPercent}%");
            if (DefensePercent > 0) bonuses.Add($"защита +{DefensePercent}%");
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: {string.Join(", ", bonuses)} · {Duration} цикл.");
        }
    }
}
