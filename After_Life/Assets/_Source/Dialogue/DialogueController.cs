using System;
using System.Collections.Generic;
using Dialogue.Data;

namespace Dialogue
{
    public class DialogueController
    {
        private readonly Dictionary<string, int> _nodeIndices = new Dictionary<string, int>();
        private bool _busy;

        public event Action Changed;
        public event Action<DialogueSO> Completed;
        public DialogueSO CurrentDialogue { get; private set; }
        public DialogueNode CurrentNode { get; private set; }
        public int CurrentNodeIndex { get; private set; } = -1;
        public bool IsPlaying => CurrentDialogue != null;
        public bool IsLastNode => IsPlaying && GetNextIndex() >= CurrentDialogue.Nodes.Length;

        public bool StartDialogue(DialogueSO dialogue)
        {
            if (_busy || IsPlaying)
                return false;
            if (dialogue == null)
                throw new ArgumentNullException(nameof(dialogue));

            Validate(dialogue);
            _nodeIndices.Clear();
            for (int i = 0; i < dialogue.Nodes.Length; i++)
                _nodeIndices.Add(dialogue.Nodes[i].Id, i);

            CurrentDialogue = dialogue;
            CurrentNodeIndex = 0;
            CurrentNode = dialogue.Nodes[0];
            NotifyChanged();
            return true;
        }

        public bool Next()
        {
            if (_busy || !IsPlaying)
                return false;

            int nextIndex = GetNextIndex();
            if (nextIndex >= CurrentDialogue.Nodes.Length)
            {
                var completedDialogue = CurrentDialogue;
                CurrentDialogue = null;
                CurrentNode = null;
                CurrentNodeIndex = -1;
                _nodeIndices.Clear();
                NotifyChanged();
                Completed?.Invoke(completedDialogue);
                return true;
            }

            CurrentNodeIndex = nextIndex;
            CurrentNode = CurrentDialogue.Nodes[nextIndex];
            NotifyChanged();
            return true;
        }

        private int GetNextIndex()
        {
            if (string.IsNullOrWhiteSpace(CurrentNode.NextNodeId))
                return CurrentNodeIndex + 1;

            return _nodeIndices[CurrentNode.NextNodeId];
        }

        private void NotifyChanged()
        {
            _busy = true;
            try
            {
                Changed?.Invoke();
            }
            finally
            {
                _busy = false;
            }
        }

        private static void Validate(DialogueSO dialogue)
        {
            if (dialogue.Nodes == null || dialogue.Nodes.Length == 0)
                throw new ArgumentException("В диалоге должна быть хотя бы одна реплика.", nameof(dialogue));

            var ids = new HashSet<string>();
            for (int i = 0; i < dialogue.Nodes.Length; i++)
            {
                var node = dialogue.Nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.Id))
                    throw new ArgumentException($"У реплики {i + 1} не задан Id.", nameof(dialogue));
                if (!ids.Add(node.Id))
                    throw new ArgumentException($"Id реплики должен быть уникальным: {node.Id}.", nameof(dialogue));
            }

            foreach (var node in dialogue.Nodes)
            {
                if (!string.IsNullOrWhiteSpace(node.NextNodeId) && !ids.Contains(node.NextNodeId))
                    throw new ArgumentException($"Реплика {node.Id} ссылается на отсутствующую реплику {node.NextNodeId}.", nameof(dialogue));
            }
        }
    }
}
