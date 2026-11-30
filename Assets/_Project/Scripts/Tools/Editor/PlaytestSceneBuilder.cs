using System.Collections.Generic;
using Game.Audio;
using Game.Bosses.EditorTools;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Dungeon.EditorTools;
using Game.Enemies;
using Game.Enemies.EditorTools;
using Game.Meta;
using Game.Player;
using Game.Player.EditorTools;
using Game.Upgrades;
using Game.Upgrades.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Build Playable Scenes. Runs every asset builder (weapons, player prefab, enemies,
    /// rooms, floor data, ...), then builds Assets/_Project/Scenes/Title.unity and Level1_Cyberjunk.unity from
    /// scratch and sets the build settings to Title -> Level1_Cyberjunk. See docs/playtest-scene.md for what ends up in the scene.
    /// Safe to run again: the scenes are rebuilt, assets are updated in place.
    /// </summary>
    public static class PlaytestSceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string TitleScenePath = ScenesFolder + "/Title.unity";
        public const string LevelScenePath = ScenesFolder + "/" + FloorAssetBuilder.Level1SceneName + ".unity";

        private const float CameraSize = 8.5f;
        private static readonly Color VoidColor = new Color(0.03f, 0.03f, 0.06f);
        // 0: the death/win screen offers Restart instead of reloading by itself.
        private const float AutoRestartDelay = 0f;

        [MenuItem("Tools/Playtest/Build Playable Scenes")]
        private static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            BuildAll();
            EditorSceneManager.OpenScene(TitleScenePath);
        }

        [MenuItem("Tools/Playtest/Build Playable Scenes", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Builds all assets and scenes. Also used by the command-line build.</summary>
        public static void BuildAll()
        {
            PlaceholderSprites.GenerateAll();
            PlaceholderArtBuilder.StyleDebuggerProjectile();
            GameObject playerPrefab = PlayerPrefabBuilder.Build();
            FloorData floor = BuildLevel1Data();

            BuildLevelScene(playerPrefab, floor);
            BuildTitleScene();
            SetBuildScenes(TitleScenePath, LevelScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlaytestSceneBuilder] Built {TitleScenePath} and {LevelScenePath}; build scenes = Title, Level1_Cyberjunk.");
        }

        private static FloorData BuildLevel1Data()
        {
            FloorData floor = FloorAssetBuilder.BuildLevel1Rooms();
            List<GameObject> enemies = EnemyAssetBuilder.BuildAll();
            List<UpgradeData> upgrades = StarterUpgradeBuilder.BuildAll();
            FloorAssetBuilder.SetFields(
                ("enemyPool", enemies),
                ("bossPrefab", BossAssetBuilder.BuildAdamSmashed()),
                ("techUpgrades", StarterUpgradeBuilder.Tech(upgrades)),
                ("fragmentUpgrades", StarterUpgradeBuilder.Imagination(upgrades)));
            return floor;
        }

        // ---------- Title scene ----------

        private static void BuildTitleScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = VoidColor;
            cameraGo.AddComponent<AudioListener>();

            UiFactory.EventSystem();
            new GameObject("AudioManager").AddComponent<AudioManager>(); // title music
            PlaytestUiBuilder.BuildTitle(UiFactory.Theme(), FloorAssetBuilder.Level1SceneName);

            EditorAssetUtil.EnsureFolder(ScenesFolder);
            EditorSceneManager.SaveScene(scene, TitleScenePath);
        }

        // ---------- Level scene ----------

        private static void BuildLevelScene(GameObject playerPrefab, FloorData floor)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene in Single mode unloads assets nothing references, which turns the objects we
            // were handed into dead references (they'd be saved as None). Load them again by path.
            floor = AssetDatabase.LoadAssetAtPath<FloorData>(FloorAssetBuilder.Level1Path);
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabBuilder.VariantPath);
            if (floor == null || playerPrefab == null)
                throw new System.InvalidOperationException($"Missing {FloorAssetBuilder.Level1Path} or {PlayerPrefabBuilder.VariantPath}.");

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = Vector3.zero;

            Camera camera = CreateCamera(player.transform);
            CreateGlobalLight();

            var generator = new GameObject("Dungeon").AddComponent<FloorGenerator>();
            EditorAssetUtil.Set(generator, ("floor", floor));
            var debugKeys = generator.gameObject.AddComponent<FloorDebugKeys>(); // F10: jump to the boss (Editor only)
            EditorAssetUtil.Set(debugKeys, ("generator", generator));

            var spawner = new GameObject("WaveSpawner").AddComponent<WaveSpawner>();
            WaveSpawnerSetup.Configure(spawner, floor, null);

            new GameObject("RoomDebug (F9 clears room, Editor only)").AddComponent<RoomDebugClear>();

            new GameObject("HitStop").AddComponent<HitStop>();
            new GameObject("AudioManager").AddComponent<AudioManager>();

            var upgradeManager = new GameObject("UpgradeManager").AddComponent<UpgradeManager>();
            EditorAssetUtil.Set(upgradeManager, ("floor", floor));

            var run = new GameObject("RunManager").AddComponent<RunManager>();
            EditorAssetUtil.Set(run, ("startNewRun", true), ("finalLevel", 1), ("autoRestartDelay", AutoRestartDelay));

            BuildLevelUi(UiFactory.Theme(), upgradeManager);

            EditorAssetUtil.EnsureFolder(ScenesFolder);
            EditorSceneManager.SaveScene(scene, LevelScenePath);
        }

        private static void BuildLevelUi(UiTheme theme, UpgradeManager upgradeManager)
        {
            UiFactory.EventSystem();
            PlaytestUiBuilder.BuildHud(theme);
            PlaytestUiBuilder.BuildUpgradeScreen(theme, upgradeManager);
            PlaytestUiBuilder.BuildRunEndScreen(theme, System.IO.Path.GetFileNameWithoutExtension(TitleScenePath));
        }

        private static Camera CreateCamera(Transform target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = VoidColor;
            go.AddComponent<AudioListener>();

            var follow = go.AddComponent<CameraFollow>();
            EditorAssetUtil.Set(follow, ("target", target), ("damping", 0.12f), ("aimLookAhead", 0.15f),
                ("aimSource", target.GetComponent<PlayerAim>()));
            go.AddComponent<CameraRoomSnap>();
            go.AddComponent<ScreenShake>();
            return camera;
        }

        private static void CreateGlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        // ---------- Build settings ----------

        public static void SetBuildScenes(params string[] paths)
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in paths)
                scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
