using Core;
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

        public string Prompt => prompt;
        public bool CanInteract => isActiveAndEnabled && dialogue != null && _gameModeManager != null &&
            !_gameModeManager.IsTransitioning && _gameModeManager.Mode == GameMode.Exploration;

        [Inject]
        private void Init(GameModeManager gameModeManager)
        {
            _gameModeManager = gameModeManager;
        }

        public bool Interact()
        {
            return CanInteract && _gameModeManager.TryStartDialogue(dialogue);
        }
    }
}
