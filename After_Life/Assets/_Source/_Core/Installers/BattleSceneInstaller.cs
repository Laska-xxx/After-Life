using Battle.Data;
using Battle;
using UnityEngine;
using Zenject;

namespace Core
{
    public class BattleSceneInstaller : MonoInstaller
    {
        [SerializeField] private UnitConfigSO[] participants;

        public override void InstallBindings()
        {
            var controller = new BattleController(participants, new DamageCalculator(), new System.Random());
            Container.Bind<BattleController>().FromInstance(controller).AsSingle();
        }
    }
}
