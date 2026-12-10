using System;
using System.Linq;
using Battle;
using Gameplay;
using Party;
using Zenject;

namespace Core
{
    public class BattleSceneInstaller : MonoInstaller
    {
        private BattleEncounter _encounter;
        private PartyService _party;

        [Inject]
        private void Init(BattleEncounter encounter, PartyService party)
        {
            _encounter = encounter;
            _party = party;
        }

        public override void InstallBindings()
        {
            if (!_encounter.IsConfigured)
                throw new InvalidOperationException("У встречи должен быть задан список противников, а босс должен входить в этот список.");

            var controller = new BattleController(_party.Members.Concat(_encounter.Enemies), new DamageCalculator(), new System.Random(),
                _encounter.IsTutorialCompleted ? null : _encounter.Tutorial);
            Container.Bind<BattleController>().FromInstance(controller).AsSingle();
        }
    }
}
