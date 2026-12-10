using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Lost Soul Behaviour", fileName = "LostSoulBehaviour")]
    public class LostSoulBehaviourSO : EnemyBehaviourSO
    {
        [field: SerializeField, Min(1)] public int SummonInterval { get; private set; } = 3;
        [field: SerializeField] public AbilityConfigSO SummonAbility { get; private set; }

        public override EnemyBehaviour CreateBehaviour()
        {
            return new LostSoulBehaviour(this);
        }
    }
}
