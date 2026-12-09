using Player;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public class InteractionPromptView : MonoBehaviour
    {
        private PlayerInteractor _interactor;
        private VisualElement _hint;
        private Label _prompt;
        private bool _initialized;
        private bool _connected;

        [Inject]
        private void Init(PlayerInteractor interactor)
        {
            _interactor = interactor;
        }

        private void Start()
        {
            _initialized = true;
            Connect();
        }

        private void OnEnable()
        {
            if (_initialized)
                Connect();
        }

        private void OnDisable()
        {
            if (!_connected)
                return;
            _interactor.Changed -= Render;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            _hint = root.Q("interaction-hint");
            _prompt = root.Q<Label>("interaction-prompt");
            _interactor.Changed += Render;
            _connected = true;
            Render();
        }

        private void Render()
        {
            _prompt.text = _interactor.Hint;
            _hint.style.display = string.IsNullOrEmpty(_interactor.Hint) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}
