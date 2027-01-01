using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Gameplay;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public class PauseMenuView : MonoBehaviour
    {
        private PauseController _controller;
        private VisualElement _root;
        private VisualElement _screen;
        private VisualElement _actions;
        private VisualElement _confirmation;
        private VisualElement _previousFocus;
        private Label _message;
        private Label _status;
        private Button _resume;
        private Button _mainMenu;
        private Button _quit;
        private Button _confirm;
        private Button _cancel;
        private readonly Dictionary<VisualElement, bool> _blockedRoots = new Dictionary<VisualElement, bool>();
        private bool _initialized;
        private bool _wasPaused;
        private bool _confirmationOpen;
        private bool _quitRequested;

        [Inject]
        private void Init(PauseController controller) => _controller = controller;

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
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _screen = _root.Q("pause-screen");
            _actions = _root.Q("pause-actions");
            _confirmation = _root.Q("confirmation-screen");
            _message = _root.Q<Label>("confirmation-message");
            _status = _root.Q<Label>("menu-status");
            _resume = _root.Q<Button>("resume-button");
            _mainMenu = _root.Q<Button>("main-menu-button");
            _quit = _root.Q<Button>("quit-button");
            _confirm = _root.Q<Button>("confirm-button");
            _cancel = _root.Q<Button>("cancel-button");
            _resume.clicked += OnResume;
            _mainMenu.clicked += OnMainMenu;
            _quit.clicked += OnQuit;
            _confirm.clicked += OnConfirm;
            _cancel.clicked += HideConfirmation;
            _root.RegisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            _controller.Changed += Render;
            _controller.PausePressed += OnPausePressed;
            Render();
        }

        private void OnDisable()
        {
            if (!_initialized) return;
            _resume.clicked -= OnResume;
            _mainMenu.clicked -= OnMainMenu;
            _quit.clicked -= OnQuit;
            _confirm.clicked -= OnConfirm;
            _cancel.clicked -= HideConfirmation;
            _root.UnregisterCallback<NavigationCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            _controller.Changed -= Render;
            _controller.PausePressed -= OnPausePressed;
            RestoreGameUI();
            _wasPaused = false;
            if (_controller.IsPaused && !_controller.IsLeaving) _controller.Resume().Forget();
        }

        private void OnPausePressed()
        {
            if (_controller.IsLeaving) return;
            if (_confirmationOpen) HideConfirmation();
            else if (_controller.IsPaused) OnResume();
            else _controller.TryPause();
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            if (!_controller.IsPaused) return;
            evt.StopImmediatePropagation();
            if (_controller.IsLeaving || _controller.PausePressedThisFrame) return;
            if (_confirmationOpen) HideConfirmation();
            else OnResume();
        }

        private void OnResume() => _controller.Resume().Forget();
        private void OnMainMenu() => ShowConfirmation(false);
        private void OnQuit() => ShowConfirmation(true);

        private void ShowConfirmation(bool quit)
        {
            if (_controller.IsLeaving) return;
            _quitRequested = quit;
            _confirmationOpen = true;
            _message.text = quit ? "Выйти из игры?\nПрогресс текущего прохождения будет сброшен." :
                "Вернуться в главное меню?\nПрогресс текущего прохождения будет сброшен.";
            _confirm.text = quit ? "Выйти" : "В главное меню";
            _confirmation.style.display = DisplayStyle.Flex;
            _actions.SetEnabled(false);
            _cancel.Focus();
        }

        private void HideConfirmation()
        {
            if (_controller.IsLeaving) return;
            _confirmationOpen = false;
            _confirmation.style.display = DisplayStyle.None;
            _actions.SetEnabled(true);
            (_quitRequested ? _quit : _mainMenu).Focus();
        }

        private void OnConfirm()
        {
            if (_controller.IsLeaving) return;
            if (_quitRequested) Application.Quit();
            else ReturnToMainMenu().Forget();
        }

        private async UniTask ReturnToMainMenu()
        {
            if (!await _controller.ReturnToMainMenu() && this != null)
            {
                HideConfirmation();
                _status.text = "Не удалось открыть главное меню. Попробуйте ещё раз.";
            }
        }

        private void Render()
        {
            bool paused = _controller.IsPaused;
            if (paused && !_wasPaused)
            {
                BlockGameUI();
                _confirmationOpen = false;
                _confirmation.style.display = DisplayStyle.None;
                _status.text = string.Empty;
            }
            _screen.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
            _actions.SetEnabled(!_controller.IsLeaving && !_confirmationOpen);
            _confirmation.SetEnabled(!_controller.IsLeaving);
            if (_controller.IsLeaving) _status.text = "Загрузка…";
            if (paused && !_wasPaused) _resume.Focus();
            if (!paused && _wasPaused) RestoreGameUI();
            _wasPaused = paused;
        }

        private void BlockGameUI()
        {
            foreach (var document in FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var root = document.rootVisualElement;
                if (root == null || root == _root) continue;
                var focus = root.panel?.focusController?.focusedElement as VisualElement;
                if (focus != null && root.Contains(focus)) _previousFocus = focus;
                _blockedRoots.Add(root, root.enabledSelf);
                root.SetEnabled(false);
            }
        }

        private void RestoreGameUI()
        {
            foreach (var pair in _blockedRoots) pair.Key.SetEnabled(pair.Value);
            _blockedRoots.Clear();
            if (_previousFocus?.panel != null && _previousFocus.enabledInHierarchy) _previousFocus.Focus();
            _previousFocus = null;
        }
    }
}
