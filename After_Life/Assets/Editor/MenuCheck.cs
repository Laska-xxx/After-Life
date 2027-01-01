using System;
using System.IO;
using System.Linq;
using Battle;
using Battle.Data;
using Core;
using Cysharp.Threading.Tasks;
using Dialogue;
using Dialogue.Data;
using Gameplay;
using Party;
using UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Zenject;

[InitializeOnLoad]
public static class MenuCheck
{
    private static double _nextCheck;
    private static Gamepad _gamepad;
    private static float _pausedAt;
    private static Vector3 _pausedPosition;

    static MenuCheck() => EditorApplication.update += Update;

    private static void Update()
    {
        if (EditorApplication.timeSinceStartup < _nextCheck || EditorApplication.isCompiling) return;
        _nextCheck = EditorApplication.timeSinceStartup + 0.3;
        const string request = "Temp/MenuCheck.request";
        if (!File.Exists(request)) return;
        string command = File.ReadAllText(request).Trim();
        if (command == "openmenu" && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(request);
            EditorSceneManager.OpenScene("Assets/_Presentation/Scenes/MainMenu.unity", OpenSceneMode.Single);
            File.WriteAllText("Temp/MenuCheck.result", "openmenu OK");
            return;
        }
        if (!EditorApplication.isPlaying) return;
        File.Delete(request);
        try
        {
            var pause = UnityEngine.Object.FindFirstObjectByType<PauseController>();
            var context = UnityEngine.Object.FindObjectsByType<SceneContext>(FindObjectsSortMode.None).FirstOrDefault(c => c.gameObject.scene.name == "DevScene");
            if (command == "pause")
            {
                Assert(pause.TryPause(), "Pause succeeds");
                _pausedAt = Time.time;
                _pausedPosition = context.Container.Resolve<Player.PlayerInteractor>().transform.position;
            }
            if (command == "resume") pause.Resume().Forget();
            if (command == "freeze")
            {
                Assert(Mathf.Abs(Time.time - _pausedAt) < 0.02f, "Game time stays frozen");
                Assert(Vector3.Distance(_pausedPosition, context.Container.Resolve<Player.PlayerInteractor>().transform.position) < 0.001f, "Player stays frozen");
            }
            if (command == "dialogue")
                Assert(context.Container.Resolve<GameModeManager>().TryStartDialogue(AssetDatabase.LoadAssetAtPath<DialogueSO>("Assets/_Presentation/Data/Dialogue/TestDialogue.asset")), "Dialogue starts");
            if (command == "enddialogue")
            {
                var dialogue = context.Container.Resolve<DialogueController>();
                for (int i = 0; i < 30 && dialogue.IsPlaying; i++) dialogue.Next();
            }
            if (command == "battle")
            {
                context.Container.Resolve<PartyService>().TryAdd(AssetDatabase.LoadAssetAtPath<UnitConfigSO>("Assets/_Presentation/Data/Battle/Girl/GirlConfig.asset"));
                Assert(UnityEngine.Object.FindObjectsByType<BattleEncounter>(FindObjectsSortMode.None).First(e => e.Boss != null).TryStartBattle(), "Battle starts");
            }
            if (command == "padstart")
            {
                if (_gamepad == null) _gamepad = InputSystem.AddDevice<Gamepad>();
                InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.Start));
            }
            if (command == "padb") InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.East));
            if (command == "paddown") InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = Vector2.down });
            if (command == "padup") InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = Vector2.up });
            if (command == "pada") InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            if (command == "padrelease") InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            if (command == "removepad" && _gamepad != null)
            {
                InputSystem.RemoveDevice(_gamepad);
                _gamepad = null;
            }
            if (command == "state" || command == "freeze") Validate(pause, context);
            string text = command + " OK; scene=" + SceneManager.GetActiveScene().name + "; time=" + Time.timeScale + "; paused=" + (pause != null && pause.IsPaused);
            if (context != null) text += "; mode=" + context.Container.Resolve<GameModeManager>().Mode + "; members=" + context.Container.Resolve<PartyService>().Members.Count;
            foreach (var doc in UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
                text += "\n" + doc.name + " enabled=" + doc.rootVisualElement.enabledSelf + "; focus=" + (doc.rootVisualElement.panel?.focusController?.focusedElement as VisualElement)?.name;
            File.WriteAllText("Temp/MenuCheck.result", text);
            File.AppendAllText("Temp/MenuCheck.history", text + "\n");
        }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/MenuCheck.result", exception.ToString());
            Debug.LogException(exception);
        }
    }

    private static void Validate(PauseController pause, SceneContext context)
    {
        var documents = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        if (pause == null)
        {
            Assert(SceneManager.GetActiveScene().name == "MainMenu" && Time.timeScale == 1 && !AudioListener.pause, "Main menu has restored time and sound");
            Assert(documents.Any(d => d.GetComponent<MainMenuView>() != null), "Main menu is present");
            return;
        }
        var input = context.Container.Resolve<InputReader>();
        Assert(input.GameInput.Global.enabled, "Global input stays enabled");
        var root = documents.Single(d => d.GetComponent<PauseMenuView>() != null).rootVisualElement;
        bool visible = root.Q("pause-screen").resolvedStyle.display != DisplayStyle.None;
        Assert(visible == pause.IsPaused, "Overlay matches pause state");
        if (pause.IsPaused)
        {
            Assert(Time.timeScale == 0 && AudioListener.pause, "Time and audio are paused");
            Assert(input.CurrentActionMapType == ActionMapType.UI, "UI input during pause");
            Assert(documents.Where(d => d.GetComponent<PauseMenuView>() == null).All(d => !d.rootVisualElement.enabledSelf), "Gameplay UI is disabled");
        }
        else
        {
            Assert(Time.timeScale == 1 && !AudioListener.pause, "Time and audio restored");
            Assert(input.CurrentActionMapType == (context.Container.Resolve<GameModeManager>().Mode == GameMode.Exploration ? ActionMapType.Player : ActionMapType.UI), "Original action map restored");
            Assert(documents.All(d => d.rootVisualElement.enabledSelf), "Gameplay UI restored");
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
