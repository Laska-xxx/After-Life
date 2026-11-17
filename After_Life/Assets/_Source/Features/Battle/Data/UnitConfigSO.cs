using Features.Battle.Model;
using UnityEngine;

namespace Features.Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Unit", fileName = "UnitConfig")]
    public class UnitConfigSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public Sprite Portrait { get; private set; }
        [field: SerializeField] public BattleTeam Team { get; private set; }
        [field: SerializeField, Min(1)] public int MaxHealth { get; private set; } = 1;
        [field: SerializeField, Min(0)] public int Defense { get; private set; }
        [field: SerializeField, Min(0)] public int Speed { get; private set; }

        public BattleUnit CreateUnit()
        {
            return new BattleUnit(Team, MaxHealth, Defense, Speed);
        }
    }
}
