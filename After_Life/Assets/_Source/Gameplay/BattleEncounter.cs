using Battle.Data;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace Gameplay
{
    public class BattleEncounter : MonoBehaviour
    {
        [field: SerializeField] public EncounterConfigSO Config { get; private set; }

        private GameModeManager _gameModeManager;
        private bool _entering;
        private bool _completed;

        public bool IsCompleted => _completed;
        public bool CanStartBattle => Application.isPlaying && isActiveAndEnabled && Config != null &&
            !_entering && !_completed && _gameModeManager != null && !_gameModeManager.IsTransitioning &&
            _gameModeManager.Mode == GameMode.Exploration;

        [Inject]
        private void Init(GameModeManager gameModeManager)
        {
            _gameModeManager = gameModeManager;
        }

        [ContextMenu("Start Battle")]
        public void StartBattle()
        {
            TryStartBattle();
        }

        public bool TryStartBattle()
        {
            if (!CanStartBattle)
                return false;
            EnterBattle().Forget();
            return true;
        }

        private async UniTask EnterBattle()
        {
            _entering = true;
            if (!await _gameModeManager.EnterBattle(this))
                _entering = false;
        }

        public void Complete()
        {
            _completed = true;
            gameObject.SetActive(false);
        }

        public void ResetEncounter()
        {
            _entering = false;
        }
    }
}
