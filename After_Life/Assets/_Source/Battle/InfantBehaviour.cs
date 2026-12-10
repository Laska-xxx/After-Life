using System.Linq;
using Battle.Data;

namespace Battle
{
    public class InfantBehaviour : EnemyBehaviour
    {
        private readonly InfantBehaviourSO _settings;
        private bool _isCrying;

        public InfantBehaviour(InfantBehaviourSO settings)
        {
            _settings = settings;
        }

        public override string GetIntent(int cycle)
        {
            return _isCrying ? "Плач → волна" : "Подготовка плача";
        }

        public override bool TryTakeTurn(BattleController battle, BattleUnit unit, int cycle)
        {
            if (!_isCrying)
            {
                _isCrying = true;
                battle.AddLog($"{battle.GetUnitName(unit)} начинает плакать. Волна на следующем ходу.");
                return true;
            }

            _isCrying = false;
            battle.AddLog($"{battle.GetUnitName(unit)}: звуковая волна");
            var targets = battle.Model.Units.Where(target => target.Team != unit.Team && target.IsAlive).ToArray();
            foreach (var target in targets)
            {
                battle.DealDamage(unit, target);
                if (target.IsAlive)
                    target.ApplyDefenseReduction(_settings.DefenseReductionPercent, _settings.DefenseReductionDuration);
            }
            battle.AddLog($"Защита героев -{_settings.DefenseReductionPercent}% · {_settings.DefenseReductionDuration} цикл.");
            return true;
        }
    }
}
