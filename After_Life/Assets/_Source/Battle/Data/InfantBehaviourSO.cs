using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Infant Behaviour", fileName = "InfantBehaviour")]
    public class InfantBehaviourSO : EnemyBehaviourSO
    {
        [field: SerializeField, Range(1, 100)] public int DefenseReductionPercent { get; private set; } = 15;
        [field: SerializeField, Min(1)] public int DefenseReductionDuration { get; private set; } = 2;
        [field: SerializeField, Min(2)] public int RequiredLostSouls { get; private set; } = 2;

        public override bool CanJoinEncounter(IReadOnlyList<UnitConfigSO> enemies)
        {
            return enemies.Count(unit => unit != null && unit.Behaviour is LostSoulBehaviourSO) >= RequiredLostSouls;
        }

        public override EnemyBehaviour CreateBehaviour(System.Random random, bool summoned = false)
        {
            return new InfantBehaviour(this);
        }
    }
}
