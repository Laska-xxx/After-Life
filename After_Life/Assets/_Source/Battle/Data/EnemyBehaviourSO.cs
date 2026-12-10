using UnityEngine;

namespace Battle.Data
{
    public abstract class EnemyBehaviourSO : ScriptableObject
    {
        public abstract EnemyBehaviour CreateBehaviour(System.Random random, bool summoned = false);
    }
}
