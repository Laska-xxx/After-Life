using System.Collections.Generic;
using System.Linq;
using Battle;
using Cysharp.Threading.Tasks;
using Gameplay;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace UI
{
    [RequireComponent(typeof(UIDocument))]
    public class BattleHudView : MonoBehaviour
    {
        [SerializeField] private VisualTreeAsset heroCardTemplate;

        private BattleController _controller;
        private GameModeManager _gameModeManager;
        private BattleEncounter _encounter;
        private VisualElement _root;
        private readonly Dictionary<BattleUnit, VisualElement> _cards = new Dictionary<BattleUnit, VisualElement>();
        private readonly Dictionary<BattleUnit, Button> _targets = new Dictionary<BattleUnit, Button>();
        private BattleModel _displayedModel;
        private int _displayedCount;
        private Button _attack;
        private Button _cancel;
        private Button _continue;
        private bool _initialized;
        private bool _connected;

        [Inject]
        private void Init(BattleController controller, GameModeManager gameModeManager, BattleEncounter encounter)
        {
            _controller = controller;
            _gameModeManager = gameModeManager;
            _encounter = encounter;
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
            _attack.clicked -= OnAttack;
            _cancel.clicked -= OnCancel;
            _continue.clicked -= OnContinue;
            _connected = false;
        }

        private void Connect()
        {
            if (_connected)
                return;
            _root = GetComponent<UIDocument>().rootVisualElement;
            _attack = _root.Q<Button>("attack-button");
            _cancel = _root.Q<Button>("cancel-button");
            _continue = _root.Q<Button>("continue-button");
            _attack.clicked += OnAttack;
            _cancel.clicked += OnCancel;
            _continue.clicked += OnContinue;
            _controller.Changed += Render;
            _displayedModel = null;
            _connected = true;
            if (_controller.Model != null)
                Render();
        }

        private void OnAttack() => _controller.ChooseAttack();
        private void OnCancel() => _controller.CancelTargetSelection();
        private void OnContinue() => _gameModeManager.ReturnToExploration().Forget();

        private void BuildParticipants()
        {
            _cards.Clear();
            _targets.Clear();
            var team = _root.Q("team-container");
            var enemyTargets = _root.Q("enemy-targets");
            team.Clear();
            enemyTargets.Clear();

            foreach (var unit in _controller.Model.Units)
            {
                var config = _controller.GetConfig(unit);
                if (unit.Team == BattleTeam.Heroes)
                {
                    var card = heroCardTemplate.Instantiate();
                    card.Q<Label>("hero-name").text = config.DisplayName;
                    var portrait = card.Q<Image>("hero-icone");
                    portrait.style.backgroundImage = StyleKeyword.None;
                    portrait.sprite = config.Portrait;
                    var status = new Label { name = "hero-status" };
                    status.style.fontSize = 16;
                    status.style.color = new Color(0.95f, 0.78f, 0.4f);
                    card.Q("hero-stats").Add(status);
                    team.Add(card);
                    _cards.Add(unit, card);
                }
                else
                {
                    var target = unit;
                    var button = new Button(() => _controller.ChooseTarget(target));
                    enemyTargets.Add(button);
                    _targets.Add(unit, button);
                }
            }
            _displayedModel = _controller.Model;
            _displayedCount = _controller.Model.Units.Count;
        }

        private void Render()
        {
            if (_displayedModel != _controller.Model || _displayedCount != _controller.Model.Units.Count)
                BuildParticipants();

            foreach (var pair in _cards)
            {
                var unit = pair.Key;
                var card = pair.Value.Q("hero-card");
                var borderColor = unit == _controller.CurrentUnit ? new Color(0.88f, 0.75f, 0.45f) : Color.black;
                card.style.borderTopColor = borderColor;
                card.style.borderRightColor = borderColor;
                card.style.borderBottomColor = borderColor;
                card.style.borderLeftColor = borderColor;
                card.EnableInClassList("defeated-hero", !unit.IsAlive);
                SetHealth(pair.Value.Q<ProgressBar>("health-bar"), unit);
                var status = pair.Value.Q<Label>("hero-status");
                var statuses = new List<string>();
                var descriptions = new List<string>();
                if (unit.HasConfusion)
                {
                    statuses.Add($"Растерянность · {unit.ConfusionCycles} цикл.");
                    descriptions.Add($"Шанс {Mathf.RoundToInt(unit.WrongTargetChance * 100f)}% атаковать другую живую цель, включая себя и союзников.");
                }
                if (unit.HasDefenseReduction)
                {
                    statuses.Add($"Защита -{unit.DefenseReductionPercent}% · {unit.DefenseReductionCycles} цикл.");
                    descriptions.Add($"Защита: {unit.Defense} вместо {unit.BaseDefense}. Повторное ослабление обновляет длительность.");
                }
                status.text = string.Join("\n", statuses);
                status.style.display = statuses.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                status.tooltip = string.Join("\n", descriptions);
            }

            var boss = _controller.Model.Units.FirstOrDefault(unit => unit.Team == BattleTeam.Enemies &&
                _controller.GetConfig(unit) == _encounter.Boss);
            _root.Q("boss-info").style.display = boss != null ? DisplayStyle.Flex : DisplayStyle.None;
            _root.Q("enemy-title").style.display = boss == null ? DisplayStyle.Flex : DisplayStyle.None;
            _root.Q<Label>("enemy-title").text = string.IsNullOrWhiteSpace(_encounter.DisplayName) ? "Противники" : _encounter.DisplayName;
            if (boss != null)
            {
                _root.Q<Label>("boss-name").text = _controller.GetConfig(boss).DisplayName;
                SetHealth(_root.Q<ProgressBar>("boss-health-bar"), boss);
            }
            foreach (var pair in _targets)
            {
                var intent = _controller.GetIntent(pair.Key, _controller.Cycle);
                pair.Value.text = $"{_controller.GetUnitName(pair.Key)} · {pair.Key.CurrentHealth}/{pair.Key.MaxHealth}" +
                    (string.IsNullOrEmpty(intent) ? string.Empty : "\n" + intent);
                pair.Value.style.display = pair.Key.IsAlive ? DisplayStyle.Flex : DisplayStyle.None;
                pair.Value.SetEnabled(_controller.Phase == BattlePhase.ChoosingTarget && pair.Key.IsAlive);
            }

            var queue = _root.Q("turn-queue");
            queue.Clear();
            if (_controller.CurrentUnit != null)
            {
                AddTurn(queue, _controller.CurrentUnit, _controller.Cycle, true);
                foreach (var turn in _controller.GetUpcomingTurns(3))
                    AddTurn(queue, turn.Unit, turn.Cycle, false);
            }

            bool finished = _controller.Phase == BattlePhase.Finished;
            _attack.SetEnabled(_controller.Phase == BattlePhase.ChoosingAction);
            _cancel.style.display = _controller.Phase == BattlePhase.ChoosingTarget ? DisplayStyle.Flex : DisplayStyle.None;
            _continue.style.display = finished ? DisplayStyle.Flex : DisplayStyle.None;
            _continue.text = _controller.Model.EnemiesDefeated ? "Продолжить" : "В начало локации";
            string prompt = finished
                ? (_controller.Model.EnemiesDefeated ? "Победа!" : "Поражение")
                : $"Ход: {_controller.GetUnitName(_controller.CurrentUnit)} · Цикл {_controller.Cycle}";
            if (_controller.Phase == BattlePhase.ChoosingTarget)
                prompt += " · Выберите противника справа";
            _root.Q<Label>("battle-prompt").text = prompt;
            _root.Q<Label>("battle-log").text = string.Join("\n", _controller.Log);
        }

        private void AddTurn(VisualElement queue, BattleUnit unit, int cycle, bool current)
        {
            var intent = _controller.GetIntent(unit, cycle);
            var label = new Label($"{_controller.GetUnitName(unit)}\nЦикл {cycle}" +
                (string.IsNullOrEmpty(intent) ? string.Empty : "\n" + intent));
            label.AddToClassList("turn-entry");
            label.EnableInClassList("current-turn", current);
            queue.Add(label);
        }

        private static void SetHealth(ProgressBar bar, BattleUnit unit)
        {
            bar.lowValue = 0;
            bar.highValue = unit.MaxHealth;
            bar.SetValueWithoutNotify(unit.CurrentHealth);
            bar.title = $"HP {unit.CurrentHealth} / {unit.MaxHealth}";
        }
    }
}
