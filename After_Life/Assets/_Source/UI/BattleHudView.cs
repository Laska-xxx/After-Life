using System.Collections.Generic;
using System.Linq;
using Battle;
using Battle.Data;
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
        private Button _skills;
        private Button _confirm;
        private bool _showSkills;
        private BattleUnit _lastUnit;
        private bool _initialized;
        private bool _connected;
        private VisualElement _tutorialHighlight;
        private int _tutorialStep = -1;
        private bool _waitingForTutorialHero;
        private Button _tutorialNext;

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
            _skills.clicked -= OnSkills;
            _confirm.clicked -= OnConfirm;
            _tutorialNext.clicked -= OnTutorialNext;
            _tutorialHighlight?.RemoveFromClassList("tutorial-highlight");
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
            _skills = _root.Q<Button>("ability-button");
            _confirm = _root.Q<Button>("confirm-targets-button");
            _tutorialNext = _root.Q<Button>("tutorial-next-button");
            _attack.clicked += OnAttack;
            _cancel.clicked += OnCancel;
            _continue.clicked += OnContinue;
            _skills.clicked += OnSkills;
            _confirm.clicked += OnConfirm;
            _tutorialNext.clicked += OnTutorialNext;
            _controller.Changed += Render;
            _displayedModel = null;
            _connected = true;
            if (_controller.Model != null)
                Render();
        }

        private void OnAttack() => _controller.ChooseAttack();
        private void OnCancel() => _controller.CancelTargetSelection();
        private void OnContinue() => _gameModeManager.ReturnToExploration().Forget();
        private void OnConfirm() => _controller.ConfirmTargets();
        private void OnTutorialNext() => _controller.ContinueTutorial();
        private void OnSkills()
        {
            if (_controller.Tutorial != null && !_controller.Tutorial.CanOpenSkills) return;
            _showSkills = !_showSkills;
            if (_showSkills && _controller.Tutorial != null) _controller.OpenTutorialSkills();
            else RenderSkills();
            if (_showSkills)
                _root.Q("skill-list").Children().OfType<Button>().FirstOrDefault(button => button.enabledSelf)?.Focus();
        }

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
                    card.Q("hero-card").RegisterCallback<ClickEvent>(_ => _controller.ChooseTarget(unit));
                    card.Q("hero-card").RegisterCallback<NavigationSubmitEvent>(evt =>
                    {
                        if (_controller.ChooseTarget(unit)) evt.StopPropagation();
                    });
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
            if (_lastUnit != _controller.CurrentUnit)
            {
                _showSkills = false;
                _lastUnit = _controller.CurrentUnit;
            }
            if (_displayedModel != _controller.Model || _displayedCount != _controller.Model.Units.Count)
                BuildParticipants();

            foreach (var pair in _cards)
            {
                var unit = pair.Key;
                var card = pair.Value.Q("hero-card");
                var borderColor = unit == _controller.CurrentUnit ? new Color(0.88f, 0.75f, 0.45f) : Color.black;
                if (_controller.CanTarget(unit)) borderColor = new Color(.4f, .8f, .5f);
                if (_controller.SelectedTargets.Contains(unit)) borderColor = new Color(.4f, .8f, 1f);
                card.focusable = _controller.CanTarget(unit);
                card.style.borderTopColor = borderColor;
                card.style.borderRightColor = borderColor;
                card.style.borderBottomColor = borderColor;
                card.style.borderLeftColor = borderColor;
                card.EnableInClassList("defeated-hero", !unit.IsAlive);
                card.EnableInClassList("captured-hero", unit.IsCaptured);
                SetHealth(pair.Value.Q<ProgressBar>("health-bar"), unit);
                var status = pair.Value.Q<Label>("hero-status");
                var statuses = GetStatuses(unit);
                status.text = string.Join("\n", statuses);
                status.style.display = statuses.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                status.tooltip = $"Атака: {unit.Attack}, защита: {unit.Defense}\n" + status.text;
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
                _root.Q<Label>("boss-intent").text = _controller.GetIntent(boss, _controller.Cycle);
            }
            foreach (var pair in _targets)
            {
                var intent = _controller.GetIntent(pair.Key, _controller.Cycle);
                pair.Value.text = $"{_controller.GetUnitName(pair.Key)} · {pair.Key.CurrentHealth}/{pair.Key.MaxHealth}" +
                    (pair.Key == boss || string.IsNullOrEmpty(intent) ? string.Empty : "\n" + intent);
                var statuses = GetStatuses(pair.Key);
                if (statuses.Count > 0) pair.Value.text += "\n" + string.Join("\n", statuses);
                pair.Value.style.display = pair.Key.IsAlive ? DisplayStyle.Flex : DisplayStyle.None;
                pair.Value.SetEnabled(_controller.CanTarget(pair.Key));
                pair.Value.EnableInClassList("selected-target", _controller.SelectedTargets.Contains(pair.Key));
            }

            var queue = _root.Q("turn-queue");
            queue.Clear();
            if (_controller.CurrentUnit != null)
            {
                AddTurn(queue, _controller.CurrentUnit, _controller.Cycle, true, _controller.CurrentTurnIsExtra);
                foreach (var turn in _controller.GetUpcomingTurns(3))
                    AddTurn(queue, turn.Unit, turn.Cycle, false, turn.IsExtra);
            }

            bool finished = _controller.Phase == BattlePhase.Finished;
            _attack.SetEnabled(_controller.Phase == BattlePhase.ChoosingAction &&
                _controller.CanUseAbility(_controller.CurrentUnit, _controller.GetConfig(_controller.CurrentUnit).BasicAttack) &&
                (_controller.Tutorial == null || _controller.Tutorial.CanChooseAbility(_controller.GetConfig(_controller.CurrentUnit).BasicAttack)));
            RenderSkills();
            _cancel.style.display = _controller.Phase == BattlePhase.ChoosingTarget ? DisplayStyle.Flex : DisplayStyle.None;
            bool multiple = _controller.Phase == BattlePhase.ChoosingTarget && _controller.SelectedAbility.Config.IsMultipleTarget;
            _confirm.style.display = multiple ? DisplayStyle.Flex : DisplayStyle.None;
            _confirm.SetEnabled(_controller.CanConfirmTargets);
            _continue.style.display = finished ? DisplayStyle.Flex : DisplayStyle.None;
            _continue.text = _controller.Model.EnemiesDefeated ? "Продолжить" : "В начало локации";
            string prompt = finished
                ? (_controller.Model.EnemiesDefeated ? "Победа!" : "Поражение")
                : $"Ход: {_controller.GetUnitName(_controller.CurrentUnit)} · Цикл {_controller.Cycle}";
            if (!finished && _controller.CurrentTurnIsExtra) prompt += " · Дополнительный ход";
            if (_controller.Phase == BattlePhase.ChoosingTarget)
            {
                bool allies = _controller.SelectedAbility.Config.Target == AbilityTarget.SingleAlly ||
                    _controller.SelectedAbility.Config.Target == AbilityTarget.MultipleAllies;
                prompt += allies ? " · Выберите союзника снизу" : " · Выберите противника справа";
                if (multiple) prompt += $" · {_controller.SelectedTargets.Count}/{_controller.SelectedAbility.Config.MaxTargets}";
            }
            _root.Q<Label>("battle-prompt").text = prompt;
            _root.Q<Label>("battle-log").text = string.Join("\n", _controller.Log);
            RenderTutorial();
        }

        private void RenderSkills()
        {
            var menu = _root.Q("skill-list");
            menu.Clear();
            var unit = _controller.CurrentUnit;
            bool canChoose = _controller.Phase == BattlePhase.ChoosingAction && unit != null;
            var skills = unit == null ? new List<AbilityState>() : _controller.GetAbilities(unit)
                .Where(state => state.Config != _controller.GetConfig(unit).BasicAttack && state.IsAllowed).ToList();
            _skills.SetEnabled(canChoose && skills.Count > 0 && (_controller.Tutorial == null || _controller.Tutorial.CanOpenSkills));
            menu.style.display = _showSkills && canChoose ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var state in skills)
            {
                var ability = state.Config;
                string text = ability.DisplayName;
                if (state.IsExhausted) text += " · использовано";
                else if (state.GetCooldownRemaining(_controller.Cycle) > 0)
                    text += $" · откат: {state.GetCooldownRemaining(_controller.Cycle)}";
                var button = new Button(() =>
                {
                    _showSkills = false;
                    _controller.ChooseAbility(ability);
                }) { text = text, tooltip = ability.Description,
                    name = _controller.Tutorial?.CurrentStep?.Ability == ability ? "tutorial-ability" : string.Empty };
                button.SetEnabled(canChoose && _controller.CanUseAbility(unit, ability) &&
                    (_controller.Tutorial == null || _controller.Tutorial.CanChooseAbility(ability)));
                menu.Add(button);
            }
        }

        private void RenderTutorial()
        {
            _tutorialHighlight?.RemoveFromClassList("tutorial-highlight");
            _tutorialHighlight = null;
            var tutorial = _controller.Tutorial;
            var panel = _root.Q("tutorial-panel");
            bool active = tutorial != null && tutorial.IsActive;
            panel.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            if (tutorial != null && tutorial.IsCompleted) _encounter.CompleteTutorial();
            if (!active)
            {
                if (_tutorialStep >= 0)
                {
                    _root.schedule.Execute(() =>
                    {
                        if (!_connected) return;
                        if (_controller.Phase == BattlePhase.Finished) _continue.Focus();
                        else if (_controller.Phase == BattlePhase.ChoosingAction) _attack.Focus();
                    }).StartingIn(1);
                }
                _tutorialStep = -1;
                return;
            }
            var step = tutorial.CurrentStep;
            bool waiting = tutorial.IsWaitingForHero;
            _root.Q<Label>("tutorial-progress").text = $"Обучение · {tutorial.StepIndex + 1}/{tutorial.StepCount}";
            _root.Q<Label>("tutorial-title").text = waiting ? "Ход другого героя" : step.Title;
            _root.Q<Label>("tutorial-text").text = waiting
                ? "Выбери действие текущего героя. Обучение продолжится, когда очередь снова дойдёт до мальчика."
                : step.Text;
            _tutorialNext.style.display = tutorial.CanContinue ? DisplayStyle.Flex : DisplayStyle.None;
            _tutorialNext.text = tutorial.StepIndex == tutorial.StepCount - 1 ? "В бой!" : "Далее";
            if (!waiting && !string.IsNullOrEmpty(step.HighlightElement))
            {
                _tutorialHighlight = _root.Q(step.HighlightElement);
                _tutorialHighlight?.AddToClassList("tutorial-highlight");
            }
            if (_tutorialStep != tutorial.StepIndex || _waitingForTutorialHero != waiting)
            {
                _tutorialStep = tutorial.StepIndex;
                _waitingForTutorialHero = waiting;
                VisualElement focus = waiting ? _attack : tutorial.CanContinue ? _tutorialNext :
                    step.Action == BattleTutorialAction.ChooseTarget ? _targets.Values.FirstOrDefault(button => button.enabledSelf) :
                    step.Action == BattleTutorialAction.UseAbility ? _root.Q<Button>("tutorial-ability") : _tutorialHighlight;
                int stepIndex = tutorial.StepIndex;
                _root.schedule.Execute(() =>
                {
                    if (_connected && tutorial.IsActive && tutorial.StepIndex == stepIndex &&
                        tutorial.IsWaitingForHero == waiting && focus?.panel != null)
                        focus.Focus();
                }).StartingIn(1);
            }
        }

        private void AddTurn(VisualElement queue, BattleUnit unit, int cycle, bool current, bool extra)
        {
            var intent = _controller.GetIntent(unit, cycle);
            var label = new Label($"{_controller.GetUnitName(unit)}\nЦикл {cycle}" + (extra ? " · доп. ход" : string.Empty) +
                (string.IsNullOrEmpty(intent) ? string.Empty : "\n" + intent));
            label.AddToClassList("turn-entry");
            label.EnableInClassList("current-turn", current);
            queue.Add(label);
        }

        private List<string> GetStatuses(BattleUnit unit)
        {
            var statuses = new List<string>();
            if (unit.IsCaptured) return new List<string> { "Под куполом · пропуск хода" };
            string mechanic = _controller.GetMechanicStatus(unit);
            if (!string.IsNullOrEmpty(mechanic) && !unit.IsStructure && !unit.IsOnBoat) statuses.Add(mechanic);
            if (unit.HasConfusion) statuses.Add($"Растерянность · {unit.ConfusionCycles} цикл.");
            if (unit.HasDefenseReduction) statuses.Add($"Защита -{unit.DefenseReductionPercent}% · {unit.DefenseReductionCycles} цикл.");
            if (unit.AttackBuffPercent > 0)
                statuses.Add($"Атака +{unit.AttackBuffPercent}% · {unit.StatBuffs.Where(buff => buff.AttackPercent == unit.AttackBuffPercent).Max(buff => buff.DisplayCycles)} цикл.");
            if (unit.DefenseBuffPercent > 0)
                statuses.Add($"Защита +{unit.DefenseBuffPercent}% · {unit.StatBuffs.Where(buff => buff.DefensePercent == unit.DefenseBuffPercent).Max(buff => buff.DisplayCycles)} цикл.");
            if (unit.HasBleeding) statuses.Add($"Кровотечение ×{unit.Bleeding.Count}");
            return statuses;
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
