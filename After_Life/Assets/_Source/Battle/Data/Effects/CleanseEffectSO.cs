using System;
using System.Collections.Generic;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Cleanse", fileName = "CleanseEffect")]
    public class CleanseEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Min(0), Tooltip("0 — снять все дебаффы.")]
        public int Count { get; private set; }
        public override bool IsConfigured => base.IsConfigured && Count >= 0;
        public override bool CanApply(AbilityContext context, BattleUnit target) => base.CanApply(context, target) &&
            (target.CanCleanseConfusion || target.CanCleanseDefenseReduction || target.CanCleanseBleeding);

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            var effects = new List<Action>();
            if (target.CanCleanseConfusion) effects.Add(target.ClearConfusion);
            if (target.CanCleanseDefenseReduction) effects.Add(target.ClearDefenseReduction);
            if (target.CanCleanseBleeding) effects.Add(() => target.ClearBleeding(true));
            int count = Count == 0 ? effects.Count : Math.Min(Count, effects.Count);
            for (int i = 0; i < count; i++)
            {
                int index = context.Random.Next(effects.Count);
                effects[index]();
                effects.RemoveAt(index);
            }
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: снято дебаффов — {count}");
        }
    }
}
