using UnityEngine;
using UnityEngine.Serialization;

namespace Dialogue.Data
{
    [CreateAssetMenu(menuName = "After Life/Dialogue/Speaker", fileName = "Speaker")]
    public class SpeakerSO : ScriptableObject
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField, FormerlySerializedAs("<Art>k__BackingField")]
        public Sprite CalmArt { get; private set; }
        [field: SerializeField] public Sprite HappyArt { get; private set; }
        [field: SerializeField] public Sprite AngryArt { get; private set; }

        public Sprite GetArt(DialogueEmotion emotion)
        {
            var art = emotion switch
            {
                DialogueEmotion.Happy => HappyArt,
                DialogueEmotion.Angry => AngryArt,
                _ => CalmArt
            };

            return art != null ? art : CalmArt;
        }
    }
}
