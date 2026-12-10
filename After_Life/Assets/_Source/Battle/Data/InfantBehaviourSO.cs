using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Infant Behaviour", fileName = "InfantBehaviour")]
    public class InfantBehaviourSO : EnemyBehaviourSO
    {
        [field: SerializeField, Min(2)] public int RequiredLostSouls { get; private set; } = 2;

        public override bool CanJoinEncounter(IReadOnlyList<UnitConfigSO> enemies)
        {
            return enemies.Count(unit => unit != null && unit.Behaviour is LostSoulBehaviourSO) >= RequiredLostSouls;
        }

        public override EnemyBehaviour CreateBehaviour()
        {
            return new EnemyBehaviour();
        }
    }
}
