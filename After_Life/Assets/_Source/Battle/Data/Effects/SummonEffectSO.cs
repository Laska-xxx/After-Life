using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Effects/Summon", fileName = "SummonEffect")]
    public class SummonEffectSO : AbilityEffectSO
    {
        [field: SerializeField, Tooltip("Пустое поле — копия применившего способность юнита.")]
        public UnitConfigSO Unit { get; private set; }
        [field: SerializeField, Min(1)] public int MaxTeamSize { get; private set; } = 4;
        [field: SerializeField] public bool InheritCurrentHealth { get; private set; } = true;
        public override bool IsConfigured => base.IsConfigured && MaxTeamSize > 0;

        public override bool CanApply(AbilityContext context, BattleUnit target)
        {
            return target == context.User && context.Battle.CanSummon(context.User, Unit, MaxTeamSize);
        }

        public override void Apply(AbilityContext context, BattleUnit target)
        {
            context.Battle.TrySummon(context.User, Unit, MaxTeamSize, InheritCurrentHealth);
        }
    }
}
