using System;
using Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace Gameplay
{
    [DefaultExecutionOrder(-100)]
    public class PauseController : MonoBehaviour
    {
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private InputReader _inputReader;
        private GameModeManager _gameModeManager;
        private ActionMapType _previousMap;
        private float _previousTimeScale;
        private bool _previousAudioPause;
        private bool _resuming;

        public event Action Changed;
        public event Action PausePressed;
        public bool IsPaused => _inputReader != null && _inputReader.IsPaused;
        public bool IsLeaving { get; private set; }
        public bool PausePressedThisFrame => _inputReader?.GameInput != null && _inputReader.GameInput.Global.Pause.WasPressedThisFrame();

        [Inject]
        private void Init(InputReader inputReader, GameModeManager gameModeManager)
        {
            _inputReader = inputReader;
            _gameModeManager = gameModeManager;
        }

        private void Update()
        {
            if (!IsLeaving && !_resuming && PausePressedThisFrame)
                PausePressed?.Invoke();
        }

        public bool TryPause()
        {
            if (IsPaused || IsLeaving || _resuming || _gameModeManager.IsTransitioning) return false;
            _previousMap = _inputReader.CurrentActionMapType;
            _previousTimeScale = Time.timeScale;
            _previousAudioPause = AudioListener.pause;
            _inputReader.SetPaused(true);
            _inputReader.SwitchActionMapType(ActionMapType.UI);
            Time.timeScale = 0;
            AudioListener.pause = true;
            Changed?.Invoke();
            return true;
        }

        public async UniTask Resume()
        {
            if (!IsPaused || IsLeaving || _resuming) return;
            _resuming = true;
            try
            {
                // Клик по меню не должен становиться командой движения.
                await UniTask.NextFrame(this.GetCancellationTokenOnDestroy());
                Restore();
                Changed?.Invoke();
            }
            catch (OperationCanceledException) { }
            finally { _resuming = false; }
        }

        public async UniTask<bool> ReturnToMainMenu()
        {
            if (!IsPaused || IsLeaving || _resuming) return false;
            IsLeaving = true;
            Changed?.Invoke();
            try
            {
                if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
                    throw new InvalidOperationException($"Сцена {mainMenuSceneName} не добавлена в список сцен сборки.");
                Time.timeScale = 1;
                AudioListener.pause = false;
                await SceneManager.LoadSceneAsync(mainMenuSceneName, LoadSceneMode.Single);
                return true;
            }
            catch (Exception exception)
            {
                IsLeaving = false;
                Time.timeScale = 0;
                AudioListener.pause = true;
                Debug.LogException(exception, this);
                Changed?.Invoke();
                return false;
            }
        }

        private void Restore()
        {
            Time.timeScale = IsLeaving ? 1 : _previousTimeScale;
            AudioListener.pause = !IsLeaving && _previousAudioPause;
            _inputReader.SetPaused(false);
            _inputReader.SwitchActionMapType(_previousMap);
        }

        private void OnDestroy()
        {
            if (IsPaused) Restore();
        }
    }
}
