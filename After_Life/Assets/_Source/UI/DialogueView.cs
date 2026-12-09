using Dialogue;
using Dialogue.Data;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public class DialogueView : MonoBehaviour
    {
        private DialogueController _controller;
        private VisualElement _screen;
        private VisualElement _background;
        private VisualElement _participants;
        private Label _speakerName;
        private Label _text;
        private ScrollView _textScroll;
        private Button _next;
        private bool _initialized;
        private bool _connected;
        private int _lastNextFrame = -1;

        [Inject]
        private void Init(DialogueController controller)
        {
            _controller = controller;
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

            _controller.Changed -= Render;
            _next.clicked -= OnNext;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;

            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            _screen = root.Q("dialogue-screen");
            _background = root.Q("dialogue-background");
            _participants = root.Q("dialogue-participants");
            _speakerName = root.Q<Label>("speaker-name");
            _text = root.Q<Label>("dialogue-text");
            _textScroll = root.Q<ScrollView>("dialogue-text-scroll");
            _next = root.Q<Button>("next-button");
            _next.clicked += OnNext;
            _controller.Changed += Render;
            _connected = true;
            Render();
        }

        private void OnNext()
        {
            if (_lastNextFrame == Time.frameCount)
                return;

            _lastNextFrame = Time.frameCount;
            _controller.Next();
        }

        private void Render()
        {
            _screen.style.display = _controller.IsPlaying ? DisplayStyle.Flex : DisplayStyle.None;
            if (!_controller.IsPlaying)
            {
                _participants.Clear();
                _speakerName.text = string.Empty;
                _text.text = string.Empty;
                _background.style.backgroundImage = StyleKeyword.None;
                _next.Blur();
                return;
            }

            var dialogue = _controller.CurrentDialogue;
            var node = _controller.CurrentNode;
            var background = dialogue.Background;
            _background.style.backgroundImage = background != null
                ? new StyleBackground(background)
                : new StyleBackground(StyleKeyword.None);
            _speakerName.text = node.Speaker != null ? node.Speaker.DisplayName : string.Empty;
            _speakerName.style.display = node.Speaker != null ? DisplayStyle.Flex : DisplayStyle.None;
            _text.text = node.Text ?? string.Empty;
            _textScroll.scrollOffset = Vector2.zero;
            _next.text = _controller.IsLastNode ? "Завершить" : "Далее";
            RenderParticipants(node);
            _next.Focus();
        }

        private void RenderParticipants(DialogueNode node)
        {
            _participants.Clear();
            if (node.Participants == null)
                return;

            foreach (var participant in node.Participants)
            {
                if (participant == null)
                    continue;

                var art = participant.GetArt();
                if (art == null)
                    continue;

                var image = new Image { sprite = art, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                image.AddToClassList("dialogue-portrait");
                image.EnableInClassList("inactive-speaker", node.Speaker != null && participant.Speaker != node.Speaker);
                _participants.Add(image);
            }
        }
    }
}
