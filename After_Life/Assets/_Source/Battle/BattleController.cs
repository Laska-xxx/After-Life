using System;
using System.Collections.Generic;
using System.Linq;
using Battle.Data;

namespace Battle
{
    public class BattleController
    {
        private readonly UnitConfigSO[] _configs;
        private readonly Dictionary<BattleUnit, UnitConfigSO> _unitConfigs = new Dictionary<BattleUnit, UnitConfigSO>();
        private readonly Dictionary<BattleUnit, EnemyBehaviour> _behaviours = new Dictionary<BattleUnit, EnemyBehaviour>();
        private readonly Dictionary<BattleUnit, List<AbilityState>> _abilities = new Dictionary<BattleUnit, List<AbilityState>>();
        private readonly Dictionary<BattleUnit, int> _unitNumbers = new Dictionary<BattleUnit, int>();
        private readonly Dictionary<UnitConfigSO, int> _configCounts = new Dictionary<UnitConfigSO, int>();
        private readonly List<BattleUnit> _selectedTargets = new List<BattleUnit>();
        private readonly AbilityExecutor _executor;
        private readonly DamageCalculator _damageCalculator;
        private readonly Random _random;
        private readonly List<string> _log = new List<string>();
        private TurnQueue _queue;
        private bool _busy;

        public event Action Changed;
        public BattleModel Model { get; private set; }
        public BattleUnit CurrentUnit { get; private set; }
        public AbilityState SelectedAbility { get; private set; }
        public BattlePhase Phase { get; private set; }
        public int Cycle => _queue?.Cycle ?? 0;
        public IReadOnlyList<string> Log => _log.AsReadOnly();
        public IReadOnlyList<BattleUnit> SelectedTargets => _selectedTargets.AsReadOnly();
        public bool CanConfirmTargets => Phase == BattlePhase.ChoosingTarget && SelectedAbility != null &&
            SelectedAbility.Config.IsMultipleTarget && _executor.CanExecute(this, SelectedAbility, _selectedTargets);

        public BattleController(IEnumerable<UnitConfigSO> configs, DamageCalculator damageCalculator, Random random)
        {
            if (configs == null)
                throw new ArgumentNullException(nameof(configs));
            _configs = configs.ToArray();
            if (_configs.Any(config => config == null || !config.IsConfigured))
                throw new ArgumentException("У каждого участника должны быть настроены атака и способности.", nameof(configs));
            if (!_configs.Any(config => config.Team == BattleTeam.Heroes) ||
                !_configs.Any(config => config.Team == BattleTeam.Enemies))
                throw new ArgumentException("Для боя нужны обе команды.", nameof(configs));
            var enemies = _configs.Where(config => config.Team == BattleTeam.Enemies).ToArray();
            if (enemies.Any(config => config.Behaviour != null && !config.Behaviour.CanJoinEncounter(enemies)))
                throw new ArgumentException("Состав противников не соответствует условиям их появления.", nameof(configs));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _damageCalculator = damageCalculator ?? throw new ArgumentNullException(nameof(damageCalculator));
            _executor = new AbilityExecutor(damageCalculator, _random);
        }

        public UnitConfigSO GetConfig(BattleUnit unit) => _unitConfigs[unit];
        public IReadOnlyList<AbilityState> GetAbilities(BattleUnit unit) => _abilities[unit].AsReadOnly();
        public AbilityState GetAbility(BattleUnit unit, AbilityConfigSO ability) =>
            unit != null && ability != null && _abilities.TryGetValue(unit, out var abilities)
                ? abilities.FirstOrDefault(state => state.Config == ability) : null;

        public bool CanUseAbility(BattleUnit unit, AbilityConfigSO ability)
        {
            var state = GetAbility(unit, ability);
            return state != null && _executor.CanUse(this, state);
        }

        public string GetUnitName(BattleUnit unit)
        {
            var config = GetConfig(unit);
            return _configCounts[config] > 1 ? $"{config.DisplayName} {_unitNumbers[unit]}" : config.DisplayName;
        }

        public string GetIntent(BattleUnit unit, int cycle)
        {
            var preparing = _abilities[unit].FirstOrDefault(state => state.IsPreparing);
            if (preparing != null) return _executor.GetPreparationIntent(preparing);
            return _behaviours.TryGetValue(unit, out var behaviour) ? behaviour.GetIntent(this, unit, cycle) : string.Empty;
        }

        public IReadOnlyList<BattleUnit> GetUpcoming(int count) => _queue.GetUpcoming(count);
        public IReadOnlyList<BattleTurn> GetUpcomingTurns(int count) => _queue.GetUpcomingTurns(count);

        public void StartBattle()
        {
            if (_busy) return;
            var units = _configs.Select(config => config.CreateUnit()).ToArray();
            var model = new BattleModel(units);
            _busy = true;
            try
            {
                _unitConfigs.Clear();
                _behaviours.Clear();
                _abilities.Clear();
                _unitNumbers.Clear();
                _configCounts.Clear();
                Model = model;
                for (int i = 0; i < units.Length; i++)
                    RegisterUnit(units[i], _configs[i]);
                _queue = new TurnQueue(units);
                _log.Clear();
                ClearSelection();
                Phase = BattlePhase.Executing;
                AdvanceTurn();
                Changed?.Invoke();
            }
            finally { _busy = false; }
        }

        public bool ChooseAttack() => CurrentUnit != null && ChooseAbility(GetConfig(CurrentUnit).BasicAttack);

        public bool ChooseAbility(AbilityConfigSO ability)
        {
            if (_busy || Phase != BattlePhase.ChoosingAction || CurrentUnit.Team != BattleTeam.Heroes ||
                !CanUseAbility(CurrentUnit, ability))
                return false;
            SelectedAbility = GetAbility(CurrentUnit, ability);
            _selectedTargets.Clear();
            if (ability.NeedsTargetSelection)
            {
                Phase = BattlePhase.ChoosingTarget;
                NotifyChanged();
                return true;
            }
            return PerformSelectedAction();
        }

        public void CancelTargetSelection()
        {
            if (_busy || Phase != BattlePhase.ChoosingTarget) return;
            ClearSelection();
            Phase = BattlePhase.ChoosingAction;
            NotifyChanged();
        }

        public bool CanTarget(BattleUnit target)
        {
            if (Phase != BattlePhase.ChoosingTarget || SelectedAbility == null || target == null ||
                !_executor.GetValidTargets(Model, CurrentUnit, SelectedAbility.Config).Contains(target))
                return false;
            return !SelectedAbility.Config.IsMultipleTarget || _selectedTargets.Contains(target) ||
                _selectedTargets.Count < SelectedAbility.Config.MaxTargets;
        }

        public bool ChooseTarget(BattleUnit target)
        {
            if (_busy || !CanTarget(target)) return false;
            if (SelectedAbility.Config.IsMultipleTarget)
            {
                if (!_selectedTargets.Remove(target)) _selectedTargets.Add(target);
                NotifyChanged();
                return true;
            }
            _selectedTargets.Clear();
            _selectedTargets.Add(target);
            return PerformSelectedAction();
        }

        public bool ConfirmTargets() => !_busy && CanConfirmTargets && PerformSelectedAction();

        private bool PerformSelectedAction()
        {
            var previousPhase = Phase;
            _busy = true;
            try
            {
                Phase = BattlePhase.Executing;
                var result = _executor.TryExecute(this, SelectedAbility, _selectedTargets);
                if (result == AbilityExecutionResult.Unavailable)
                {
                    Phase = previousPhase;
                    return false;
                }
                ClearSelection();
                CompleteTurn(CurrentUnit);
                AdvanceTurn();
                Changed?.Invoke();
                return true;
            }
            finally { _busy = false; }
        }

        private void AdvanceTurn()
        {
            while (!Model.IsFinished && _queue.TryGetNext(out var unit))
            {
                CurrentUnit = unit;
                unit.BeginTurn();
                ApplyBleeding(unit);
                if (!unit.IsAlive)
                {
                    unit.CompleteTurn();
                    continue;
                }
                var preparing = _abilities[unit].FirstOrDefault(state => state.IsPreparing);
                if (preparing != null)
                {
                    _executor.ContinuePreparation(this, preparing);
                    CompleteTurn(unit);
                    continue;
                }
                if (unit.Team == BattleTeam.Heroes)
                {
                    Phase = BattlePhase.ChoosingAction;
                    return;
                }
                var ability = _behaviours[unit].ChooseAbility(this, unit, Cycle);
                if (!CanUseAbility(unit, ability)) ability = GetConfig(unit).BasicAttack;
                TryUseAbility(unit, ability, ChooseEnemyTargets(unit, ability));
                CompleteTurn(unit);
            }
            CurrentUnit = null;
            ClearSelection();
            Phase = BattlePhase.Finished;
        }

        private IReadOnlyList<BattleUnit> ChooseEnemyTargets(BattleUnit unit, AbilityConfigSO ability)
        {
            if (!ability.NeedsTargetSelection) return Array.Empty<BattleUnit>();
            var candidates = _executor.GetValidTargets(Model, unit, ability).ToList();
            var targets = new List<BattleUnit>();
            int count = ability.IsMultipleTarget ? Math.Min(ability.MaxTargets, candidates.Count) : Math.Min(1, candidates.Count);
            for (int i = 0; i < count; i++)
            {
                int index = _random.Next(candidates.Count);
                targets.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            return targets;
        }

        private void CompleteTurn(BattleUnit unit)
        {
            if (!Model.IsFinished && unit.IsAlive && _behaviours.TryGetValue(unit, out var behaviour))
                behaviour.AfterAction(this, unit, Cycle);
            unit.CompleteTurn();
        }

        private void ApplyBleeding(BattleUnit unit)
        {
            if (!unit.HasBleeding) return;
            int damage = _damageCalculator.Calculate(unit.TickBleeding(), unit.Defense);
            unit.TakeDamage(damage);
            AddLog($"{GetUnitName(unit)}: кровотечение — {damage} урона");
        }

        internal bool TryUseAbility(BattleUnit unit, AbilityConfigSO ability, IReadOnlyList<BattleUnit> targets = null)
        {
            var state = GetAbility(unit, ability);
            return state != null && _executor.TryExecute(this, state, targets ?? Array.Empty<BattleUnit>()) != AbilityExecutionResult.Unavailable;
        }

        private void RegisterUnit(BattleUnit unit, UnitConfigSO config)
        {
            _unitConfigs.Add(unit, config);
            _configCounts.TryGetValue(config, out int count);
            _configCounts[config] = count + 1;
            _unitNumbers.Add(unit, count + 1);
            _abilities.Add(unit, new[] { config.BasicAttack }.Concat(config.Skills)
                .Select(ability => new AbilityState(unit, ability)).ToList());
            if (config.Behaviour != null)
                _behaviours.Add(unit, config.Behaviour.CreateBehaviour());
            else if (unit.Team == BattleTeam.Enemies)
                _behaviours.Add(unit, new EnemyBehaviour());
        }

        internal bool CanSummon(BattleUnit summoner, UnitConfigSO config, int maxTeamSize)
        {
            config = config != null ? config : GetConfig(summoner);
            return !Model.IsFinished && summoner.IsAlive && config.IsConfigured && config.Team == summoner.Team &&
                Model.Units.Count(unit => unit.Team == summoner.Team && unit.IsAlive) < maxTeamSize;
        }

        internal bool TrySummon(BattleUnit summoner, UnitConfigSO config, int maxTeamSize, bool inheritCurrentHealth)
        {
            if (!CanSummon(summoner, config, maxTeamSize)) return false;
            config = config != null ? config : GetConfig(summoner);
            var summoned = config.CreateUnit(true);
            if (inheritCurrentHealth)
                summoned.TakeDamage(summoned.MaxHealth - Math.Min(summoned.MaxHealth, summoner.CurrentHealth));
            RegisterUnit(summoned, config);
            Model.AddUnit(summoned);
            _queue.AddUnit(summoned);
            AddLog($"{GetUnitName(summoner)} призывает {GetUnitName(summoned)} · HP {summoned.CurrentHealth}");
            return true;
        }

        internal void AddLog(string message)
        {
            _log.Add(message);
            if (_log.Count > 4) _log.RemoveAt(0);
        }

        private void ClearSelection()
        {
            SelectedAbility = null;
            _selectedTargets.Clear();
        }

        private void NotifyChanged()
        {
            _busy = true;
            try { Changed?.Invoke(); }
            finally { _busy = false; }
        }
    }
}
