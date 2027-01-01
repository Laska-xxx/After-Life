using System;
using System.Linq;
using Battle;
using Core;
using Cysharp.Threading.Tasks;
using Dialogue;
using Dialogue.Data;
using Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace Gameplay
{
    public class GameModeManager : MonoBehaviour
    {
        [SerializeField] private string battleSceneName = "BattleScene";
        [SerializeField] private GameObject[] explorationObjects;
        [SerializeField] private PlayerMovement player;
        [SerializeField] private Transform locationStart;

        private InputReader _inputReader;
        private ZenjectSceneLoader _sceneLoader;
        private DialogueController _dialogueController;
        private DialogueSO _activeDialogue;
        private BattleEncounter _encounter;
        private BattleController _battleController;
        private Scene _battleScene;
        private bool[] _explorationStates;
        private bool _movementEnabled;

        public GameMode Mode { get; private set; } = GameMode.Exploration;
        public bool IsTransitioning { get; private set; }
        public bool IsPaused => _inputReader.IsPaused;

        [Inject]
        private void Init(InputReader inputReader, ZenjectSceneLoader sceneLoader, DialogueController dialogueController)
        {
            _inputReader = inputReader;
            _sceneLoader = sceneLoader;
            _dialogueController = dialogueController;
        }

        private void OnDestroy()
        {
            if (_dialogueController != null)
                _dialogueController.Completed -= OnDialogueCompleted;
        }

        public bool TryStartDialogue(DialogueSO dialogue)
        {
            if (IsPaused || IsTransitioning || Mode != GameMode.Exploration || dialogue == null || _dialogueController.IsPlaying ||
                _inputReader.CurrentActionMapType != ActionMapType.Player)
                return false;

            IsTransitioning = true;
            _activeDialogue = dialogue;
            _movementEnabled = player.enabled;
            player.enabled = false;
            _inputReader.SwitchActionMapType(ActionMapType.UI);
            Mode = GameMode.Dialogue;
            _dialogueController.Completed += OnDialogueCompleted;

            try
            {
                if (_dialogueController.StartDialogue(dialogue))
                    return true;

                RestoreDialogueControl();
                return false;
            }
            catch (Exception exception)
            {
                RestoreDialogueControl();
                Debug.LogException(exception, this);
                return false;
            }
            finally
            {
                IsTransitioning = false;
            }
        }

        private void OnDialogueCompleted(DialogueSO dialogue)
        {
            if (Mode != GameMode.Dialogue || dialogue != _activeDialogue)
                return;

            _dialogueController.Completed -= OnDialogueCompleted;
            IsTransitioning = true;
            ResumeAfterDialogue().Forget();
        }

        private async UniTask ResumeAfterDialogue()
        {
            try
            {
                // Нажатие, закрывшее окно, не должно становиться командой движения.
                await UniTask.NextFrame(this.GetCancellationTokenOnDestroy());
                RestoreDialogueControl();
            }
            catch (OperationCanceledException) { }
            finally
            {
                IsTransitioning = false;
            }
        }

        private void RestoreDialogueControl()
        {
            _dialogueController.Completed -= OnDialogueCompleted;
            _activeDialogue = null;
            player.enabled = _movementEnabled;
            _inputReader.SwitchActionMapType(ActionMapType.Player);
            Mode = GameMode.Exploration;
        }

        public async UniTask<bool> EnterBattle(BattleEncounter encounter)
        {
            if (IsPaused || IsTransitioning || Mode != GameMode.Exploration || encounter == null || !encounter.IsConfigured || encounter.IsCompleted)
                return false;

            if (!Application.CanStreamedLevelBeLoaded(battleSceneName))
            {
                Debug.LogError($"Сцена {battleSceneName} не добавлена в список сцен сборки.", this);
                return false;
            }

            IsTransitioning = true;
            _encounter = encounter;
            _explorationStates = explorationObjects.Select(item => item.activeSelf).ToArray();
            _movementEnabled = player.enabled;
            player.enabled = false;
            _inputReader.SwitchActionMapType(ActionMapType.UI);

            try
            {
                foreach (var item in explorationObjects)
                    item.SetActive(false);

                await _sceneLoader.LoadSceneAsync(battleSceneName, LoadSceneMode.Additive,
                    container => container.Bind<BattleEncounter>().FromInstance(encounter).AsSingle(), LoadSceneRelationship.Child);

                _battleScene = SceneManager.GetSceneByName(battleSceneName);
                var context = _battleScene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<SceneContext>(true)).Single();
                _battleController = context.Container.Resolve<BattleController>();

                SceneManager.SetActiveScene(_battleScene);
                Mode = GameMode.Battle;
                _battleController.StartBattle();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                _battleScene = SceneManager.GetSceneByName(battleSceneName);
                if (_battleScene.IsValid() && _battleScene.isLoaded)
                    await SceneManager.UnloadSceneAsync(_battleScene);

                _encounter.ResetEncounter();
                RestoreExploration(false);
                _battleController = null;
                _encounter = null;
                return false;
            }
            finally
            {
                IsTransitioning = false;
            }
        }

        public async UniTask<bool> ReturnToExploration()
        {
            if (IsPaused || IsTransitioning || Mode != GameMode.Battle || _battleController.Phase != BattlePhase.Finished)
                return false;

            IsTransitioning = true;
            bool victory = _battleController.Model.EnemiesDefeated;
            try
            {
                await SceneManager.UnloadSceneAsync(_battleScene);

                if (victory)
                    _encounter.Complete();
                else
                    _encounter.ResetEncounter();

                RestoreExploration(!victory);
                _battleController = null;
                _encounter = null;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                return false;
            }
            finally
            {
                IsTransitioning = false;
            }
        }

        private void RestoreExploration(bool returnToStart)
        {
            SceneManager.SetActiveScene(gameObject.scene);
            for (int i = 0; i < explorationObjects.Length; i++)
                explorationObjects[i].SetActive(_explorationStates[i]);

            if (returnToStart)
            {
                var previousPosition = player.transform.position;
                if (player.TeleportTo(locationStart.position, locationStart.rotation))
                {
                    var delta = player.transform.position - previousPosition;
                    foreach (var target in player.GetComponentsInChildren<Transform>())
                        CinemachineCore.OnTargetObjectWarped(target, delta);
                }
                else
                {
                    Debug.LogError("Стартовая точка локации находится вне NavMesh.", locationStart);
                }
            }

            player.enabled = _movementEnabled;
            _inputReader.SwitchActionMapType(ActionMapType.Player);
            Mode = GameMode.Exploration;
        }
    }
}
