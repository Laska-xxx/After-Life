using System.Collections.Generic;
using UnityEngine;

namespace Battle.Data
{
    public abstract class EnemyBehaviourSO : ScriptableObject
    {
        public virtual bool IsConfigured => true;
        public virtual bool CanJoinEncounter(IReadOnlyList<UnitConfigSO> enemies) => true;
        public abstract EnemyBehaviour CreateBehaviour();
    }
}
