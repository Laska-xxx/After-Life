using System;
using System.IO;
using System.Linq;
using Core;
using Gameplay;
using UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[InitializeOnLoad]
public static class MenuSetup
{
    private const string Folder = "Assets/_Presentation/UI/Menu";
    private const string MainMenuPath = "Assets/_Presentation/Scenes/MainMenu.unity";
    private const string DevPath = "Assets/_Presentation/Scenes/DevScene.unity";

    static MenuSetup() => EditorApplication.delayCall += Run;

    private static void Run()
    {
        const string request = "Temp/MenuSetup.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try
        {
            var originalScene = SceneManager.GetActiveScene();
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Folder + "/MenuPanelSettings.asset");
            if (panel == null)
            {
                panel = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Presentation/UI/Battle/BattlePanelSettings.asset"));
                panel.name = "MenuPanelSettings";
                panel.sortingOrder = 100;
                AssetDatabase.CreateAsset(panel, Folder + "/MenuPanelSettings.asset");
            }
            var pausePrefab = CreateMenu<PauseMenuView>("PauseMenu", "PauseMenu.uxml", panel);
            var mainPrefab = CreateMenu<MainMenuView>("MainMenu", "MainMenu.uxml", panel);

            var devScene = SceneManager.GetSceneByPath(DevPath);
            bool openedDev = !devScene.isLoaded;
            if (openedDev) devScene = EditorSceneManager.OpenScene(DevPath, OpenSceneMode.Additive);
            var roots = devScene.GetRootGameObjects();
            var managers = roots.Single(root => root.name == "=====Managers");
            var ui = roots.Single(root => root.name == "=====UI");
            var pauseController = managers.GetComponentInChildren<PauseController>(true);
            if (pauseController == null)
            {
                var obj = new GameObject("PauseController");
                SceneManager.MoveGameObjectToScene(obj, devScene);
                obj.transform.SetParent(managers.transform, false);
                pauseController = obj.AddComponent<PauseController>();
            }
            if (ui.GetComponentInChildren<PauseMenuView>(true) == null)
                PrefabUtility.InstantiatePrefab(pausePrefab, ui.transform);
            var installer = roots.SelectMany(root => root.GetComponentsInChildren<ExplorationSceneInstaller>(true)).Single();
            var serialized = new SerializedObject(installer);
            serialized.FindProperty("pauseController").objectReferenceValue = pauseController;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(devScene);
            EditorSceneManager.SaveScene(devScene);

            var menuScene = SceneManager.GetSceneByPath(MainMenuPath);
            bool openedMenu = !menuScene.isLoaded;
            if (openedMenu)
                menuScene = File.Exists(MainMenuPath) ? EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Additive) :
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(menuScene);
            if (!menuScene.GetRootGameObjects().Any(root => root.name == "=====UI"))
            {
                var menuUI = new GameObject("=====UI");
                PrefabUtility.InstantiatePrefab(mainPrefab, menuUI.transform);
                var unity = new GameObject("=====Unity");
                var camera = new GameObject("Main Menu Camera", typeof(Camera), typeof(AudioListener));
                camera.transform.SetParent(unity.transform, false);
                camera.tag = "MainCamera";
                camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
                camera.GetComponent<Camera>().backgroundColor = new Color(0.078f, 0.09f, 0.102f);
                var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem.transform.SetParent(unity.transform, false);
                eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene, MainMenuPath);
            AssetDatabase.ImportAsset(MainMenuPath, ImportAssetOptions.ForceSynchronousImport);
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.path != MainMenuPath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(MainMenuPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            if (openedMenu) EditorSceneManager.CloseScene(menuScene, true);
            if (openedDev) EditorSceneManager.CloseScene(devScene, true);
            SceneManager.SetActiveScene(originalScene);
            File.WriteAllText("Temp/MenuSetup.result", "OK: MainMenu, pause prefab, controller, build scene order");
        }
        catch (Exception exception)
        {
            File.WriteAllText("Temp/MenuSetup.result", exception.ToString());
            Debug.LogException(exception);
        }
    }

    private static GameObject CreateMenu<T>(string name, string uxml, PanelSettings panel) where T : Component
    {
        var root = new GameObject(name);
        var document = root.AddComponent<UIDocument>();
        document.panelSettings = panel;
        document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "/" + uxml);
        document.sortingOrder = 100;
        root.AddComponent<T>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Presentation/Prefabs/UI/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }
}
