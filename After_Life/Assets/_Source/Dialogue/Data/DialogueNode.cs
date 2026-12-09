using System;
using UnityEngine;

namespace Dialogue.Data
{
    [Serializable]
    public class DialogueNode
    {
        [field: SerializeField] public string Id { get; private set; }
        [field: SerializeField] public SpeakerSO Speaker { get; private set; }
        [field: SerializeField, TextArea(3, 8)] public string Text { get; private set; }
        [field: SerializeField, Tooltip("Участники отображаются слева направо. Для каждого выбери эмоцию на этой реплике.")]
        public DialogueParticipant[] Participants { get; private set; } = Array.Empty<DialogueParticipant>();
        [field: SerializeField, Tooltip("Оставь пустым для следующей реплики по порядку. У последней реплики это завершает диалог.")]
        public string NextNodeId { get; private set; }
    }
}
