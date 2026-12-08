using Battle.Data;
using Battle;
using Zenject;

namespace Core
{
    public class BattleSceneInstaller : MonoInstaller
    {
        private EncounterConfigSO _encounter;

        [Inject]
        private void Init(EncounterConfigSO encounter)
        {
            _encounter = encounter;
        }

        public override void InstallBindings()
        {
            var controller = new BattleController(_encounter.Participants, new DamageCalculator(), new System.Random());
            Container.Bind<BattleController>().FromInstance(controller).AsSingle();
        }
    }
}
