using Battle.Data;
using Dialogue;
using Gameplay;
using Player;
using Player.Data;
using Party;
using Party.Data;
using UnityEngine;
using Zenject;

namespace Core
{
    public class ExplorationSceneInstaller : MonoInstaller
    {
        [SerializeField] private MovementSettingsSO movementSettings;
        [SerializeField] private Camera movementCamera;
        [SerializeField] private GameModeManager gameModeManager;
        [SerializeField] private PauseController pauseController;
        [SerializeField] private PlayerInteractor playerInteractor;
        [SerializeField] private UnitConfigSO startingHero;
        [SerializeField] private PartyFormation partyFormation;
        [SerializeField] private PartyFollowSettingsSO partyFollowSettings;

        public override void InstallBindings()
        {
            Container.Bind<MovementSettingsSO>().FromInstance(movementSettings).AsSingle();
            Container.Bind<Camera>().FromInstance(movementCamera).AsSingle();
            Container.BindInterfacesAndSelfTo<InputReader>().AsSingle();
            Container.Bind<GameModeManager>().FromInstance(gameModeManager).AsSingle();
            Container.Bind<PauseController>().FromInstance(pauseController).AsSingle();
            Container.Bind<DialogueController>().AsSingle();
            Container.Bind<PlayerInteractor>().FromInstance(playerInteractor).AsSingle();
            Container.Bind<PartyService>().FromInstance(new PartyService(startingHero)).AsSingle();
            Container.Bind<PartyFormation>().FromInstance(partyFormation).AsSingle();
            Container.Bind<PartyFollowSettingsSO>().FromInstance(partyFollowSettings).AsSingle();
        }
    }
}
