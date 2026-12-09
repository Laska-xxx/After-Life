using System;
using Core;
using Dialogue;
using Dialogue.Data;
using Gameplay;
using UnityEngine;
using Zenject;

namespace NPC
{
    public class NpcInteraction : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueSO dialogue;
        [SerializeField] private string prompt = "Поговорить";

        private GameModeManager _gameModeManager;
        private DialogueController _dialogueController;
        private DialogueSO _startedDialogue;

        public event Action DialogueCompleted;

        public string Prompt => prompt;
        public bool CanInteract => isActiveAndEnabled && dialogue != null && _gameModeManager != null &&
            !_gameModeManager.IsTransitioning && _gameModeManager.Mode == GameMode.Exploration;

        [Inject]
        private void Init(GameModeManager gameModeManager, DialogueController dialogueController)
        {
            _gameModeManager = gameModeManager;
            _dialogueController = dialogueController;
        }

        private void OnDisable()
        {
            DisconnectDialogue();
        }

        public bool Interact()
        {
            if (!CanInteract || !_gameModeManager.TryStartDialogue(dialogue))
                return false;

            _startedDialogue = dialogue;
            _dialogueController.Completed += OnDialogueCompleted;
            return true;
        }

        private void OnDialogueCompleted(DialogueSO completedDialogue)
        {
            if (completedDialogue != _startedDialogue)
                return;

            DisconnectDialogue();
            DialogueCompleted?.Invoke();
        }

        private void DisconnectDialogue()
        {
            if (_dialogueController != null)
                _dialogueController.Completed -= OnDialogueCompleted;
            _startedDialogue = null;
        }
    }
}
