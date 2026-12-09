using System;
using System.Linq;
using Battle.Data;
using Battle;
using Party;
using Zenject;

namespace Core
{
    public class BattleSceneInstaller : MonoInstaller
    {
        private EncounterConfigSO _encounter;
        private PartyService _party;

        [Inject]
        private void Init(EncounterConfigSO encounter, PartyService party)
        {
            _encounter = encounter;
            _party = party;
        }

        public override void InstallBindings()
        {
            if (_encounter.Enemies == null || _encounter.Enemies.Length == 0 ||
                _encounter.Enemies.Any(unit => unit == null || unit.Team != BattleTeam.Enemies))
                throw new InvalidOperationException("В конфиге встречи должны быть указаны только противники.");
            if (_encounter.Boss != null && !_encounter.Enemies.Contains(_encounter.Boss))
                throw new InvalidOperationException("Босс должен входить в состав противников встречи.");

            var controller = new BattleController(_party.Members.Concat(_encounter.Enemies), new DamageCalculator(), new System.Random());
            Container.Bind<BattleController>().FromInstance(controller).AsSingle();
        }
    }
}
