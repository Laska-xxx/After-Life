using System;
using Features.Battle.Model;
using UnityEngine;

namespace Features.Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Ability", fileName = "AbilityConfig")]
    public class AbilityConfigSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public DamageFormulaSO DamageFormula { get; private set; }

        public int CalculateBaseDamage(BattleUnit user, BattleUnit target)
        {
            if (DamageFormula == null)
                throw new InvalidOperationException("Не назначена формула урона способности.");

            return DamageFormula.Calculate(user, target);
        }
    }
}
