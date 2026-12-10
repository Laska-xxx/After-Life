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
        private readonly Dictionary<BattleUnit, int> _unitNumbers = new Dictionary<BattleUnit, int>();
        private readonly Dictionary<UnitConfigSO, int> _configCounts = new Dictionary<UnitConfigSO, int>();
        private readonly DamageCalculator _damageCalculator;
        private readonly Random _random;
        private readonly List<string> _log = new List<string>();
        private TurnQueue _queue;
        private bool _busy;

        public event Action Changed;
        public BattleModel Model { get; private set; }
        public BattleUnit CurrentUnit { get; private set; }
        public BattlePhase Phase { get; private set; }
        public int Cycle => _queue?.Cycle ?? 0;
        public IReadOnlyList<string> Log => _log.AsReadOnly();

        public BattleController(IEnumerable<UnitConfigSO> configs, DamageCalculator damageCalculator, Random random)
        {
            if (configs == null)
                throw new ArgumentNullException(nameof(configs));
            _configs = configs.ToArray();
            if (_configs.Any(config => config == null || config.BasicAttack == null || config.BasicAttack.DamageFormula == null))
                throw new ArgumentException("У каждого участника должны быть конфиг, атака и формула.", nameof(configs));
            if (!_configs.Any(config => config.Team == BattleTeam.Heroes) ||
                !_configs.Any(config => config.Team == BattleTeam.Enemies))
                throw new ArgumentException("Для боя нужны обе команды.", nameof(configs));
            var enemies = _configs.Where(config => config.Team == BattleTeam.Enemies).ToArray();
            if (enemies.Any(config => config.Behaviour != null && !config.Behaviour.CanJoinEncounter(enemies)))
                throw new ArgumentException("Состав противников не соответствует условиям их появления.", nameof(configs));

            _damageCalculator = damageCalculator ?? throw new ArgumentNullException(nameof(damageCalculator));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public UnitConfigSO GetConfig(BattleUnit unit) => _unitConfigs[unit];

        public string GetUnitName(BattleUnit unit)
        {
            var config = GetConfig(unit);
            return _configCounts[config] > 1 ? $"{config.DisplayName} {_unitNumbers[unit]}" : config.DisplayName;
        }

        public string GetIntent(BattleUnit unit, int cycle) =>
            _behaviours.TryGetValue(unit, out var behaviour) ? behaviour.GetIntent(cycle) : string.Empty;

        public IReadOnlyList<BattleUnit> GetUpcoming(int count) => _queue.GetUpcoming(count);
        public IReadOnlyList<BattleTurn> GetUpcomingTurns(int count) => _queue.GetUpcomingTurns(count);

        public void StartBattle()
        {
            if (_busy)
                return;

            // Сначала создаём новый состав целиком, затем заменяем состояние предыдущего боя.
            var units = _configs.Select(config => config.CreateUnit()).ToArray();
            var model = new BattleModel(units);
            _busy = true;
            try
            {
                _unitConfigs.Clear();
                _behaviours.Clear();
                _unitNumbers.Clear();
                _configCounts.Clear();
                for (int i = 0; i < units.Length; i++)
                    RegisterUnit(units[i], _configs[i], false);
                Model = model;
                _queue = new TurnQueue(units);
                _log.Clear();
                Phase = BattlePhase.Executing;
                AdvanceTurn();
                Changed?.Invoke();
            }
            finally
            {
                _busy = false;
            }
        }

        public bool ChooseAttack()
        {
            if (_busy || Phase != BattlePhase.ChoosingAction)
                return false;

            Phase = BattlePhase.ChoosingTarget;
            NotifyChanged();
            return true;
        }

        public void CancelTargetSelection()
        {
            if (_busy || Phase != BattlePhase.ChoosingTarget)
                return;

            Phase = BattlePhase.ChoosingAction;
            NotifyChanged();
        }

        public bool ChooseTarget(BattleUnit target)
        {
            if (_busy || Phase != BattlePhase.ChoosingTarget || target == null ||
                !_unitConfigs.ContainsKey(target) || !target.IsAlive || target.Team == CurrentUnit.Team)
                return false;

            _busy = true;
            try
            {
                Phase = BattlePhase.Executing;
                Attack(CurrentUnit, target);
                AdvanceTurn();
                Changed?.Invoke();
            }
            finally
            {
                _busy = false;
            }
            return true;
        }

        private void AdvanceTurn()
        {
            while (!Model.IsFinished && _queue.TryGetNext(out var unit))
            {
                CurrentUnit = unit;
                unit.BeginTurn();
                if (unit.Team == BattleTeam.Heroes)
                {
                    Phase = BattlePhase.ChoosingAction;
                    return;
                }

                if (_behaviours.TryGetValue(unit, out var behaviour) && behaviour.TryTakeTurn(this, unit, Cycle))
                {
                    unit.CompleteTurn();
                    continue;
                }

                var targets = Model.Units.Where(candidate => candidate.Team == BattleTeam.Heroes && candidate.IsAlive).ToArray();
                Attack(unit, targets[_random.Next(targets.Length)]);
            }

            CurrentUnit = null;
            Phase = BattlePhase.Finished;
        }

        private void Attack(BattleUnit attacker, BattleUnit target)
        {
            if (attacker.HasConfusion && _random.NextDouble() < attacker.WrongTargetChance)
            {
                var alternatives = Model.Units.Where(unit => unit.IsAlive && unit != target).ToArray();
                if (alternatives.Length > 0)
                {
                    target = alternatives[_random.Next(alternatives.Length)];
                    AddLog($"Растерянность: {GetUnitName(attacker)} атакует {GetUnitName(target)}");
                }
            }
            DealDamage(attacker, target);
            if (_behaviours.TryGetValue(attacker, out var behaviour) && attacker.IsAlive)
                behaviour.AfterAttack(this, attacker, target, Cycle);
            attacker.CompleteTurn();
        }

        internal void DealDamage(BattleUnit attacker, BattleUnit target)
        {
            int baseDamage = GetConfig(attacker).GetBaseAttackDamage(attacker, target);
            int damage = _damageCalculator.Calculate(baseDamage, target.Defense);
            target.TakeDamage(damage);
            AddLog($"{GetUnitName(attacker)} → {GetUnitName(target)}: {damage}");
        }

        private void RegisterUnit(BattleUnit unit, UnitConfigSO config, bool summoned)
        {
            _unitConfigs.Add(unit, config);
            _configCounts.TryGetValue(config, out int count);
            _configCounts[config] = count + 1;
            _unitNumbers.Add(unit, count + 1);
            if (config.Behaviour != null)
                _behaviours.Add(unit, config.Behaviour.CreateBehaviour(_random, summoned));
        }

        internal bool TrySummon(BattleUnit summoner, int maxEnemies)
        {
            if (Model.IsFinished || !summoner.IsAlive || summoner.Team != BattleTeam.Enemies ||
                Model.Units.Count(unit => unit.Team == BattleTeam.Enemies && unit.IsAlive) >= maxEnemies)
                return false;

            var config = GetConfig(summoner);
            var summoned = config.CreateUnit();
            summoned.TakeDamage(summoned.MaxHealth - summoner.CurrentHealth);
            RegisterUnit(summoned, config, true);
            Model.AddUnit(summoned);
            _queue.AddUnit(summoned);
            AddLog($"{GetUnitName(summoner)} призывает {GetUnitName(summoned)} · HP {summoned.CurrentHealth}");
            return true;
        }

        internal void AddLog(string message)
        {
            _log.Add(message);
            if (_log.Count > 4)
                _log.RemoveAt(0);
        }

        private void NotifyChanged()
        {
            _busy = true;
            try
            {
                Changed?.Invoke();
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
