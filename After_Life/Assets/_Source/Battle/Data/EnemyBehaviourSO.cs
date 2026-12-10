using System.Collections.Generic;
using UnityEngine;

namespace Battle.Data
{
    public abstract class EnemyBehaviourSO : ScriptableObject
    {
        public virtual bool CanJoinEncounter(IReadOnlyList<UnitConfigSO> enemies) => true;
        public abstract EnemyBehaviour CreateBehaviour(System.Random random, bool summoned = false);
    }
}
