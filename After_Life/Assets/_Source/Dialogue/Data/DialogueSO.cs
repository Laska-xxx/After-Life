using System;
using UnityEngine;

namespace Dialogue.Data
{
    [CreateAssetMenu(menuName = "After Life/Dialogue/Dialogue", fileName = "Dialogue")]
    public class DialogueSO : ScriptableObject
    {
        [field: SerializeField] public Sprite Background { get; private set; }
        [field: SerializeField] public DialogueNode[] Nodes { get; private set; } = Array.Empty<DialogueNode>();
    }
}
