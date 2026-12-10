using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Lost Soul Behaviour", fileName = "LostSoulBehaviour")]
    public class LostSoulBehaviourSO : EnemyBehaviourSO
    {
        [field: SerializeField, Range(0f, 1f)] public float ConfusionChance { get; private set; } = 0.3f;
        [field: SerializeField, Range(0f, 1f)] public float WrongTargetChance { get; private set; } = 0.25f;
        [field: SerializeField, Min(1)] public int ConfusionDuration { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int SummonInterval { get; private set; } = 3;
        [field: SerializeField, Min(2)] public int MaxEnemies { get; private set; } = 4;

        public override EnemyBehaviour CreateBehaviour(System.Random random, bool summoned = false)
        {
            return new LostSoulBehaviour(this, random, !summoned);
        }
    }
}
