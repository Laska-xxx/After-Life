using UnityEngine;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Encounter", fileName = "EncounterConfig")]
    public class EncounterConfigSO : ScriptableObject
    {
        [field: SerializeField] public UnitConfigSO[] Participants { get; private set; }
    }
}
