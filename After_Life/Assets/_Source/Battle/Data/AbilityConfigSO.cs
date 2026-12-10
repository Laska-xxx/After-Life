using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Ability", fileName = "AbilityConfig")]
    public class AbilityConfigSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField, TextArea] public string Description { get; private set; }
        [field: SerializeField] public AbilityTarget Target { get; private set; }
        [field: SerializeField, Min(1)] public int MaxTargets { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int HitCount { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int CooldownCycles { get; private set; }
        [field: SerializeField, Min(0)] public int PreparationTurns { get; private set; }
        [field: SerializeField] public string PreparationText { get; private set; }
        [field: SerializeField, Min(0), Tooltip("0 — без ограничения использований за бой.")]
        public int MaxUsesPerBattle { get; private set; }
        [field: SerializeField] public bool AvailableToSummoned { get; private set; } = true;
        [field: SerializeField] public List<AbilityEffectSO> Effects { get; private set; } = new List<AbilityEffectSO>();

        public bool IsConfigured => Enum.IsDefined(typeof(AbilityTarget), Target) && MaxTargets > 0 && HitCount > 0 &&
            CooldownCycles >= 0 && PreparationTurns >= 0 && MaxUsesPerBattle >= 0 &&
            Effects != null && Effects.Count > 0 && Effects.All(effect => effect != null && effect.IsConfigured);
        public bool NeedsTargetSelection => Target == AbilityTarget.SingleEnemy || Target == AbilityTarget.SingleAlly ||
            Target == AbilityTarget.MultipleEnemies || Target == AbilityTarget.MultipleAllies;
        public bool IsMultipleTarget => Target == AbilityTarget.MultipleEnemies || Target == AbilityTarget.MultipleAllies;
    }
}
