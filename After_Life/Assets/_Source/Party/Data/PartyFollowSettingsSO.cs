using UnityEngine;

namespace Party.Data
{
    [CreateAssetMenu(menuName = "After Life/Exploration/Party Follow Settings", fileName = "PartyFollowSettings")]
    public class PartyFollowSettingsSO : ScriptableObject
    {
        [field: SerializeField, Min(0.5f)] public float DistanceBehind { get; private set; } = 2f;
        [field: SerializeField, Min(0.8f)] public float SlotSpacing { get; private set; } = 1.2f;
        [field: SerializeField, Min(1f)] public float FormationRotationSpeed { get; private set; } = 240f;
        [field: SerializeField, Min(0.05f)] public float RepathInterval { get; private set; } = 0.15f;
        [field: SerializeField, Min(0.1f)] public float SlotSampleDistance { get; private set; } = 1.25f;
        [field: SerializeField, Min(0.05f)] public float StoppingDistance { get; private set; } = 0.15f;
        [field: SerializeField, Min(0.1f)] public float Acceleration { get; private set; } = 12f;
        [field: SerializeField, Min(0.5f)] public float CatchUpDistance { get; private set; } = 3f;
        [field: SerializeField, Min(1f)] public float MaxSpeedMultiplier { get; private set; } = 1.6f;
        [field: SerializeField, Min(1f)] public float SpeedChangeRate { get; private set; } = 5f;
        [field: SerializeField, Min(1f)] public float TeleportThreshold { get; private set; } = 18f;
    }
}
