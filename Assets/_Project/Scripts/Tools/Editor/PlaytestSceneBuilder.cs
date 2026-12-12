using System.Collections.Generic;
using Game.Art.EditorTools;
using Game.Audio.EditorTools;
using Game.Bosses.EditorTools;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Dungeon.EditorTools;
using Game.Enemies;
using Game.Enemies.EditorTools;
using Game.LeetGrind.EditorTools;
using Game.Story.EditorTools;
using Game.Meta;
using Game.Meta.EditorTools;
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
    /// rooms, floor data, ...), then builds Assets/_Project/Scenes/Title.unity and one scene per level
    /// (Level1_Cyberjunk, Level2_EldenNecklace, Level3_Core) from scratch and sets the build settings to
    /// Title -> Level 1 -> Level 2 -> Level 3. See docs/playtest-scene.md for what ends up in the scenes.
    /// Safe to run again: the scenes are rebuilt, assets are updated in place.
    /// </summary>
    public static class PlaytestSceneBuilder
    {
        public const string ScenesFolder = "Assets/_Project/Scenes";
        public const string TitleScenePath = ScenesFolder + "/Title.unity";
        public const string LevelScenePath = ScenesFolder + "/" + FloorAssetBuilder.Level1SceneName + ".unity";
        public const string Level2ScenePath = ScenesFolder + "/" + FloorAssetBuilder.Level2SceneName + ".unity";
        public const string Level3ScenePath = ScenesFolder + "/" + FloorAssetBuilder.Level3SceneName + ".unity";

        private const float CameraSize = 8.5f; // the Pixel Perfect Camera replaces it with 270 / 2 / 16 = 8.44 at runtime
        private const int PixelPerfectWidth = 480, PixelPerfectHeight = 270; // 16:9, 4x = 1920 x 1080
        private static readonly Color VoidColor = new Color(0.03f, 0.03f, 0.06f);
        // 0: the death/win screen offers Restart instead of reloading by itself.
        private const float AutoRestartDelay = 0f;

        public static string ScenePath(FloorAssetBuilder.Level level) => $"{ScenesFolder}/{level.SceneName}.unity";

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

        /// <summary>
        /// Like Build Playable Scenes, but every builder-made asset that already exists is overwritten with the
        /// builders' default values (weapons, enemies, variants, bosses, upgrades, floors, rooms, tiles, player prefab,
        /// Debugger bullet colour). Asks first. Normal builds only create missing assets.
        /// </summary>
        [MenuItem("Tools/Playtest/Reset Assets to Defaults (overwrites tuning)")]
        private static void ResetMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (EditorAssetUtil.ResetToDefaults(ResetScope, BuildAll))
                EditorSceneManager.OpenScene(TitleScenePath);
        }

        [MenuItem("Tools/Playtest/Reset Assets to Defaults (overwrites tuning)", true)]
        private static bool CanReset() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public const string ResetScope =
            "every builder-made asset (weapons, enemies and variants, enemy mixes, enemy navigation, bosses, vitals timer, upgrades, floors, rooms, tiles, " +
            "player prefab, Debugger bullet colour, art library)";

        /// <summary>
        /// Builds all assets and scenes. Also used by the command-line build. Scenes that come out the same as before
        /// keep their files, and Assets/Settings is restored afterwards (BuildChurnGuard), so an unchanged project
        /// leaves git status clean.
        /// </summary>
        public static void BuildAll()
        {
            using (BuildChurnGuard.ProtectSettings("Build Playable Scenes"))
                BuildAllUnguarded();
        }

        private static void BuildAllUnguarded()
        {
            PlaceholderSprites.GenerateAll();
            ArtLibraryBuilder.Build(); // Kenney 1-Bit Pack import settings + Data/Art/ArtLibrary (docs/art.md)
            PlaceholderArtBuilder.StyleDebuggerProjectile();
            PlayerPrefabBuilder.Build();
            StoryImporter.ImportAll(); // docs/story.md -> Data/Dialogue/Story (every line the scenes play; the floors point at them)
            Game.LeetGrind.EditorTools.ProblemImporter.ImportAll(); // Data/LeetGrind/Source/*.json -> the coding problems (docs/leetgrind.md)
            BuildLevelData();
            ArtApplier.ApplyAll(); // the library's sprites and tints onto tiles, rooms, player, enemies, projectiles
            LevelLookBuilder.Build(); // Data/Art/Look: each level's lights and post-processing (S8)
            FloorDressingBuilder.Build(); // Data/Art/Dressing: each floor's room set and landmark room (S8)
            FloorAtmosphereBuilder.Build(); // Data/Art/Atmosphere: each floor's weather, motes and backdrops (S8)
            FeelBuilder.Build(); // Data/Art/Feel: death bursts, sparks, muzzle flash, dash afterimages (S8)
            MetaAssetBuilder.Build();
            SoundBankBuilder.Build(); // Kenney sound packs -> Data/Audio/SoundBank, Level 1-2 music (docs/audio.md)
            // The 9 floors (3 per level): last, so they can take everything above from their level asset.
            FloorAssetBuilder.BuildFloors();

            var paths = new List<string>
            {
                TitleScenePath, MetaSceneBuilder.OpeningScenePath, MetaSceneBuilder.WorkplaceScenePath, MetaSceneBuilder.HubScenePath,
                MetaSceneBuilder.EndingScenePath, MetaSceneBuilder.EpilogueScenePath,
            };
            EditorAssetUtil.EnsureFolder(ScenesFolder);
            MetaSceneBuilder.BuildOpening();
            MetaSceneBuilder.BuildWorkplace();
            MetaSceneBuilder.BuildHub();
            MetaSceneBuilder.BuildEnding();
            MetaSceneBuilder.BuildEpilogue();
            foreach (FloorAssetBuilder.Level level in FloorAssetBuilder.Levels)
            {
                BuildLevelScene(level);
                paths.Add(ScenePath(level));
            }
            BuildTitleScene();
            SetBuildScenes(paths.ToArray());
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlaytestSceneBuilder] Built {string.Join(", ", paths)} (build scenes in that order).");
            if (!EditorAssetUtil.OverwriteExisting)
                EditorAssetUtil.EndRun(); // logs which existing assets were kept
        }

        /// <summary>Rooms, enemies, bosses and upgrades of every level, written into the three FloorData assets.</summary>
        private static void BuildLevelData()
        {
            FloorAssetBuilder.BuildAllRooms();
            // Each area's own enemies (stretch #5): the Cyberjunk base prefabs first, the rosters are variants of them.
            List<GameObject> cyberjunk = EnemyVariantBuilder.BuildLevel1(EnemyAssetBuilder.BuildAll());
            List<GameObject> eldenNecklace = EnemyVariantBuilder.BuildLevel2();
            List<GameObject> core = EnemyVariantBuilder.BuildLevel3();
            // Difficulty curve (#35): one enemy mix per level, after the enemies it points at exist.
            foreach (FloorAssetBuilder.Level level in FloorAssetBuilder.Levels)
                EnemyMixBuilder.Build(level.Number);
            GameObject adam = BossAssetBuilder.BuildAdamSmashed();
            GameObject godrick = BossAssetBuilder.BuildGodrick();
            GameObject assist = BossAssetBuilder.BuildAssist();
            List<UpgradeData> upgrades = StarterUpgradeBuilder.BuildAll();
            List<UpgradeData> tech = StarterUpgradeBuilder.Tech(upgrades);
            List<UpgradeData> imagination = StarterUpgradeBuilder.Imagination(upgrades);

            // Elites (#36): only filled in when a floor has none yet, or (below) when it has the earlier roster's.
            List<GameObject> cyberjunkElites = EliteVariantBuilder.Build(cyberjunk);
            List<GameObject> eldenElites = EliteVariantBuilder.Build(eldenNecklace);
            List<GameObject> coreElites = EliteVariantBuilder.Build(core);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L1, "eliteEnemyPool", cyberjunkElites);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L2, "eliteEnemyPool", eldenElites);
            FloorAssetBuilder.SetIfEmpty(FloorAssetBuilder.L3, "eliteEnemyPool", coreElites);
            // A level (or floor) still holding the earlier roster gets the area's own enemies, once.
            FloorAssetBuilder.ReplaceRetiredRoster(FloorAssetBuilder.L1, cyberjunk, cyberjunkElites);
            FloorAssetBuilder.ReplaceRetiredRoster(FloorAssetBuilder.L2, eldenNecklace, eldenElites);
            FloorAssetBuilder.ReplaceRetiredRoster(FloorAssetBuilder.L3, core, coreElites);
            SetLevelData(FloorAssetBuilder.L1, cyberjunk, adam, tech, imagination);
            SetLevelData(FloorAssetBuilder.L2, eldenNecklace, godrick, tech, imagination);
            SetLevelData(FloorAssetBuilder.L3, core, assist, tech, imagination);
        }

        private static void SetLevelData(FloorAssetBuilder.Level level, List<GameObject> enemies, GameObject boss,
                                         List<UpgradeData> tech, List<UpgradeData> imagination)
        {
            FloorAssetBuilder.SetFields(level,
                ("enemyPool", enemies),
                ("bossPrefab", boss),
                ("techUpgrades", tech),
                ("fragmentUpgrades", imagination));
            // New imagination upgrades (e.g. Hand-Drawn Map) also reach floors that already exist.
            FloorAssetBuilder.AddMissing(level, "fragmentUpgrades", imagination);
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
            SoundBankBuilder.AddToTitle();
            PlaytestUiBuilder.BuildTitle(UiFactory.Theme(), MetaAssetBuilder.Load(), StoryImporter.Get("controls"));
            LeetGrindSceneSetup.AddCatalog(); // coding problems (the smoke test's Java checks run on this screen)

            EditorAssetUtil.EnsureFolder(ScenesFolder);
            BuildChurnGuard.SaveSceneIfChanged(scene, TitleScenePath);
        }

        // ---------- Level scenes ----------

        private static void BuildLevelScene(FloorAssetBuilder.Level level)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene in Single mode unloads assets nothing references, which turns objects loaded
            // earlier into dead references (they'd be saved as None). Load them by path after NewScene.
            // The scene starts on the level's first floor; its later floors load the same scene (FloorGenerator).
            var floor = AssetDatabase.LoadAssetAtPath<FloorData>(level.FirstFloor.Path);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabBuilder.VariantPath);
            if (floor == null || playerPrefab == null)
                throw new System.InvalidOperationException($"Missing {level.FirstFloor.Path} or {PlayerPrefabBuilder.VariantPath}.");

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = Vector3.zero;

            // The camera background shows through the floor tiles' transparent pixels, so it's the floor's base colour.
            CreateCamera(player.transform, ArtApplier.TintOf($"l{level.Number}.void"));
            Light2D globalLight = CreateGlobalLight();

            var generator = new GameObject("Dungeon").AddComponent<FloorGenerator>();
            AddLighting(LevelLookBuilder.Level(level.Number), globalLight, generator);
            EditorAssetUtil.Set(generator, ("floor", floor),
                ("shopSprite", ArtApplier.SpriteOf("shop.kiosk")), ("shopTint", ArtApplier.TintOf("shop.kiosk"))); // stretch #9
            // Door reward icons (#43): what's behind each door (sprites and colours from the art library).
            var doorIcons = new GameObject("DoorIcons").AddComponent<DoorIcons>();
            EditorAssetUtil.Set(doorIcons, ("generator", generator),
                ("combatSprite", ArtApplier.SpriteOf("door.icon.combat")),
                ("fragmentSprite", ArtApplier.SpriteOf("door.icon.fragment")),
                ("bossSprite", ArtApplier.SpriteOf("door.icon.boss")),
                ("exitSprite", ArtApplier.SpriteOf("door.icon.exit")),
                ("combatColor", ArtApplier.TintOf("door.icon.combat")),
                ("fragmentColor", ArtApplier.TintOf("door.icon.fragment")),
                ("bossColor", ArtApplier.TintOf("door.icon.boss")),
                ("exitColor", ArtApplier.TintOf("door.icon.exit")),
                ("shopSprite", ArtApplier.SpriteOf("door.icon.shop")), ("shopColor", ArtApplier.TintOf("door.icon.shop")),
                ("eliteSprite", ArtApplier.SpriteOf("door.icon.elite")), ("eliteColor", ArtApplier.TintOf("door.icon.elite")),
                ("sortingOrder", SortingOrders.WorldUI));
            var debugKeys = generator.gameObject.AddComponent<FloorDebugKeys>(); // F10: jump to the boss (Editor only)
            EditorAssetUtil.Set(debugKeys, ("generator", generator));

            var spawner = new GameObject("WaveSpawner").AddComponent<WaveSpawner>();
            WaveSpawnerSetup.Configure(spawner, floor, null);
            EditorAssetUtil.Set(spawner, ("suspicion", MetaAssetBuilder.Suspicion()),
                ("warningColor", ArtApplier.TintOf("telegraph")), // spawn warnings use the same red as every telegraph
                ("mix", AssetDatabase.LoadAssetAtPath<EnemyMixData>(EnemyMixBuilder.PathFor(level.Number))), // #35
                ("heat", HeatBuilder.Build())); // stretch #9

            new GameObject("RoomDebug (F9 clears room, Editor only)").AddComponent<RoomDebugClear>();

            // Flow-field pathing for enemies (#129): tunables in Data/Enemies/EnemyNavigation.asset.
            var navigator = new GameObject("EnemyNavigator").AddComponent<EnemyNavigator>();
            EditorAssetUtil.Set(navigator, ("settings", EnemyNavigationBuilder.Build()));

            new GameObject("HitStop").AddComponent<HitStop>();
            SoundBankBuilder.AddToScene(playMusic: true); // the floor's music (FloorData.Music), SFX (#24)

            var upgradeManager = new GameObject("UpgradeManager").AddComponent<UpgradeManager>();
            // Imagination upgrades only come from fragment rooms (#40), never after combat rooms.
            EditorAssetUtil.Set(upgradeManager, ("floor", floor), ("includeImagination", false));

            // Only Level 1 starts a new run; the later levels continue it (upgrades, stats, HP, weapons).
            var run = new GameObject("RunManager").AddComponent<RunManager>();
            EditorAssetUtil.Set(run,
                ("startNewRun", level.Number == 1),
                ("firstLevelScene", FloorAssetBuilder.Level1SceneName),
                ("endRunAfterLevel", 0),
                ("autoRestartDelay", AutoRestartDelay),
                ("progression", MetaAssetBuilder.Load()),
                ("heat", HeatBuilder.Build()));
            var credits = new GameObject("CreditsAwarder").AddComponent<CreditsAwarder>();
            EditorAssetUtil.Set(credits, ("progression", MetaAssetBuilder.Load()), ("heat", HeatBuilder.Build()));
            // Look pass 3 item 8: coins and "+N" when credits come in, sparkles for an upgrade or a fragment.
            var digits = new List<Sprite>();
            for (int d = 0; d < 10; d++)
                digits.Add(KenneyPack.Cell(35 + d, 17));
            EditorAssetUtil.Set(new GameObject("RewardEffects").AddComponent<Game.Art.RewardEffects>(),
                ("coinSprite", KenneyPack.Cell(41, 3)),
                ("sparkleSprites", new List<Sprite> { KenneyPack.Cell(28, 12), KenneyPack.Cell(29, 12), KenneyPack.Cell(30, 12) }),
                ("ringSprite", KenneyPack.Cell(39, 13)),
                ("digits", digits), ("plusSprite", KenneyPack.Cell(36, 20)),
                ("sortingOrder", SortingOrders.Effects), ("material", LevelLookBuilder.UnlitMaterial));

            Game.LeetGrind.ProblemCatalog catalog = LeetGrindSceneSetup.AddCatalog();
            BuildLevelUi(UiFactory.Theme(), upgradeManager);
            PlaytestUiBuilder.BuildMinimap(UiFactory.Theme(), generator); // #43
            PlaytestUiBuilder.BuildFragmentScreen(UiFactory.Theme(), upgradeManager); // #40
            PlaytestUiBuilder.BuildShopScreen(UiFactory.Theme(), upgradeManager); // stretch #9
            if (level.Number == 1)
            {
                PlaytestUiBuilder.BuildTutorial(UiFactory.Theme(), StoryImporter.Get("tutorial-prompts")); // first room of the first run
                PlaytestUiBuilder.BuildControlsCard(UiFactory.Theme(), StoryImporter.Get("controls-card"),
                    StoryImporter.Get("controls-card-gamepad")); // S22: the basics before the first fight
            }
            // The Java editor (F8 in the Editor opens it with Three Sum).
            JavaEditorUiBuilder.Build(UiFactory.Theme(), LeetGrindSceneSetup.DebugProblem(catalog));
            // The dialogue box (F7 in the Editor plays the placeholder conversation).
            Game.Story.DialogueRunner runner = DialogueUiBuilder.Build(UiFactory.Theme());
            // Suspicion tiers (#36): ASSIST's warning lines.
            var suspicionTracker = new GameObject("SuspicionTracker").AddComponent<SuspicionTracker>();
            EditorAssetUtil.Set(suspicionTracker, ("data", MetaAssetBuilder.Suspicion()), ("runner", runner));
            // Story beats (#48): each floor's intro, boss intro and outro come from the floor itself (FloorData, docs/story.md).
            var story = new GameObject("StoryTriggers").AddComponent<Game.Story.StoryTriggers>();
            // The boss's line when its second phase starts (docs/story.md, `boss-<boss>-phase2`).
            string phase2 = level.Number == 1 ? "boss-adam-phase2" : level.Number == 2 ? "boss-godrick-phase2" : "boss-assist-phase2";
            EditorAssetUtil.Set(story, ("runner", runner), ("bossPhase2", StoryImporter.Get(phase2)));
            if (level.Number == 3)
                BuildCoreSequence(story, runner);
            // His line when he takes a fragment (a trace a real person left in the files; docs/story.md, `fragment-*`).
            var fragmentLines = story.gameObject.AddComponent<Game.Story.FragmentLines>();
            var pickupLines = new List<Game.Story.FragmentLines.Entry>();
            foreach (var (fragment, lineId) in StarterUpgradeBuilder.FragmentPickupLines())
                pickupLines.Add(new Game.Story.FragmentLines.Entry { fragment = fragment, line = StoryImporter.Get(lineId) });
            EditorAssetUtil.Set(fragmentLines, ("runner", runner), ("lines", pickupLines));
            // Things to read with E (the prompt, then the dialogue box).
            ReadableBuilder.BuildReader(UiFactory.Theme(), runner);
            // Employee 4472's notes: one per floor, in a random room (docs/story.md, `notes-4472`).
            var notes = new GameObject("NoteSpawner").AddComponent<Game.Story.NoteSpawner>();
            EditorAssetUtil.Set(notes,
                ("generator", generator),
                ("prefab", ReadableBuilder.BuildNote()),
                ("notes", StoryImporter.Get("notes-4472")));
            // Each floor's room set and landmark room (S8 item 9, docs/script-v2.md "Maps and landmarks").
            var dressing = new GameObject("RoomDressing").AddComponent<Game.Art.RoomDressing>();
            EditorAssetUtil.Set(dressing, ("generator", generator), ("notes", notes),
                ("floors", FloorDressingBuilder.LoadLevel(level.Number)));
            // Death bursts, hit sparks, muzzle flash, dash afterimages (S8 item 11).
            var feel = new GameObject("FeelEffects").AddComponent<FeelEffects>();
            EditorAssetUtil.Set(feel, ("feel", UnityEditor.AssetDatabase.LoadAssetAtPath<FeelData>(FeelBuilder.Path)));
            // Weather, motes, ripples, glitches and the parallax backdrops (S8 item 10).
            var atmosphere = new GameObject("Atmosphere").AddComponent<Game.Art.Atmosphere>();
            EditorAssetUtil.Set(atmosphere, ("generator", generator), ("dressing", dressing),
                ("floors", FloorAtmosphereBuilder.LoadLevel(level.Number)));
            if (level.Number == 2)
            {
                // Elden Necklace: messages old players left each other on the ground (docs/story.md, `elden-messages`).
                var messages = new GameObject("GroundMessages").AddComponent<Game.Story.GroundMessages>();
                EditorAssetUtil.Set(messages,
                    ("generator", generator),
                    ("prefab", ReadableBuilder.BuildGroundMessage()),
                    ("messages", StoryImporter.Get("elden-messages")),
                    ("runner", runner),
                    ("fixedLines", StoryImporter.Get("elden-fixed-messages")),
                    ("fixedMessages", EldenFixedMessages()),
                    ("firstRead", StoryImporter.Get("elden-first-message")));
                BuildMelinda(story, runner, generator);
            }

            EditorAssetUtil.EnsureFolder(ScenesFolder);
            BuildChurnGuard.SaveSceneIfChanged(scene, ScenePath(level));
        }

        /// <summary>
        /// Elden Necklace's fixed messages (`elden-fixed-messages`, line by line): Stormfail Castle's warning in the
        /// landing room ("...It was right." once the room after it is cleared), 4472's "keep going." in the room after
        /// that ("...4472." only once note 4 is found), and "you can do this. we all did." by Godrick's door.
        /// </summary>
        private static List<Game.Story.GroundMessages.FixedMessage> EldenFixedMessages() =>
            new List<Game.Story.GroundMessages.FixedMessage>
            {
                new Game.Story.GroundMessages.FixedMessage
                {
                    floor = 2, spot = Game.Story.GroundMessages.Spot.StartRoom, line = 0,
                    afterNextRoom = StoryImporter.Get("elden-it-was-right"),
                },
                new Game.Story.GroundMessages.FixedMessage
                {
                    floor = 2, spot = Game.Story.GroundMessages.Spot.PathRoom, pathIndex = 2, line = 1,
                    onRead = StoryImporter.Get("elden-4472-message"), onReadNeedsNote = 3,
                },
                new Game.Story.GroundMessages.FixedMessage
                {
                    floor = 3, spot = Game.Story.GroundMessages.Spot.BossDoor, line = 2,
                },
            };

        /// <summary>
        /// The Core's sequence (CoreSequence, on the StoryTriggers' object): the screen tear during the hijack, ASSIST's
        /// phase 2 with a fragment that won't run, the debug-port upload of his frog game after ASSIST.
        /// </summary>
        private static void BuildCoreSequence(Game.Story.StoryTriggers story, Game.Story.DialogueRunner runner)
        {
            UiTheme theme = UiFactory.Theme();
            // Under the dialogue box, over everything else.
            Canvas canvas = UiFactory.Canvas("CoreTear", DialogueUiBuilder.SortingOrder - 1, theme);
            RectTransform tear = UiFactory.Fill(canvas.transform, "Tear");
            UiFactory.Image(tear, new Color(0.02f, 0.02f, 0.04f, 1f), raycast: true);
            var group = tear.gameObject.AddComponent<CanvasGroup>();
            var bars = new List<RectTransform>();
            Color[] barColors = { theme.danger, theme.keyword, theme.text, theme.comment };
            for (int i = 0; i < 9; i++)
            {
                float y = -480f + i * 120f + (i % 3) * 17f;
                RectTransform bar = UiFactory.Rect(tear, $"Bar{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, y), new Vector2(1500f + (i % 4) * 260f, 10f + (i % 3) * 14f));
                Color c = barColors[i % barColors.Length];
                UiFactory.Image(bar, new Color(c.r, c.g, c.b, 0.55f));
                bars.Add(bar);
            }
            tear.gameObject.SetActive(false);

            // The debug port: a small terminal panel, top centre.
            var top = new Vector2(0.5f, 1f);
            RectTransform upload = UiFactory.Rect(canvas.transform, "DebugPort", top, top, top, new Vector2(0f, -120f), new Vector2(760f, 170f));
            UiFactory.Image(upload, theme.background, raycast: false);
            UiFactory.Label(UiFactory.Rect(upload, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -14f),
                new Vector2(-40f, 40f)), "// debug_port: open", theme.smallSize, theme.comment, TextAnchor.MiddleLeft);
            UiFactory.Label(UiFactory.Rect(upload, "File", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -56f),
                new Vector2(-40f, 40f)), "cp ~/old_laptop/frog_game /archive/ + note.txt", theme.bodySize, theme.text, TextAnchor.MiddleLeft);
            RectTransform track = UiFactory.Rect(upload, "Track", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(-40f, 18f));
            UiFactory.Image(track, theme.panel);
            RectTransform fill = UiFactory.Fill(track, "Fill");
            UiFactory.Image(fill, theme.win);
            fill.anchorMax = new Vector2(0f, 1f);
            UnityEngine.UI.Text done = UiFactory.Label(UiFactory.Rect(upload, "Done", Vector2.one, Vector2.one, Vector2.one, new Vector2(-20f, -14f),
                new Vector2(200f, 40f)), "done.", theme.smallSize, theme.win, TextAnchor.MiddleRight);
            done.gameObject.SetActive(false);
            upload.gameObject.SetActive(false);

            var core = story.gameObject.AddComponent<Game.Story.CoreSequence>();
            EditorAssetUtil.Set(core,
                ("runner", runner), ("audioManager", Object.FindAnyObjectByType<Game.Audio.AudioManager>()),
                ("hijack", StoryImporter.Get("level-3-intro")), ("tear", group), ("tearBars", bars),
                ("phase2", StoryImporter.Get("boss-assist-phase2")), ("phase2WithFragment", StoryImporter.Get("boss-assist-phase2-fragment")),
                ("outro", StoryImporter.Get("floor-3-3-outro")),
                ("upload", upload.gameObject), ("uploadFill", fill), ("uploadDone", done.gameObject));
        }

        /// <summary>Melinda at the Site of Lace in Limpgrave's landing room (MelindaGuide, on the StoryTriggers' object).</summary>
        private static void BuildMelinda(Game.Story.StoryTriggers story, Game.Story.DialogueRunner runner, FloorGenerator generator)
        {
            var site = new GameObject("SiteOfLace");
            var lace = new GameObject("Lace").AddComponent<SpriteRenderer>();
            lace.transform.SetParent(site.transform, false);
            lace.transform.localPosition = new Vector3(0.9f, -0.3f, 0f);
            ArtApplier.Paint(lace, "l2.lace");
            lace.sortingOrder = SortingOrders.Telegraphs;
            ArtApplier.Idle(lace.gameObject, Game.Art.IdleMotion.Kind.Pulse, Color.clear); // look pass 3: a gentle pulse
            var her = new GameObject("Melinda").AddComponent<SpriteRenderer>();
            her.transform.SetParent(site.transform, false);
            ArtApplier.Paint(her, "l2.melinda");
            her.sortingOrder = SortingOrders.Enemies - 1;
            her.gameObject.AddComponent<Game.Art.SpriteOutline>();
            site.SetActive(false);

            var guide = story.gameObject.AddComponent<Game.Story.MelindaGuide>();
            EditorAssetUtil.Set(guide,
                ("runner", runner), ("triggers", story), ("generator", generator), ("site", site),
                ("meet", StoryImporter.Get("melinda-meet")),
                ("floorLines", new List<DialogueData> { null, StoryImporter.Get("melinda-2-2"), StoryImporter.Get("melinda-2-3") }),
                ("beatWithoutHer", StoryImporter.Get("floor-2-3-outro")),
                ("beatWithHer", StoryImporter.Get("floor-2-3-outro-melinda")));
        }

        private static void BuildLevelUi(UiTheme theme, UpgradeManager upgradeManager)
        {
            UiFactory.EventSystem();
            PlaytestUiBuilder.BuildHud(theme);
            UpgradeScreen upgradeScreen = PlaytestUiBuilder.BuildUpgradeScreen(theme, upgradeManager);
            // Level select (#42): free picks for skipped levels, on the same upgrade screen.
            var freePicks = new GameObject("FreePicksGranter").AddComponent<FreePicksGranter>();
            EditorAssetUtil.Set(freePicks, ("screen", upgradeScreen));
            BuildScreen build = PlaytestUiBuilder.BuildBuildScreen(theme);
            // archive.index (the bestiary): unlocks as the run meets things, readable from the pause menu.
            Game.Meta.BestiaryData bestiary = Game.Meta.EditorTools.BestiaryBuilder.Build();
            EditorAssetUtil.Set(new GameObject("BestiaryTracker").AddComponent<Game.Meta.BestiaryTracker>(), ("bestiary", bestiary));
            PauseMenuBuilder.Build(theme, build, MetaAssetBuilder.Load(), StoryImporter.Get("controls"),
                bestiary: Game.Meta.EditorTools.BestiaryBuilder.BuildScreen(theme, bestiary)); // Esc (#51)
            // A death goes to sleep: the next work day, then the Hub (credits are already saved).
            RunEndScreen endScreen = PlaytestUiBuilder.BuildRunEndScreen(theme, System.IO.Path.GetFileNameWithoutExtension(TitleScenePath),
                System.IO.Path.GetFileNameWithoutExtension(MetaSceneBuilder.WorkplaceScenePath));
            // After ASSIST, continue() plays the ending (#49).
            EditorAssetUtil.Set(endScreen, ("endingScene", System.IO.Path.GetFileNameWithoutExtension(MetaSceneBuilder.EndingScenePath)));
        }

        private static Camera CreateCamera(Transform target, Color background)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; // the look's bloom / vignette / grading
            AddPixelPerfect(go, PixelPerfectWidth, PixelPerfectHeight);

            var follow = go.AddComponent<CameraFollow>();
            EditorAssetUtil.Set(follow, ("target", target), ("damping", 0.12f), ("aimLookAhead", 0.15f),
                ("moveLookAhead", 0.12f), ("maxMoveLookAhead", 1.2f), ("moveLookAheadSmoothing", 0.35f), // S8: lead the movement
                ("aimSource", target.GetComponent<PlayerAim>()));
            go.AddComponent<CameraRoomSnap>();
            // S8: tuned shake (noise wobble, quick falloff; small for hits, big for kills that matter).
            EditorAssetUtil.Set(go.AddComponent<ScreenShake>(),
                ("playerHit", new Vector2(0.3f, 0.22f)), ("enemyHit", new Vector2(0.04f, 0.06f)),
                ("enemyCritHit", new Vector2(0.1f, 0.08f)), ("enemyKilled", new Vector2(0.1f, 0.12f)),
                ("bossDefeated", new Vector2(0.75f, 0.9f)), ("frequency", 22f), ("falloffPower", 2f));
            return camera;
        }

        /// <summary>
        /// Pixel Perfect Camera (URP) for the 16 px art: renders at a whole multiple of width x height (4x at 1080p) and
        /// stretches that to the window, so the view is always the same 30 x 17 units (orthographic size 8.44, about the
        /// old 8.5) and pixels stay square. Only the world goes through it: the HUD and menus are Screen Space Overlay
        /// canvases, drawn on top at full resolution.
        /// </summary>
        public static void AddPixelPerfect(GameObject camera, int width, int height)
        {
            var ppc = camera.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = Game.Art.EditorTools.KenneyPack.PixelsPerUnit;
            ppc.refResolutionX = width;
            ppc.refResolutionY = height;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
        }

        public static Light2D CreateGlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
            return light;
        }

        /// <summary>
        /// The look's lights and post-processing (S8 item 8): a LevelLighting with a global Volume. The generator
        /// (optional) gets accent lights in its rooms.
        /// </summary>
        public static Game.Art.LevelLighting AddLighting(Game.Art.LevelLookData look, Light2D globalLight, FloorGenerator generator)
        {
            if (look == null)
                return null;
            var go = new GameObject("Lighting");
            var volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            var lighting = go.AddComponent<Game.Art.LevelLighting>();
            EditorAssetUtil.Set(lighting, ("look", look), ("globalLight", globalLight), ("volume", volume),
                ("generator", generator), ("unlitMaterial", LevelLookBuilder.UnlitMaterial));
            return lighting;
        }

        // ---------- Build settings ----------

        public static void SetBuildScenes(params string[] paths) => BuildChurnGuard.SetBuildScenesIfChanged(paths);
    }
}
