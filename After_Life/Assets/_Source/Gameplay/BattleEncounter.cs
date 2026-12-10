using System.Collections.Generic;
using System.Linq;
using Battle;
using Battle.Data;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace Gameplay
{
    public class BattleEncounter : MonoBehaviour
    {
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public List<UnitConfigSO> Enemies { get; private set; } = new List<UnitConfigSO>();
        [field: SerializeField] public UnitConfigSO Boss { get; private set; }
        [field: SerializeField] public BattleTutorialSO Tutorial { get; private set; }

        private GameModeManager _gameModeManager;
        private bool _entering;
        private bool _completed;

        public bool IsCompleted => _completed;
        public bool IsTutorialCompleted { get; private set; }
        public bool IsConfigured => Enemies != null && Enemies.Count > 0 &&
            Enemies.All(unit => unit != null && unit.IsConfigured && unit.Team == BattleTeam.Enemies) &&
            Enemies.All(unit => unit.Behaviour == null || unit.Behaviour.CanJoinEncounter(Enemies)) &&
            (Boss == null || Enemies.Contains(Boss)) && (Tutorial == null || Tutorial.IsConfigured);
        public bool CanStartBattle => Application.isPlaying && isActiveAndEnabled && IsConfigured &&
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

        public void CompleteTutorial() => IsTutorialCompleted = true;
    }
}
