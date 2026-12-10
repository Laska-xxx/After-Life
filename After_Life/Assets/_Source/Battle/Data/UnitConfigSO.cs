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
        [field: SerializeField, Min(1)] public int MaxHealth { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int Defense { get; private set; }
        [field: SerializeField, Min(0)] public int Speed { get; private set; }
        [field: SerializeField, Min(0)] public int Attack { get; private set; }
        [field: SerializeField] public AbilityConfigSO BasicAttack { get; private set; }
        [field: SerializeField] public EnemyBehaviourSO Behaviour { get; private set; }

        public int GetBaseAttackDamage(BattleUnit attacker, BattleUnit target)
        {
            if (attacker == null)
                throw new System.ArgumentNullException(nameof(attacker));

            if (BasicAttack == null)
                throw new System.InvalidOperationException("Не назначена обычная атака.");

            return BasicAttack.CalculateBaseDamage(attacker, target);
        }

        public BattleUnit CreateUnit()
        {
            return new BattleUnit(Team, MaxHealth, Defense, Speed, Attack);
        }
    }
}
