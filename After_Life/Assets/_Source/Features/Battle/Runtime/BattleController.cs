using System;
using System.Collections.Generic;
using System.Linq;
using Features.Battle.Data;
using Features.Battle.Model;

namespace Features.Battle.Runtime
{
    public class BattleController
    {
        private readonly UnitConfigSO[] _configs;
        private readonly Dictionary<BattleUnit, UnitConfigSO> _unitConfigs = new Dictionary<BattleUnit, UnitConfigSO>();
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

            _damageCalculator = damageCalculator ?? throw new ArgumentNullException(nameof(damageCalculator));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public UnitConfigSO GetConfig(BattleUnit unit) => _unitConfigs[unit];

        public IReadOnlyList<BattleUnit> GetUpcoming(int count) => _queue.GetUpcoming(count);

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
                for (int i = 0; i < units.Length; i++)
                    _unitConfigs.Add(units[i], _configs[i]);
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
                if (unit.Team == BattleTeam.Heroes)
                {
                    Phase = BattlePhase.ChoosingAction;
                    return;
                }

                var targets = Model.Units.Where(candidate => candidate.Team == BattleTeam.Heroes && candidate.IsAlive).ToArray();
                Attack(unit, targets[_random.Next(targets.Length)]);
            }

            CurrentUnit = null;
            Phase = BattlePhase.Finished;
        }

        private void Attack(BattleUnit attacker, BattleUnit target)
        {
            int baseDamage = GetConfig(attacker).GetBaseAttackDamage(attacker, target);
            int damage = _damageCalculator.Calculate(baseDamage, target.Defense);
            target.TakeDamage(damage);
            _log.Add($"{GetConfig(attacker).DisplayName} → {GetConfig(target).DisplayName}: {damage}");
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
