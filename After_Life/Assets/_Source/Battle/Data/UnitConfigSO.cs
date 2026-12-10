using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Unit", fileName = "UnitConfig")]
    public class UnitConfigSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public Sprite Portrait { get; private set; }
        [field: SerializeField] public GameObject VisualPrefab { get; private set; }
        [field: SerializeField] public BattleTeam Team { get; private set; }
        [field: SerializeField] public bool IsStructure { get; private set; }
        [field: SerializeField, Min(1)] public int MaxHealth { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int Defense { get; private set; }
        [field: SerializeField, Min(0)] public int Speed { get; private set; }
        [field: SerializeField, Min(0)] public int Attack { get; private set; }
        [field: SerializeField, Range(0, 100), Tooltip("Шанс критического попадания в процентах.")]
        public int CriticalChance { get; private set; } = 5;
        [field: SerializeField, Min(100), Tooltip("Урон крита в процентах от обычного: 150 = x1.5.")]
        public int CriticalDamagePercent { get; private set; } = 150;
        [field: SerializeField] public AbilityConfigSO BasicAttack { get; private set; }
        [field: SerializeField] public List<AbilityConfigSO> Skills { get; private set; } = new List<AbilityConfigSO>();
        [field: SerializeField] public EnemyBehaviourSO Behaviour { get; private set; }

        public bool IsConfigured => CriticalChance >= 0 && CriticalChance <= 100 && CriticalDamagePercent >= 100 &&
            (IsStructure || BasicAttack != null && BasicAttack.IsConfigured) && Skills != null &&
            Skills.All(skill => skill != null && skill.IsConfigured && skill != BasicAttack) && Skills.Distinct().Count() == Skills.Count &&
            (Behaviour == null || Behaviour.IsConfigured);

        public BattleUnit CreateUnit(bool summoned = false)
        {
            return new BattleUnit(Team, MaxHealth, Defense, Speed, Attack, summoned, IsStructure, CriticalChance, CriticalDamagePercent);
        }
    }
}
