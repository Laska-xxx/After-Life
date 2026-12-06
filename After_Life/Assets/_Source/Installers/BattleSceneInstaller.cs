using Features.Battle.Data;
using Features.Battle.Model;
using Features.Battle.Runtime;
using UnityEngine;
using Zenject;

namespace Installers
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
