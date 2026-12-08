using Battle.Data;
using Cysharp.Threading.Tasks;
using Player;
using UnityEngine;
using Zenject;

namespace Gameplay
{
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public class BattleEncounter : MonoBehaviour
    {
        [field: SerializeField] public EncounterConfigSO Config { get; private set; }

        private GameModeManager _gameModeManager;
        private bool _entering;
        private bool _completed;

        public bool IsCompleted => _completed;

        [Inject]
        private void Init(GameModeManager gameModeManager)
        {
            _gameModeManager = gameModeManager;
        }

        private void Reset()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerMovement>() != null)
                StartBattle();
        }

        [ContextMenu("Start Battle")]
        public void StartBattle()
        {
            if (!Application.isPlaying || _entering || _completed || _gameModeManager.IsTransitioning ||
                _gameModeManager.Mode != GameMode.Exploration)
                return;

            EnterBattle().Forget();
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
