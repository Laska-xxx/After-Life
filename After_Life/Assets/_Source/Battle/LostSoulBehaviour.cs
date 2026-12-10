using Battle.Data;

namespace Battle
{
    public class LostSoulBehaviour : EnemyBehaviour
    {
        private readonly LostSoulBehaviourSO _settings;
        private int _nextSummonCycle;

        public LostSoulBehaviour(LostSoulBehaviourSO settings)
        {
            _settings = settings;
            _nextSummonCycle = settings.SummonInterval;
        }

        public override void Initialize(BattleController battle, BattleUnit unit) =>
            _nextSummonCycle = unit.ActiveFromCycle + _settings.SummonInterval - 1;

        public override AbilityConfigSO ChooseAbility(BattleController battle, BattleUnit unit, int cycle) =>
            battle.GetConfig(unit).BasicAttack;

        public override string GetIntent(BattleController battle, BattleUnit unit, int cycle)
        {
            var summon = battle.GetAbility(unit, _settings.SummonAbility);
            if (summon == null) return string.Empty;
            if (!summon.IsAllowed) return "Призванная душа";
            if (summon.IsExhausted) return "Клон уже призван";
            return cycle >= _nextSummonCycle ? "Призыв" : $"Призыв: цикл {_nextSummonCycle}";
        }

        public override void AfterAction(BattleController battle, BattleUnit unit, int cycle)
        {
            if (cycle < _nextSummonCycle) return;
            var summon = battle.GetAbility(unit, _settings.SummonAbility);
            if (summon == null || !summon.IsReady(cycle)) return;
            _nextSummonCycle = cycle + _settings.SummonInterval;
            battle.TryUseAbility(unit, _settings.SummonAbility);
        }
    }
}
