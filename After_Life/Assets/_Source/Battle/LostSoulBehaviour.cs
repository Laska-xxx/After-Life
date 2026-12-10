using System;
using Battle.Data;

namespace Battle
{
    public class LostSoulBehaviour : EnemyBehaviour
    {
        private readonly LostSoulBehaviourSO _settings;
        private readonly Random _random;
        private readonly bool _canSummon;
        private int _nextSummonCycle;
        private bool _hasSummoned;

        public LostSoulBehaviour(LostSoulBehaviourSO settings, Random random, bool canSummon)
        {
            _settings = settings;
            _random = random;
            _canSummon = canSummon;
            _nextSummonCycle = settings.SummonInterval;
        }

        public override string GetIntent(int cycle)
        {
            if (!_canSummon)
                return "Призванная душа";
            if (_hasSummoned)
                return "Клон уже призван";
            return cycle >= _nextSummonCycle ? "Призыв" : $"Призыв: цикл {_nextSummonCycle}";
        }

        public override void AfterAttack(BattleController battle, BattleUnit attacker, BattleUnit target, int cycle)
        {
            if (target.IsAlive && _random.NextDouble() < _settings.ConfusionChance)
            {
                target.ApplyConfusion(_settings.WrongTargetChance, _settings.ConfusionDuration);
                battle.AddLog($"{battle.GetUnitName(target)}: растерянность ({_settings.ConfusionDuration} цикл.)");
            }

            if (!_canSummon || _hasSummoned || cycle < _nextSummonCycle)
                return;
            _nextSummonCycle = cycle + _settings.SummonInterval;
            if (battle.TrySummon(attacker, _settings.MaxEnemies))
                _hasSummoned = true;
        }
    }
}
