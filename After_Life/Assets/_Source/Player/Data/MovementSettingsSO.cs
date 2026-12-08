using UnityEngine;

namespace Player.Data
{
    [CreateAssetMenu(menuName = "After Life/Exploration/Movement Settings", fileName = "MovementSettings")]
    public class MovementSettingsSO : ScriptableObject
    {
        [field: SerializeField, Min(0.1f)] public float BaseSpeed { get; private set; } = 4f;
        [field: SerializeField, Range(0f, 0.95f)] public float StickDeadzone { get; private set; } = 0.2f;
        [field: SerializeField, Min(0f)] public float RotationSpeed { get; private set; } = 540f;
        [field: SerializeField] public LayerMask GroundMask { get; private set; }
        [field: SerializeField, Min(0f)] public float StoppingDistance { get; private set; } = 0.1f;
        [field: SerializeField, Min(0.01f)] public float TargetSampleDistance { get; private set; } = 0.5f;
    }
}
