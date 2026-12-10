using UnityEngine;

namespace Battle.Data
{
    public abstract class AbilityEffectSO : ScriptableObject
    {
        [field: SerializeField, Range(0f, 1f)] public float Chance { get; private set; } = 1f;
        [field: SerializeField] public EffectTarget Target { get; private set; }

        public virtual bool IsConfigured => Chance >= 0f && Chance <= 1f;
        public virtual bool CanApply(AbilityContext context, BattleUnit target) => target.IsTargetable && !target.IsStructure;
        public abstract void Apply(AbilityContext context, BattleUnit target);
    }
}
