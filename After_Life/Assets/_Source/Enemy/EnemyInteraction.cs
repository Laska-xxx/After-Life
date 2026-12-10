using Core;
using Gameplay;
using UnityEngine;

namespace Enemy
{
    [RequireComponent(typeof(BattleEncounter))]
    public class EnemyInteraction : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Начать бой";

        private BattleEncounter _encounter;

        public string Prompt => prompt;
        public bool CanInteract => isActiveAndEnabled && _encounter != null && _encounter.CanStartBattle;

        private void Awake()
        {
            _encounter = GetComponent<BattleEncounter>();
        }

        public bool Interact()
        {
            return CanInteract && _encounter.TryStartBattle();
        }
    }
}
