using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Bleeding", fileName = "BleedingEffect")]
    public class BleedingEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Min(1)] public int Stacks { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int AttackPercent { get; private set; } = 8;
        [field: SerializeField, Min(1)] public int Duration { get; private set; } = 2;
        [field: SerializeField] public bool CanCleanse { get; private set; } = true;
        public override bool IsConfigured => base.IsConfigured && Stacks > 0 && AttackPercent > 0 && Duration > 0;

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            target.ApplyBleeding(Stacks, (decimal)context.User.Attack * AttackPercent / 100, Duration, CanCleanse);
            context.Battle.AddLog($"{context.Battle.GetUnitName(target)}: кровотечение · {target.Bleeding.Count} стак.");
        }
    }
}
