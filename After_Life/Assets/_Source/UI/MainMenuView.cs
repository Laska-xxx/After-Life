using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "DevScene";

        private VisualElement _panel;
        private Button _start;
        private Button _quit;
        private Label _status;
        private bool _initialized;
        private bool _loading;

        private void Awake()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
        }

        private void Start()
        {
            _initialized = true;
            Connect();
        }

        private void OnEnable()
        {
            if (_initialized) Connect();
        }

        private void Connect()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            _panel = root.Q("main-menu-panel");
            _start = root.Q<Button>("start-button");
            _quit = root.Q<Button>("quit-button");
            _status = root.Q<Label>("menu-status");
            _start.clicked += OnStart;
            _quit.clicked += OnQuit;
            _status.text = string.Empty;
            _start.Focus();
        }

        private void OnDisable()
        {
            if (!_initialized) return;
            _start.clicked -= OnStart;
            _quit.clicked -= OnQuit;
        }

        private void OnStart() => StartGame().Forget();
        private void OnQuit() => Application.Quit();

        private async UniTask StartGame()
        {
            if (_loading) return;
            _loading = true;
            _panel.SetEnabled(false);
            _status.text = "Загрузка…";
            try
            {
                if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
                    throw new InvalidOperationException($"Сцена {gameSceneName} не добавлена в список сцен сборки.");
                await SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                if (this == null) return;
                _loading = false;
                _panel.SetEnabled(true);
                _status.text = "Не удалось начать игру. Попробуйте ещё раз.";
                _start.Focus();
                Debug.LogException(exception, this);
            }
        }
    }
}
