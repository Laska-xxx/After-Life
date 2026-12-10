using UnityEngine;
using UnityEngine.Serialization;

namespace Battle.Data
{
    [CreateAssetMenu(menuName = "After Life/Battle/Encounter", fileName = "EncounterConfig")]
    public class EncounterConfigSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField, FormerlySerializedAs("<Participants>k__BackingField")]
        public UnitConfigSO[] Enemies { get; private set; }
        [field: SerializeField] public UnitConfigSO Boss { get; private set; }
    }
}
