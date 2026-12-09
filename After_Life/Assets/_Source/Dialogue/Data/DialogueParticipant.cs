using System;
using UnityEngine;

namespace Dialogue.Data
{
    [Serializable]
    public class DialogueParticipant
    {
        [field: SerializeField] public SpeakerSO Speaker { get; private set; }
        [field: SerializeField] public DialogueEmotion Emotion { get; private set; }

        public Sprite GetArt() => Speaker != null ? Speaker.GetArt(Emotion) : null;
    }
}
