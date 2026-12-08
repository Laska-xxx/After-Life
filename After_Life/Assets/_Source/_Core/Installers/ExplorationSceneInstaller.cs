using Gameplay;
using Player.Data;
using UnityEngine;
using Zenject;

namespace Core
{
    public class ExplorationSceneInstaller : MonoInstaller
    {
        [SerializeField] private MovementSettingsSO movementSettings;
        [SerializeField] private Camera movementCamera;
        [SerializeField] private GameModeManager gameModeManager;

        public override void InstallBindings()
        {
            Container.Bind<MovementSettingsSO>().FromInstance(movementSettings).AsSingle();
            Container.Bind<Camera>().FromInstance(movementCamera).AsSingle();
            Container.BindInterfacesAndSelfTo<InputReader>().AsSingle();
            Container.Bind<GameModeManager>().FromInstance(gameModeManager).AsSingle();
        }
    }
}
