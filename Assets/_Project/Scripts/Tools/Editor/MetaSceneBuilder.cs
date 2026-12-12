using System.Collections.Generic;
using Game.Art.EditorTools;
using Game.Audio.EditorTools;
using Game.Core;
using Game.Hub;
using Game.LeetGrind;
using Game.LeetGrind.EditorTools;
using Game.Meta;
using Game.Meta.EditorTools;
using Game.Dungeon.EditorTools;
using Game.Story;
using Game.Story.EditorTools;
using Game.UI;
using Game.UI.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Builds the story / meta scenes for Build Playable Scenes, from placeholder shapes:
    ///   Opening.unity    night at his desk, the Java editor, the branch lines, "ASSIST, mute." (OpeningSequence);
    ///   Workplace.unity  Archive Division, floor 31: the first morning and the work days (WorkplaceSequence);
    ///   Hub.unity        his apartment: walk (WASD), desk starts a run, terminal sells permanent upgrades (HubDirector).
    /// Lines come from docs/story.md (StoryImporter). Numbers are layout only; tunables live on the components / assets.
    /// </summary>
    public static class MetaSceneBuilder
    {
        public const string OpeningScenePath = PlaytestSceneBuilder.ScenesFolder + "/Opening.unity";
        public const string HubScenePath = PlaytestSceneBuilder.ScenesFolder + "/Hub.unity";
        public const string WorkplaceScenePath = PlaytestSceneBuilder.ScenesFolder + "/Workplace.unity";
        public const string EndingScenePath = PlaytestSceneBuilder.ScenesFolder + "/Ending.unity";
        public const string EpilogueScenePath = PlaytestSceneBuilder.ScenesFolder + "/Epilogue.unity";

        private static readonly Color NightBackground = new Color(0.04f, 0.04f, 0.08f);
        private static readonly Color DataCenterGlow = new Color(1f, 0.55f, 0.18f);   // orange glow outside

        // ---------- Opening ----------

        public static void BuildOpening()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiTheme theme = UiFactory.Theme();
            ProgressionData progression = MetaAssetBuilder.Load();
            Camera(NightBackground, 5f);
            Look("Opening");

            OpeningRoom(); // S19 item 5: his apartment at night, in the Hub's style

            UiFactory.EventSystem();
            SoundBankBuilder.AddToScene(playMusic: false); // button clicks, dialogue blip (quiet story scenes: no music)
            Canvas canvas = UiFactory.Canvas("OpeningUi", 5, theme);
            RectTransform tintRect = UiFactory.Fill(canvas.transform, "Tint");
            Image tint = UiFactory.Image(tintRect, new Color(0.02f, 0.03f, 0.12f, 0.15f)); // OpeningSequence.nightTint sets it
            tint.raycastTarget = false;

            DialogueRunner runner = Game.Story.EditorTools.DialogueUiBuilder.Build(theme);
            ProblemCatalog catalog = LeetGrindSceneSetup.AddCatalog();
            CodingProblem threeSum = LeetGrindSceneSetup.DebugProblem(catalog);
            JavaEditorScreen editor = JavaEditorUiBuilder.Build(theme, threeSum);

            var opening = new GameObject("OpeningSequence").AddComponent<OpeningSequence>();
            EditorAssetUtil.Set(opening,
                ("runner", runner), ("editor", editor), ("problem", threeSum), ("progression", progression), ("tint", tint),
                ("intro", StoryImporter.Get("opening-intro")),
                ("passed", StoryImporter.Get("opening-passed")),
                ("failed", StoryImporter.Get("opening-failed")),
                ("gaveUp", StoryImporter.Get("opening-gave-up")),
                ("couldntRun", StoryImporter.Get("opening-couldnt-run")),
                ("mute", StoryImporter.Get("opening-mute")));

            BuildChurnGuard.SaveSceneIfChanged(scene, OpeningScenePath);
        }

        /// <summary>
        /// S19 item 5 (S18 playtest: "a flat blue rectangle on a brown bar"): his corner of the apartment at 11:48 PM, seen
        /// from behind his chair, in the Hub's style (Kenney 1-bit cells, the Hub's brick wall, its orange haze and the
        /// shared skyline). The big window with the city and the data centers' glow, curtains, the desk with the monitor
        /// showing code, him as a silhouette against it, a desk lamp, a floor lamp, a bookshelf, a poster, the bed's end, and
        /// a wall clock that says 11:48. Lit by the window, the monitor and the two lamps (the Opening look is dim).
        /// </summary>
        private static void OpeningRoom()
        {
            // Wall and floor.
            Tiled("Wall", "hub.wall", new Vector2(0f, 0.6f), new Vector2(18f, 8.8f), -30);
            Color seam = new Color(0.13f, 0.085f, 0.055f);
            Block("Floor", new Vector2(0f, -4.4f), new Vector2(18f, 1.3f), new Color(0.2f, 0.135f, 0.09f), -26);
            Block("FloorSeam0", new Vector2(0f, -4.15f), new Vector2(18f, 0.05f), seam, -25);
            Block("FloorSeam1", new Vector2(0f, -4.6f), new Vector2(18f, 0.05f), seam, -25);
            Block("Baseboard", new Vector2(0f, -3.78f), new Vector2(18f, 0.16f), new Color(0.12f, 0.08f, 0.06f), -24);

            // The window: the shared city (low, with sky above it and a strong glow), wooden frames, curtains on a rod.
            WorldSkyline("WindowSkyline", new Vector2(0f, -0.6f), width: 7.2f, height: 4.5f, unitsPerPixel: 0.008f, baseOrder: -22, seed: 9,
                glowBoost: 2.2f, glowReach: 1.4f);
            Color frame = new Color(0.3f, 0.21f, 0.14f);
            Block("WindowTop", new Vector2(0f, 3.95f), new Vector2(7.6f, 0.2f), frame, -12);
            Block("WindowSill", new Vector2(0f, -0.68f), new Vector2(8.1f, 0.22f), new Color(0.36f, 0.25f, 0.17f), -12);
            Block("WindowSillShadow", new Vector2(0f, -0.84f), new Vector2(7.9f, 0.1f), new Color(0.1f, 0.07f, 0.05f), -12);
            Block("WindowLeft", new Vector2(-3.7f, 1.65f), new Vector2(0.2f, 4.7f), frame, -12);
            Block("WindowRight", new Vector2(3.7f, 1.65f), new Vector2(0.2f, 4.7f), frame, -12);
            Block("WindowMullion", new Vector2(0f, 1.65f), new Vector2(0.1f, 4.5f), frame, -12);
            Block("WindowTransom", new Vector2(0f, 2.7f), new Vector2(7.2f, 0.1f), frame, -12);
            Color curtain = new Color(0.13f, 0.22f, 0.26f), fold = new Color(0.08f, 0.14f, 0.17f), brass = new Color(0.62f, 0.45f, 0.22f);
            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "Left" : "Right";
                Block($"Curtain{s}", new Vector2(side * 4.35f, 1.5f), new Vector2(1.15f, 5.2f), curtain, -11);
                for (int f = 0; f < 3; f++)
                    Block($"Curtain{s}Fold{f}", new Vector2(side * (3.98f + f * 0.3f), 1.5f), new Vector2(0.06f, 5.2f), fold, -10);
                Block($"Curtain{s}Tie", new Vector2(side * 4.3f, 0.4f), new Vector2(1.2f, 0.12f), brass, -10);
                Block($"CurtainRodEnd{s}", new Vector2(side * 4.95f, 4.2f), new Vector2(0.18f, 0.18f), new Color(0.45f, 0.37f, 0.28f), -9);
            }
            Block("CurtainRod", new Vector2(0f, 4.2f), new Vector2(9.8f, 0.08f), new Color(0.4f, 0.33f, 0.25f), -9);

            // Left: a bookshelf (seeded books), a plant on it, a poster.
            Block("Shelf", new Vector2(-7.3f, -1.3f), new Vector2(1.9f, 4.9f), new Color(0.3f, 0.2f, 0.13f), -8);
            Block("ShelfBack", new Vector2(-7.3f, -1.3f), new Vector2(1.65f, 4.7f), new Color(0.17f, 0.11f, 0.07f), -7);
            Color[] books =
            {
                new Color(0.55f, 0.22f, 0.2f), new Color(0.2f, 0.35f, 0.5f), new Color(0.62f, 0.5f, 0.25f),
                new Color(0.3f, 0.45f, 0.32f), new Color(0.45f, 0.3f, 0.5f), new Color(0.75f, 0.7f, 0.6f),
            };
            var random = new System.Random(46);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = -3.55f + shelf * 1.2f;
                Block($"ShelfBoard{shelf}", new Vector2(-7.3f, y), new Vector2(1.75f, 0.1f), new Color(0.36f, 0.25f, 0.16f), -6);
                float x = -8.05f;
                for (int b = 0; x < -6.75f; b++)
                {
                    float w = 0.12f + (float)random.NextDouble() * 0.1f, h = 0.55f + (float)random.NextDouble() * 0.35f;
                    Block($"Book{shelf}-{b}", new Vector2(x + w / 2f, y + 0.05f + h / 2f), new Vector2(w, h), books[random.Next(books.Length)], -5);
                    x += w + 0.02f;
                }
            }
            Cell("Plant", 5, 1, new Vector2(-7.3f, 1.62f), Vector2.one * 0.9f, new Color(0.36f, 0.5f, 0.42f), -5);
            Block("PosterFrame", new Vector2(-5.6f, 1.9f), new Vector2(1.15f, 1.55f), new Color(0.12f, 0.1f, 0.09f), -8);
            Block("Poster", new Vector2(-5.6f, 1.9f), new Vector2(1f, 1.4f), new Color(0.24f, 0.16f, 0.32f), -7);
            Cell("PosterArt", 2, 1, new Vector2(-5.6f, 2f), Vector2.one * 0.8f, new Color(0.95f, 0.6f, 0.3f), -6);
            Block("PosterTitle", new Vector2(-5.6f, 1.35f), new Vector2(0.7f, 0.08f), new Color(0.95f, 0.85f, 0.6f), -6);

            // Right: the wall clock at 11:48, a floor lamp, the end of the bed.
            var clock = new Vector2(5.9f, 2.9f);
            Cell("ClockRim", 14, 5, clock, Vector2.one * 1.05f, new Color(0.12f, 0.1f, 0.09f), -9);
            Cell("ClockFace", 14, 5, clock, Vector2.one * 0.9f, new Color(0.85f, 0.82f, 0.75f), -8);
            for (int t = 0; t < 12; t++)
                Block($"ClockTick{t}", clock + Hand(t * 30f, 0.36f), Vector2.one * 0.05f, new Color(0.3f, 0.26f, 0.24f), -7);
            Color hands = new Color(0.1f, 0.08f, 0.08f);
            Bar("ClockHour", clock, clock + Hand((11f + 48f / 60f) * 30f, 0.2f), 0.05f, hands, -7);
            Bar("ClockMinute", clock, clock + Hand(48f * 6f, 0.32f), 0.05f, hands, -7);
            Color lampMetal = new Color(0.22f, 0.22f, 0.25f), shade = new Color(1f, 0.8f, 0.5f), bulb = new Color(1f, 0.95f, 0.8f);
            Block("FloorLampBase", new Vector2(6f, -3.68f), new Vector2(0.8f, 0.1f), lampMetal, -4);
            Block("FloorLampPole", new Vector2(6f, -1.7f), new Vector2(0.08f, 3.9f), lampMetal, -4);
            for (int r = 0; r < 4; r++)
                Block($"FloorLampShade{r}", new Vector2(6f, 0.75f - r * 0.16f), new Vector2(0.55f + r * 0.17f, 0.16f), shade, -3);
            GameObject floorBulb = Block("FloorLampBulb", new Vector2(6f, 0.18f), new Vector2(0.7f, 0.04f), bulb, -2);
            Block("BedFrame", new Vector2(8.3f, -3.3f), new Vector2(2.4f, 0.9f), new Color(0.3f, 0.2f, 0.14f), -6);
            Block("Mattress", new Vector2(8.3f, -2.75f), new Vector2(2.4f, 0.3f), ArtApplier.TintOf("hub.bed"), -5);
            Block("Blanket", new Vector2(8.5f, -2.7f), new Vector2(2f, 0.42f), new Color(0.2f, 0.34f, 0.4f), -4);
            Block("Pillow", new Vector2(7.45f, -2.48f), new Vector2(0.7f, 0.25f), new Color(0.82f, 0.8f, 0.76f), -4);

            // The desk.
            Color desk = ArtApplier.TintOf("hub.desk"), deskDark = new Color(0.32f, 0.21f, 0.14f);
            Block("DeskTop", new Vector2(0.4f, -1.35f), new Vector2(7.4f, 0.28f), desk, 0);
            Block("DeskEdge", new Vector2(0.4f, -1.23f), new Vector2(7.4f, 0.05f), new Color(0.6f, 0.42f, 0.28f), 1);
            Block("DeskApron", new Vector2(0.4f, -1.64f), new Vector2(7f, 0.32f), deskDark, 0);
            Block("DeskLegLeft", new Vector2(-3.05f, -2.75f), new Vector2(0.22f, 2f), deskDark, 0);
            Block("DeskLegRight", new Vector2(3.85f, -2.75f), new Vector2(0.22f, 2f), deskDark, 0);
            Block("Drawers", new Vector2(3.05f, -2.6f), new Vector2(1.4f, 1.9f), new Color(0.38f, 0.25f, 0.17f), 0);
            for (int d = 0; d < 3; d++)
            {
                Block($"DrawerLine{d}", new Vector2(3.05f, -1.95f - d * 0.62f), new Vector2(1.3f, 0.04f), deskDark, 1);
                Block($"DrawerHandle{d}", new Vector2(3.05f, -2.2f - d * 0.62f), new Vector2(0.3f, 0.06f), new Color(0.7f, 0.6f, 0.45f), 1);
            }

            // The monitor: Three Sum's editor, lines of code in the editor's colours, a blinking-cursor block.
            Color plastic = new Color(0.13f, 0.13f, 0.15f);
            Block("MonitorBase", new Vector2(0.6f, -1.15f), new Vector2(0.9f, 0.1f), plastic, 2);
            Block("MonitorNeck", new Vector2(0.6f, -0.95f), new Vector2(0.16f, 0.4f), plastic, 2);
            Block("Monitor", new Vector2(0.6f, 0.05f), new Vector2(3f, 1.9f), new Color(0.1f, 0.1f, 0.12f), 2);
            GameObject screen = Block("Screen", new Vector2(0.6f, 0.1f), new Vector2(2.7f, 1.6f), new Color(0.06f, 0.12f, 0.24f), 3);
            Block("ScreenTitleBar", new Vector2(0.6f, 0.83f), new Vector2(2.7f, 0.14f), new Color(0.18f, 0.3f, 0.5f), 4);
            Color[] code =
            {
                new Color(0.95f, 0.5f, 0.75f), new Color(0.5f, 0.8f, 1f), new Color(0.85f, 0.9f, 1f), new Color(0.5f, 0.85f, 0.55f),
            };
            var codeRandom = new System.Random(1148);
            float cursorX = 0f;
            for (int line = 0; line < 8; line++)
            {
                float y = 0.62f - line * 0.16f;
                Block($"Gutter{line}", new Vector2(-0.62f, y), new Vector2(0.08f, 0.05f), new Color(0.3f, 0.38f, 0.5f), 4);
                float x = -0.45f + (line % 3) * 0.15f; // indents
                int segments = 1 + codeRandom.Next(3);
                for (int seg = 0; seg < segments; seg++)
                {
                    float w = 0.15f + (float)codeRandom.NextDouble() * 0.45f;
                    if (x + w > 1.85f)
                        break;
                    Block($"Code{line}-{seg}", new Vector2(x + w / 2f, y), new Vector2(w, 0.06f), code[codeRandom.Next(code.Length)], 4);
                    x += w + 0.08f;
                }
                cursorX = x;
            }
            GameObject cursor = Block("Cursor", new Vector2(cursorX + 0.05f, 0.62f - 7 * 0.16f), new Vector2(0.06f, 0.12f), new Color(0.7f, 1f, 1f), 5);
            Block("StickyNote", new Vector2(1.95f, 0.78f), new Vector2(0.24f, 0.24f), new Color(0.95f, 0.85f, 0.35f), 5);
            Block("Keyboard", new Vector2(0.25f, -1.16f), new Vector2(1.7f, 0.1f), new Color(0.2f, 0.2f, 0.23f), 5);
            Block("Mouse", new Vector2(1.4f, -1.17f), new Vector2(0.22f, 0.08f), new Color(0.2f, 0.2f, 0.23f), 5);
            Color mug = new Color(0.75f, 0.3f, 0.25f);
            Block("Mug", new Vector2(2.4f, -1.02f), new Vector2(0.26f, 0.34f), mug, 3);
            Block("MugHandle", new Vector2(2.58f, -1f), new Vector2(0.08f, 0.16f), mug, 3);
            for (int i = 0; i < 3; i++)
                Block($"DeskBook{i}", new Vector2(3.35f + i * 0.03f, -1.13f + i * 0.1f), new Vector2(0.9f - i * 0.1f, 0.1f), books[(i * 2 + 1) % books.Length], 3);

            // The desk lamp, bent toward the keyboard.
            Block("DeskLampBase", new Vector2(-2.4f, -1.16f), new Vector2(0.6f, 0.1f), lampMetal, 3);
            Bar("DeskLampArm", new Vector2(-2.4f, -1.1f), new Vector2(-2f, -0.05f), 0.07f, lampMetal, 3);
            Bar("DeskLampArm2", new Vector2(-2f, -0.05f), new Vector2(-1.6f, 0.2f), 0.07f, lampMetal, 3);
            for (int r = 0; r < 3; r++)
                Block($"DeskLampShade{r}", new Vector2(-1.5f, 0.22f - r * 0.12f), new Vector2(0.22f + r * 0.16f, 0.12f), new Color(0.95f, 0.75f, 0.4f), 4);
            GameObject deskBulb = Block("DeskLampBulb", new Vector2(-1.5f, -0.08f), new Vector2(0.5f, 0.04f), bulb, 5);

            // Him from behind in his chair: a silhouette against the screen.
            GameObject him = Prop("Him", "player.body", new Vector2(0.6f, -1.55f), 2.3f, 7);
            him.GetComponent<SpriteRenderer>().color = new Color(0.07f, 0.06f, 0.09f);
            Color chair = new Color(0.1f, 0.09f, 0.12f);
            Block("ChairBack", new Vector2(0.6f, -2.55f), new Vector2(1.4f, 1.05f), chair, 8);
            Block("ChairPost", new Vector2(0.6f, -3.3f), new Vector2(0.12f, 0.6f), chair, 8);
            Block("ChairBase", new Vector2(0.6f, -3.62f), new Vector2(1.2f, 0.08f), chair, 8);
            for (int w = -1; w <= 1; w++)
                Block($"ChairWheel{w + 1}", new Vector2(0.6f + w * 0.5f, -3.72f), Vector2.one * 0.12f, chair, 8);

            Block("Haze", Vector2.zero, new Vector2(18f, 10f), ArtApplier.TintOf("hub.haze"), 30); // the Hub's orange haze

            // Light: the city's glow through the window, the monitor, the two lamps. The screen and bulbs breathe.
            PointLight("WindowGlow", new Vector2(0f, 0.2f), new Color(1f, 0.55f, 0.2f), 6f, 0.9f);
            PointLight("MonitorLight", new Vector2(0.6f, 0.1f), new Color(0.45f, 0.75f, 1f), 4.2f, 1.2f);
            PointLight("DeskLampLight", new Vector2(-1.4f, -0.4f), new Color(1f, 0.75f, 0.45f), 3f, 1.1f);
            PointLight("FloorLampLight", new Vector2(6f, 0f), new Color(1f, 0.7f, 0.38f), 4.5f, 0.9f);
            ArtApplier.Idle(screen, Game.Art.IdleMotion.Kind.Glow, new Color(0.55f, 0.85f, 1f, 0.8f));
            ArtApplier.Idle(cursor, Game.Art.IdleMotion.Kind.Pulse, Color.clear);
            ArtApplier.Idle(deskBulb, Game.Art.IdleMotion.Kind.Glow, new Color(1f, 0.85f, 0.55f, 0.8f), 0.8f);
            ArtApplier.Idle(floorBulb, Game.Art.IdleMotion.Kind.Glow, new Color(1f, 0.85f, 0.55f, 0.8f), 1.2f);
        }

        /// <summary>A clock hand's tip: angle in degrees clockwise from 12.</summary>
        private static Vector2 Hand(float degrees, float length) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * length;

        /// <summary>A solid Kenney cell stretched to size (world units), tinted.</summary>
        private static GameObject Block(string name, Vector2 position, Vector2 size, Color tint, int order) =>
            Cell(name, 8, 5, position, size, tint, order);

        /// <summary>A solid bar from one point to another, thickness units across.</summary>
        private static GameObject Bar(string name, Vector2 from, Vector2 to, float thickness, Color tint, int order)
        {
            Vector2 d = to - from;
            GameObject go = Block(name, (from + to) / 2f, new Vector2(d.magnitude, thickness), tint, order);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return go;
        }

        // ---------- Workplace (script v2) ----------

        /// <summary>Desk positions of the office's rows (world units); his is HisDesk, the empty one two down is EmptyDesk.</summary>
        private static readonly Vector2[] Desks =
        {
            new Vector2(-5.4f, 1.2f), new Vector2(-2.7f, 1.2f), new Vector2(0f, 1.2f), new Vector2(2.7f, 1.2f), new Vector2(5.4f, 1.2f),
            new Vector2(-5.4f, -1.3f), new Vector2(-2.7f, -1.3f), new Vector2(0f, -1.3f), new Vector2(2.7f, -1.3f), new Vector2(5.4f, -1.3f),
        };
        private const int HisDesk = 6, EmptyDesk = 8;

        public static void BuildWorkplace()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiTheme theme = UiFactory.Theme();
            ProgressionData progression = MetaAssetBuilder.Load();
            Camera(ArtApplier.TintOf("work.void"), 5.5f, pixelPerfect: true);
            Look("Workplace");
            OfficeLights(Vector2.zero, new Color(0.85f, 0.93f, 1f));

            List<GameObject> chairs = Office(Vector2.zero, "");
            GameObject emptyChair = chairs[EmptyDesk]; // two desks down from his: nobody sits here
            for (int i = 0; i < Desks.Length; i++)
            {
                Vector2 at = Desks[i] + new Vector2(0f, -0.75f);
                if (i == HisDesk)
                    Prop("Him", "player.body", at, 1f, 3);
                else if (i != EmptyDesk)
                    Prop($"Coworker{i}", "work.coworker", at, 1f, 3);
            }

            UiFactory.EventSystem();
            SoundBankBuilder.AddToScene(playMusic: false); // quiet: offices are silent
            Canvas canvas = UiFactory.Canvas("WorkplaceUi", 5, theme);
            var center = new Vector2(0.5f, 0.5f);
            // His monitor, close up: the archived game's title flickers on when he opens a file (first morning).
            RectTransform monitor = UiFactory.Rect(canvas.transform, "MonitorTitle", center, center, center, new Vector2(0f, 170f),
                new Vector2(900f, 360f));
            UiFactory.Image(monitor, new Color(0.03f, 0.02f, 0.05f, 0.96f));
            var monitorGroup = monitor.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Label(UiFactory.Rect(monitor, "Title", center, center, center, new Vector2(0f, 30f), new Vector2(860f, 140f)),
                "CYBERJUNK 2177", theme.titleSize - 30, ArtApplier.TintOf("l1.enemy.melee"), TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Label(UiFactory.Rect(monitor, "Path", center, center, center, new Vector2(0f, -100f), new Vector2(860f, 50f)),
                "archive/cyberjunk_2177", theme.bodySize, theme.comment, TextAnchor.MiddleCenter);
            monitorGroup.alpha = 0f;
            Text skip = UiFactory.Label(
                UiFactory.Rect(canvas.transform, "SkipHint", Vector2.one, Vector2.one, Vector2.one, new Vector2(-30f, -24f), new Vector2(400f, 40f)),
                "// [Esc] skip", theme.smallSize, theme.comment, TextAnchor.UpperRight);
            skip.gameObject.SetActive(false);

            DialogueRunner runner = Game.Story.EditorTools.DialogueUiBuilder.Build(theme);
            var work = new GameObject("WorkplaceSequence").AddComponent<WorkplaceSequence>();
            EditorAssetUtil.Set(work,
                ("runner", runner), ("progression", progression), ("monitorTitle", monitorGroup), ("skipHint", skip.gameObject),
                ("emptyChair", emptyChair),
                ("firstMorning", StoryImporter.Get("work-first-morning")),
                ("firstArchive", StoryImporter.Get("work-first-archive")),
                ("nextDayCard", StoryImporter.Get("work-next-day")),
                ("details", StoryImporter.GetAll("work-detail-train", "work-detail-lunch", "work-detail-screen", "work-detail-desk")),
                ("laterDetail", StoryImporter.Get("work-detail-dragon")),
                ("tiers", WorkTiers()),
                ("coreDeathLine", StoryImporter.Get("work-after-core-death")),
                ("emptyChairCard", StoryImporter.Get("work-empty-chair")));

            BuildChurnGuard.SaveSceneIfChanged(scene, WorkplaceScenePath);
        }

        /// <summary>
        /// The office of Archive Division, floor 31, around origin: carpet, a wall of windows (pale sky, the data centers by
        /// day), rows of identical desks with monitors and chairs. Returns the chairs, desk by desk (Desks).
        /// </summary>
        private static List<GameObject> Office(Vector2 origin, string prefix)
        {
            var size = new Vector2(16f, 9f);
            Tiled(prefix + "Floor", "work.floor", origin + new Vector2(0f, -0.5f), size, -10);
            Shape(prefix + "Sky", PlaceholderShape.Square, origin + new Vector2(0f, 4.3f), new Vector2(size.x, 1.6f), ArtApplier.TintOf("work.sky"), SortingOrders.Walls);
            for (int i = 0; i < 9; i++)
                Prop($"{prefix}DataCenter{i}", "work.skyline", origin + new Vector2(-7.2f + i * 1.8f, 4.0f + (i % 3) * 0.12f), 0.9f, SortingOrders.Walls + 1);
            Tiled(prefix + "Windows", "work.window", origin + new Vector2(0f, 4.3f), new Vector2(size.x, 1.6f), SortingOrders.Walls + 2);
            Tiled(prefix + "WallBottom", "work.wall", origin + new Vector2(0f, -5.4f), new Vector2(size.x + 2f, 1f), SortingOrders.Walls);
            Tiled(prefix + "WallLeft", "work.wall", origin + new Vector2(-8.5f, -0.5f), new Vector2(1f, size.y), SortingOrders.Walls);
            Tiled(prefix + "WallRight", "work.wall", origin + new Vector2(8.5f, -0.5f), new Vector2(1f, size.y), SortingOrders.Walls);
            Prop(prefix + "WallScreen", "work.screen", origin + new Vector2(6.6f, 3.0f), 1.3f, SortingOrders.Walls + 3);
            Prop(prefix + "PlantLeft", "work.plant", origin + new Vector2(-7.4f, 3.0f), 1.1f, 2);
            Prop(prefix + "PlantRight", "work.plant", origin + new Vector2(7.4f, -4.2f), 1.1f, 2);
            for (int i = 0; i < 3; i++)
                Prop($"{prefix}Cabinet{i}", "work.cabinet", origin + new Vector2(-7.4f, -0.6f - i * 1.1f), 1f, 1);
            var chairs = new List<GameObject>();
            for (int i = 0; i < Desks.Length; i++)
            {
                Vector2 at = origin + Desks[i];
                Prop($"{prefix}Desk{i}", "work.desk", at, 1.6f, 0);
                Prop($"{prefix}Monitor{i}", "work.monitor", at + new Vector2(0f, 0.45f), 0.9f, 1);
                chairs.Add(Prop($"{prefix}Chair{i}", "work.chair", at + new Vector2(0f, -0.85f), 0.9f, 1));
            }
            return chairs;
        }

        /// <summary>
        /// ASSIST's work-day lines by tier (script v2): polite for runs 1-3, firm from run 4 or once a run reaches Elden
        /// Necklace, threatening from run 8 or once a run reaches the Core.
        /// </summary>
        private static List<WorkplaceSequence.WorkTier> WorkTiers() => new List<WorkplaceSequence.WorkTier>
        {
            new WorkplaceSequence.WorkTier
            {
                name = "polite", minRuns = 0, minLevel = 0,
                lines = StoryImporter.GetAll("work-polite-1", "work-polite-2", "work-polite-3"),
            },
            new WorkplaceSequence.WorkTier
            {
                name = "firm", minRuns = 4, minLevel = 2,
                lines = StoryImporter.GetAll("work-firm-1", "work-firm-2", "work-firm-3"),
            },
            new WorkplaceSequence.WorkTier
            {
                name = "threatening", minRuns = 8, minLevel = 3,
                lines = StoryImporter.GetAll("work-threat-1", "work-threat-2", "work-threat-3"),
            },
        };

        // ---------- Hub ----------

        public static void BuildHub()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiTheme theme = UiFactory.Theme();
            ProgressionData progression = MetaAssetBuilder.Load();
            Camera(ArtApplier.TintOf("hub.void"), 5.5f, pixelPerfect: true);
            Look("Hub");
            PointLight("WindowGlow", new Vector2(0f, 4f), new Color(1f, 0.55f, 0.2f), 7f, 1.1f);
            PointLight("DeskScreenLight", new Vector2(-4.8f, 2.9f), new Color(0.45f, 0.75f, 1f), 2.2f, 0.8f);
            PointLight("LeetGrindLight", new Vector2(-5.2f, -2.2f), new Color(0.45f, 0.75f, 1f), 1.8f, 0.6f);
            PointLight("TerminalLight", new Vector2(4.8f, 2.6f), new Color(0.4f, 0.9f, 0.6f), 1.8f, 0.6f);
            // Look pass 2: a warm lamp by the bed and a small light on every thing he can use, so they read at a glance.
            PointLight("FloorLampLight", new Vector2(3.4f, -1.6f), new Color(1f, 0.7f, 0.38f), 4.5f, 1.15f);
            PointLight("DeskLampLight", new Vector2(-3.6f, 3f), new Color(1f, 0.75f, 0.45f), 2.2f, 0.7f);
            PointLight("LaptopLight", new Vector2(-2.2f, -3f), new Color(0.6f, 0.8f, 1f), 1.5f, 0.7f);
            PointLight("FridgeLight", new Vector2(6.1f, 1.1f), new Color(0.85f, 0.92f, 1f), 1.6f, 0.6f);

            // The apartment: 14 x 8 floor, walls with colliders, a window strip with the data centers glowing orange.
            // Sprites and tints come from the art library (docs/art.md); the floor and walls are tiled, not stretched.
            var size = new Vector2(14f, 8f);
            Floorboards(size);
            Rug(new Vector2(0f, -0.9f), new Vector2(4.6f, 2.8f));
            Wall("WallTop", new Vector2(0f, size.y / 2f + 0.5f), new Vector2(size.x + 2f, 1f));
            Wall("WallBottom", new Vector2(0f, -size.y / 2f - 0.5f), new Vector2(size.x + 2f, 1f));
            Wall("WallLeft", new Vector2(-size.x / 2f - 0.5f, 0f), new Vector2(1f, size.y));
            Wall("WallRight", new Vector2(size.x / 2f + 0.5f, 0f), new Vector2(1f, size.y));
            // The window in the top wall: the shared skyline (look pass 2: the same city as the title and the walk-out), the
            // window frames over it.
            // S10: the strip read nearly black. The buildings filled the whole 1-unit strip in front of the glow, and the
            // tiled window sprite (a block across each pane's top half) hid most of what was left. Now the city is drawn
            // smaller (low silhouettes, sky above them), the orange glow is stronger and reaches the top, and the frames
            // are thin bars: a sill top and bottom and a mullion every two units.
            WorldSkyline("WindowSkyline", new Vector2(0f, 4f), width: 8f, height: 1f, unitsPerPixel: 0.0035f, baseOrder: SortingOrders.Walls + 1, seed: 3,
                glowBoost: 2.6f, glowReach: 1.7f);
            Color frame = ArtApplier.TintOf("hub.window");
            Cell("WindowSillTop", 8, 5, new Vector2(0f, 4.96f), new Vector2(8f, 0.08f), frame, SortingOrders.Walls + 6);
            Cell("WindowSillBottom", 8, 5, new Vector2(0f, 4.04f), new Vector2(8f, 0.08f), frame, SortingOrders.Walls + 6);
            for (int m = -2; m <= 2; m++)
                Cell($"WindowMullion{m + 3}", 8, 5, new Vector2(m * 2f, 4.5f), new Vector2(0.08f, 1f), frame, SortingOrders.Walls + 6);
            Shape("Haze", PlaceholderShape.Square, Vector2.zero, size, ArtApplier.TintOf("hub.haze"), 30); // orange haze over everything
            Prop("Bed", "hub.bed", new Vector2(5.2f, -2.4f), 2f, -5);
            Cell("FloorLamp", 12, 13, new Vector2(3.4f, -2.3f), Vector2.one * 1.1f, new Color(1f, 0.85f, 0.55f), -4); // no collider
            Cell("FloorLampShade", 8, 5, new Vector2(3.4f, -1.75f), new Vector2(0.55f, 0.18f), new Color(1f, 0.78f, 0.45f), -3);

            HubInteractable desk = Interactable("Desk", "hub.desk", new Vector2(-4.8f, 2.4f), 2f, "[E] desk.open();");
            GameObject deskScreen = Prop("DeskScreen", "hub.monitor", new Vector2(-4.8f, 2.9f), 1.2f, 1);
            HubInteractable terminal = Interactable("Terminal", "hub.terminal", new Vector2(4.8f, 2.6f), 2f, "[E] terminal.upgrades();");
            HubInteractable leetGrind = Interactable("LeetGrindStation", "hub.monitor", new Vector2(-5.2f, -2.2f), 1.6f, "[E] leetgrind.open();");
            List<ApartmentObject> apartment = BuildApartment();
            // Look pass 3 item 7: the things he can use breathe a soft glow (screens a cool one); the fridge drawing sways.
            Color screen = new Color(0.55f, 0.85f, 1f, 0.8f);
            ArtApplier.Idle(deskScreen, Game.Art.IdleMotion.Kind.Glow, screen);
            ArtApplier.Idle(terminal.transform.parent.gameObject, Game.Art.IdleMotion.Kind.Glow, screen, 0.8f);
            ArtApplier.Idle(leetGrind.transform.parent.gameObject, Game.Art.IdleMotion.Kind.Glow, screen, 0.8f);
            foreach (ApartmentObject thing in apartment)
            {
                if (thing.GetComponent<SpriteRenderer>() == null)
                    continue; // the window: no sprite of its own
                if (thing.name == "FridgeDrawing")
                    ArtApplier.Idle(thing.gameObject, Game.Art.IdleMotion.Kind.Sway, Color.clear, 1.5f);
                else if (thing.name != "Fridge")
                    ArtApplier.Idle(thing.gameObject, Game.Art.IdleMotion.Kind.Glow,
                        thing.name.StartsWith("Laptop") ? screen : new Color(1f, 0.88f, 0.6f, 0.7f), 0.8f);
            }

            // Him.
            GameObject him = Prop("Him", "player.body", new Vector2(0f, -1.5f), 1f, SortingOrders.Player);
            him.AddComponent<Game.Art.SpriteOutline>();
            var body = him.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            him.AddComponent<BoxCollider2D>().size = new Vector2(0.75f, 0.9f);
            him.AddComponent<HubWalker>();

            // UI.
            UiFactory.EventSystem();
            SoundBankBuilder.AddToScene(playMusic: false); // button clicks, dialogue blip (quiet story scenes: no music)
            Canvas canvas = UiFactory.Canvas("HubUi", PlaytestUiBuilder.HudOrder, theme);
            RectTransform creditsPanel = UiFactory.Panel(canvas.transform, "CreditsPanel", new Vector2(0f, 1f), new Vector2(20f, -20f),
                vertical: true, TextAnchor.UpperLeft, theme);
            Text credits = UiFactory.LayoutLabel(creditsPanel, "CreditsText", "credits = 0;", theme.bodySize, theme.function, TextAnchor.UpperLeft);
            UiFactory.LayoutLabel(creditsPanel, "Hint", "// WASD to move, E to use, Esc for menu", theme.smallSize, theme.comment, TextAnchor.UpperLeft);
            // S22: the objective line until the desk is opened once (DeskHint, text from docs/story.md).
            Text deskHintText = UiFactory.LayoutLabel(creditsPanel, "DeskHint", "", theme.smallSize, theme.function, TextAnchor.UpperLeft);
            deskHintText.gameObject.SetActive(false);
            RectTransform promptPanel = UiFactory.Panel(canvas.transform, "PromptPanel", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                vertical: false, TextAnchor.MiddleCenter, theme);
            Text prompt = UiFactory.LayoutLabel(promptPanel, "PromptText", "[E] use", theme.bodySize, theme.text, TextAnchor.MiddleCenter);
            promptPanel.gameObject.SetActive(false);

            DialogueRunner runner = Game.Story.EditorTools.DialogueUiBuilder.Build(theme);
            UpgradeShopScreen shop = BuildShop(theme, progression, runner);
            // Esc: resume, controls, settings, quit to title (no build screen or quit to hub here).
            BestiaryScreen bestiary = BestiaryBuilder.BuildScreen(theme, BestiaryBuilder.Build()); // archive.index: desk and menu
            PauseMenuBuilder.Build(theme, null, progression, StoryImporter.Get("controls"), inHub: true, bestiary: bestiary);
            BuildLevelSelect(theme, out GameObject levelSelect, out List<Button> levelButtons, out Button back, out Text note);
            DeskMenu deskMenu = BuildDeskMenu(theme, runner, bestiary);
            ProblemCatalog catalog = LeetGrindSceneSetup.AddCatalog();
            JavaEditorScreen editor = JavaEditorUiBuilder.Build(theme, LeetGrindSceneSetup.DebugProblem(catalog));
            LeetGrindTerminalScreen leetGrindScreen = BuildLeetGrind(theme, catalog, editor);

            var director = new GameObject("HubDirector").AddComponent<HubDirector>();
            EditorAssetUtil.Set(director,
                ("progression", progression), ("runner", runner), ("desk", desk), ("terminal", terminal), ("shop", shop),
                ("deskMenu", deskMenu), ("leetGrind", leetGrind), ("leetGrindScreen", leetGrindScreen),
                ("promptPanel", promptPanel.gameObject), ("promptText", prompt), ("creditsText", credits),
                ("levelSelect", levelSelect), ("levelButtons", levelButtons), ("levelSelectBack", back), ("levelSelectNote", note),
                ("firstEvening", StoryImporter.Get("hub-first-evening")),
                ("evening", StoryImporter.Get("hub-evening")),
                ("apartment", apartment), ("assistLeetGrind", StoryImporter.Get("hub-assist-leetgrind")));
            var deskHint = canvas.gameObject.AddComponent<DeskHint>(); // S22
            EditorAssetUtil.Set(deskHint, ("hint", StoryImporter.Get("hub-desk-hint")),
                ("gamepadHint", StoryImporter.Get("hub-desk-hint-gamepad")), ("hintText", deskHintText), ("deskMenu", deskMenu));

            BuildChurnGuard.SaveSceneIfChanged(scene, HubScenePath);
        }

        private static UpgradeShopScreen BuildShop(UiTheme theme, ProgressionData progression, DialogueRunner runner)
        {
            Canvas canvas = UiFactory.Canvas("UpgradeShop", PlaytestUiBuilder.MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1300f, 860f));
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  terminal://permanent_upgrades", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            Text credits = UiFactory.Label(
                UiFactory.Rect(window, "Credits", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f), new Vector2(50f, -70f), new Vector2(-100f, 50f)),
                "credits = 0;", theme.bodySize, theme.function, TextAnchor.MiddleLeft);

            var texts = new List<Text>();
            var buttons = new List<Button>();
            int rows = Mathf.Max(5, progression != null ? progression.PermanentUpgrades.Count : 5);
            const float rowHeight = 112f;
            for (int i = 0; i < rows; i++)
            {
                RectTransform row = UiFactory.Rect(window, $"Row{i}", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                    new Vector2(0f, -140f - i * (rowHeight + 10f)), new Vector2(-80f, rowHeight));
                UiFactory.Image(row, theme.panel);
                Text text = UiFactory.Label(
                    UiFactory.Rect(row, "Text", Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(-300f, -16f)),
                    "", theme.smallSize + 2, theme.text, TextAnchor.MiddleLeft);
                texts.Add(text);
                Button buy = UiFactory.Button(row, "BuyButton", "buy();", new Vector2(1f, 0.5f), new Vector2(-130f, 0f),
                    new Vector2(220f, 70f), theme, theme.bodySize);
                buy.GetComponentInChildren<Text>().color = theme.function;
                buttons.Add(buy);
            }
            Button close = UiFactory.Button(window, "CloseButton", "< close  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 50f),
                new Vector2(360f, 64f), theme);

            var shop = canvas.gameObject.AddComponent<UpgradeShopScreen>();
            EditorAssetUtil.Set(shop,
                ("root", screen.gameObject), ("progression", progression), ("rowTexts", texts), ("rowButtons", buttons),
                ("creditsText", credits), ("closeButton", close), ("runner", runner),
                ("buyLines", StoryImporter.GetAll("shop-buy-meta-max-hp", "shop-buy-meta-damage", "shop-buy-meta-dash",
                    "shop-buy-meta-flask", "shop-buy-meta-reroll")),
                ("firstPurchase", StoryImporter.Get("shop-first-purchase")));
            screen.gameObject.SetActive(false);
            return shop;
        }


        /// <summary>A Hub window: dark overlay, a centred window of the given size with a tab bar. Returns the window.</summary>
        private static RectTransform HubWindow(UiTheme theme, string canvasName, string tab, Vector2 size, out GameObject root)
        {
            Canvas canvas = UiFactory.Canvas(canvasName, PlaytestUiBuilder.MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, size);
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  " + tab, theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            root = screen.gameObject;
            return window;
        }

        /// <summary>The desk (E): start_run(), Employee 4472's notes (a list on the left, the note on the right), close.</summary>
        private static DeskMenu BuildDeskMenu(UiTheme theme, DialogueRunner runner, BestiaryScreen bestiary)
        {
            DialogueData notes = StoryImporter.Get("notes-4472");

            // The notes.
            RectTransform notesWindow = HubWindow(theme, "DeskNotes", "desk://notes_4472/", new Vector2(1500f, 860f), out GameObject notesRoot);
            var entries = new List<Button>();
            int count = Mathf.Max(9, notes != null ? notes.Lines.Count : 9);
            for (int i = 0; i < count; i++)
            {
                Button b = UiFactory.Button(notesWindow, $"Note{i + 1}", $"note_{i + 1}.txt", new Vector2(0f, 1f),
                    new Vector2(250f, -120f - i * 66f), new Vector2(420f, 58f), theme, theme.smallSize + 2, TextAnchor.MiddleLeft);
                b.GetComponentInChildren<Text>().color = theme.function;
                entries.Add(b);
            }
            Text countText = UiFactory.Label(
                UiFactory.Rect(notesWindow, "Count", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(420f, 50f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleLeft);
            RectTransform page = UiFactory.Rect(notesWindow, "Page", new Vector2(0f, 0f), Vector2.one, new Vector2(1f, 0.5f),
                new Vector2(-40f, 10f), new Vector2(-540f, -200f));
            UiFactory.Image(page, theme.panel);
            Text speaker = UiFactory.Label(
                UiFactory.Rect(page, "Speaker", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-60f, 50f)),
                "", theme.bodySize, theme.keyword, TextAnchor.UpperLeft, FontStyle.Bold);
            Text body = UiFactory.Label(
                UiFactory.Rect(page, "Body", Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(-60f, -120f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            body.lineSpacing = 1.15f;
            Button notesBack = UiFactory.Button(notesWindow, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(200f, 60f),
                new Vector2(360f, 64f), theme);
            var notesScreen = notesRoot.transform.parent.gameObject.AddComponent<NotesScreen>();
            EditorAssetUtil.Set(notesScreen,
                ("root", notesRoot), ("notes", notes), ("entryButtons", entries), ("countText", countText),
                ("speakerText", speaker), ("bodyText", body), ("backButton", notesBack));
            notesRoot.SetActive(false);

            // The menu.
            RectTransform window = HubWindow(theme, "DeskMenu", "desk://", new Vector2(1000f, 620f), out GameObject root);
            Button start = UiFactory.Button(window, "StartRunButton", "> start_run();", new Vector2(0.5f, 1f), new Vector2(0f, -140f),
                new Vector2(800f, 80f), theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
            start.GetComponentInChildren<Text>().color = theme.function;
            Button notesButton = UiFactory.Button(window, "NotesButton", "> notes_4472/", new Vector2(0.5f, 1f), new Vector2(0f, -240f),
                new Vector2(800f, 80f), theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
            notesButton.GetComponentInChildren<Text>().color = theme.function;
            Button archive = UiFactory.Button(window, "ArchiveButton", "> archive.index();", new Vector2(0.5f, 1f), new Vector2(0f, -340f),
                new Vector2(800f, 80f), theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
            archive.GetComponentInChildren<Text>().color = theme.function;
            Button heatButton = UiFactory.Button(window, "HeatButton", "> heat.config();", new Vector2(0.5f, 1f), new Vector2(0f, -440f),
                new Vector2(800f, 80f), theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
            heatButton.GetComponentInChildren<Text>().color = theme.function;
            Button close = UiFactory.Button(window, "CloseButton", "< close  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);
            var menu = root.transform.parent.gameObject.AddComponent<DeskMenu>();
            EditorAssetUtil.Set(menu,
                ("root", root), ("startRunButton", start), ("notesButton", notesButton), ("closeButton", close),
                ("notesScreen", notesScreen), ("runner", runner), ("archiveButton", archive), ("bestiary", bestiary),
                ("heatButton", heatButton), ("heatScreen", BuildHeatScreen(theme)));
            root.SetActive(false);
            return menu;
        }

        /// <summary>heat.config() (stretch #9): one toggle row per Heat modifier, the total bonus, back.</summary>
        private static HeatScreen BuildHeatScreen(UiTheme theme)
        {
            HeatData heat = Game.Meta.EditorTools.HeatBuilder.Build();
            RectTransform window = HubWindow(theme, "DeskHeat", "desk://heat.config", new Vector2(1600f, 820f), out GameObject root);
            UiFactory.Label(
                UiFactory.Rect(window, "Intro", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(-100f, 50f)),
                "<color=#6A9955>// harder runs, more credits. click a line to switch it. saved for every run until you switch it off.</color>",
                theme.smallSize + 2, theme.text, TextAnchor.MiddleLeft);
            var rows = new List<Button>();
            int count = Mathf.Max(6, heat != null ? heat.Modifiers.Count : 0);
            for (int i = 0; i < count; i++)
            {
                Button b = UiFactory.Button(window, $"Heat{i + 1}", "", new Vector2(0.5f, 1f), new Vector2(0f, -170f - i * 84f),
                    new Vector2(1480f, 74f), theme, theme.smallSize + 2, TextAnchor.MiddleLeft);
                b.GetComponentInChildren<Text>().color = theme.function;
                rows.Add(b);
            }
            Text total = UiFactory.Label(
                UiFactory.Rect(window, "Total", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(-100f, 44f)),
                "", theme.bodySize, theme.comment, TextAnchor.MiddleCenter);
            Button back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);
            var screen = root.transform.parent.gameObject.AddComponent<HeatScreen>();
            EditorAssetUtil.Set(screen, ("root", root), ("heat", heat), ("rows", rows), ("totalText", total), ("backButton", back));
            root.SetActive(false);
            return screen;
        }

        /// <summary>The LeetGrind workstation (E): one row per problem, a solved count, a status line, close.</summary>
        private static LeetGrindTerminalScreen BuildLeetGrind(UiTheme theme, ProblemCatalog catalog, JavaEditorScreen editor)
        {
            RectTransform window = HubWindow(theme, "LeetGrindTerminal", "leetgrind://problems", new Vector2(1200f, 820f), out GameObject root);
            var rows = new List<Button>();
            int count = Mathf.Max(8, catalog != null ? catalog.Problems.Count : 0);
            for (int i = 0; i < count; i++)
            {
                Button b = UiFactory.Button(window, $"Problem{i + 1}", "", new Vector2(0.5f, 1f), new Vector2(0f, -120f - i * 70f),
                    new Vector2(1000f, 62f), theme, theme.bodySize, TextAnchor.MiddleLeft);
                b.GetComponentInChildren<Text>().color = theme.function;
                rows.Add(b);
            }
            Text countText = UiFactory.Label(
                UiFactory.Rect(window, "Count", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(100f, 130f), new Vector2(500f, 44f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleLeft);
            Text status = UiFactory.Label(
                UiFactory.Rect(window, "Status", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(-200f, 44f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleRight);
            Button close = UiFactory.Button(window, "CloseButton", "< close  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(360f, 64f), theme);
            var screen = root.transform.parent.gameObject.AddComponent<LeetGrindTerminalScreen>();
            EditorAssetUtil.Set(screen,
                ("root", root), ("catalog", catalog), ("editor", editor), ("rows", rows), ("countText", countText),
                ("statusText", status), ("closeButton", close));
            root.SetActive(false);
            return screen;
        }

        /// <summary>The desk's level select (#42): one button per level, a note about free picks, back.</summary>
        private static void BuildLevelSelect(UiTheme theme, out GameObject root, out List<Button> buttons, out Button back, out Text note)
        {
            Canvas canvas = UiFactory.Canvas("LevelSelect", PlaytestUiBuilder.MenuOrder, theme);
            RectTransform screen = UiFactory.Fill(canvas.transform, "Screen");
            UiFactory.Image(screen, theme.overlay, raycast: true);
            var center = new Vector2(0.5f, 0.5f);
            RectTransform window = UiFactory.Rect(screen, "Window", center, center, center, Vector2.zero, new Vector2(1100f, 640f));
            UiFactory.Image(window, theme.background, raycast: true);
            RectTransform tabBar = UiFactory.Rect(window, "TabBar", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero,
                new Vector2(0f, 52f));
            UiFactory.Image(tabBar, theme.panel);
            UiFactory.Label(tabBar, "Tab", "  desk://archive/select_level", theme.smallSize, theme.text, TextAnchor.MiddleLeft, inset: 12f);
            buttons = new List<Button>();
            for (int i = 0; i < FloorAssetBuilder.Levels.Count; i++)
            {
                FloorAssetBuilder.Level level = FloorAssetBuilder.Levels[i];
                Button b = UiFactory.Button(window, $"Level{level.Number}Button",
                    $"> level_{level.Number}();  <color=#6A9955>// {level.DisplayName}</color>", new Vector2(0.5f, 1f),
                    new Vector2(0f, -130f - i * 100f), new Vector2(860f, 80f), theme, theme.headingSize - 8, TextAnchor.MiddleLeft);
                b.GetComponentInChildren<Text>().color = theme.function;
                buttons.Add(b);
            }
            note = UiFactory.Label(
                UiFactory.Rect(window, "Note", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(-80f, 50f)),
                "", theme.smallSize + 2, theme.comment, TextAnchor.MiddleCenter);
            back = UiFactory.Button(window, "BackButton", "< back  [Esc]", new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(360f, 64f), theme);
            root = screen.gameObject;
            root.SetActive(false);
        }

        // ---------- Ending (#49) ----------

        public static void BuildEnding()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiTheme theme = UiFactory.Theme();
            ProgressionData progression = MetaAssetBuilder.Load();
            // Camera 1.3 lower than the scene's centre: the street he walks along stays above the dialogue box.
            Camera(new Color(0.06f, 0.04f, 0.06f), 5f, cameraY: EndingCameraY);
            Look("Ending");
            // The walk-out: the data centers glow orange on the skyline.
            for (int i = 0; i < 3; i++)
                PointLight($"DataCenterGlow{i}", new Vector2(-6f + i * 6f, 0.6f), DataCenterGlow, 6.5f, 1.2f);
            // The lobby: cold office light behind the glass, the badge reader's red.
            OfficeLights(LobbyOrigin + new Vector2(0f, 3.1f), new Color(0.8f, 0.88f, 1f), monitors: false);
            PointLight("BadgeReaderLight", LobbyOrigin + new Vector2(0.6f, -0.6f), new Color(1f, 0.2f, 0.15f), 1.6f, 0.9f);

            // The street: the shared skyline of data centers with their orange glow (look pass 2: the same city as the title
            // and the apartment window), the street he walks back out along.
            WorldSkyline("Skyline", new Vector2(0f, -2.5f), width: 20f, height: 6.3f, unitsPerPixel: 0.02f, baseOrder: -9, seed: 6);
            Shape("Street", PlaceholderShape.Square, new Vector2(0f, -3.6f), new Vector2(20f, 2.2f), new Color(0.14f, 0.12f, 0.12f), -3);
            GameObject him = Prop("Him", "player.body", new Vector2(-6f, -2.5f), 1f, 3);

            // The lobby of Archive Division (LobbyOrigin): the badge gate in front, a glass wall, his row of desks behind it.
            Vector2 lobby = LobbyOrigin;
            Tiled("LobbyFloor", "work.floor", lobby + new Vector2(0f, -2.2f), new Vector2(18f, 6f), -10);
            Tiled("OfficeFloor", "work.floor", lobby + new Vector2(0f, 3.1f), new Vector2(18f, 5f), -10);
            Shape("Glass", PlaceholderShape.Square, lobby + new Vector2(0f, 0.75f), new Vector2(18f, 0.5f), new Color(0.6f, 0.85f, 1f, 0.35f), SortingOrders.Walls + 4);
            Tiled("GlassFrames", "work.window", lobby + new Vector2(0f, 0.75f), new Vector2(18f, 0.5f), SortingOrders.Walls + 5);
            GameObject emptyChair = null;
            GameObject clearer = null;
            float[] rowX = { -5.4f, -2.7f, 0f, 2.7f, 5.4f };
            for (int i = 0; i < rowX.Length; i++)
            {
                Vector2 at = lobby + new Vector2(rowX[i], 2.6f);
                Prop($"LobbyDesk{i}", "work.desk", at, 1.6f, 0);
                Prop($"LobbyMonitor{i}", "work.monitor", at + new Vector2(0f, 0.45f), 0.9f, 1);
                GameObject chair = Prop($"LobbyChair{i}", "work.chair", at + new Vector2(0f, -0.85f), 0.9f, 1);
                if (i == 2) // his desk: someone clearing it into a box
                {
                    Prop("Box", "ending.box", at + new Vector2(-0.8f, -0.6f), 0.9f, 2);
                    clearer = Prop("Clearer", "work.coworker", at + new Vector2(0.75f, -0.7f), 1f, 3);
                }
                else if (i == 4)
                    emptyChair = chair; // two desks down from his
                else
                    Prop($"LobbyCoworker{i}", "work.coworker", at + new Vector2(0f, -0.75f), 1f, 3);
            }
            Prop("BadgeReader", "ending.reader", lobby + new Vector2(0.6f, -0.6f), 0.8f, 2);
            GameObject readerLight = Shape("ReaderLight", PlaceholderShape.Square, lobby + new Vector2(0.6f, -0.25f), new Vector2(0.18f, 0.12f),
                new Color(0.4f, 0.9f, 0.5f), 4);
            Prop("HimAtTheGate", "player.body", lobby + new Vector2(-0.6f, -1.2f), 1f, 3);

            UiFactory.EventSystem();
            SoundBankBuilder.AddToScene(playMusic: false); // button clicks, dialogue blip (quiet story scenes: no music)
            DialogueRunner runner = Game.Story.EditorTools.DialogueUiBuilder.Build(theme);

            var center = new Vector2(0.5f, 0.5f);
            // Under the dialogue box (its cards show over this): the black screen with the notifications, ACCESS DENIED.
            Canvas under = UiFactory.Canvas("EndingUnder", Game.Story.EditorTools.DialogueUiBuilder.SortingOrder - 5, theme);
            RectTransform blackout = UiFactory.Fill(under.transform, "Blackout");
            UiFactory.Image(blackout, Color.black, raycast: true);
            RectTransform area = UiFactory.Fill(blackout, "Notifications", 40f);
            RectTransform template = UiFactory.Rect(area, "Notification", center, center, center, Vector2.zero, new Vector2(640f, 84f));
            UiFactory.Image(template, theme.background);
            RectTransform stripe = UiFactory.Rect(template, "Stripe", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Vector2(8f, 0f));
            UiFactory.Image(stripe, theme.danger);
            UiFactory.Label(UiFactory.Rect(template, "From", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, 1f), new Vector2(24f, -6f),
                new Vector2(-30f, 26f)), "Prompt // automated notice", theme.smallSize - 4, theme.dimText, TextAnchor.UpperLeft);
            UiFactory.Label(UiFactory.Rect(template, "Text", Vector2.zero, Vector2.one, center, new Vector2(12f, -8f), new Vector2(-48f, -30f)),
                "", theme.bodySize, theme.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            Text denied = UiFactory.Label(UiFactory.Rect(under.transform, "AccessDenied", center, center, center, new Vector2(0f, 60f),
                new Vector2(900f, 120f)), "ACCESS DENIED", theme.titleSize - 30, theme.danger, TextAnchor.MiddleCenter, FontStyle.Bold);

            Canvas canvas = UiFactory.Canvas("EndingUi", 20, theme);
            RectTransform card = UiFactory.Fill(canvas.transform, "Card");
            UiFactory.Image(card, Color.black, raycast: true);
            Text cardName = UiFactory.Label(UiFactory.Rect(card, "Name", center, center, center, new Vector2(0f, 50f), new Vector2(1600f, 140f)),
                "", theme.titleSize - 40, theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Text cardTitle = UiFactory.Label(UiFactory.Rect(card, "Title", center, center, center, new Vector2(0f, -60f), new Vector2(1600f, 60f)),
                "", theme.headingSize, theme.comment, TextAnchor.MiddleCenter);

            RectTransform creditsRoot = UiFactory.Fill(canvas.transform, "Credits");
            UiFactory.Image(creditsRoot, Color.black, raycast: true);
            RectTransform scroll = UiFactory.Rect(creditsRoot, "Scroll", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(1400f, 10f));
            Text creditsText = UiFactory.Label(scroll, "", theme.bodySize + 4, theme.text, TextAnchor.UpperCenter);
            creditsText.lineSpacing = 1.2f;

            var ending = new GameObject("EndingSequence").AddComponent<EndingSequence>();
            EditorAssetUtil.Set(ending,
                ("progression", progression), ("runner", runner),
                ("dawn", StoryImporter.Get("ending-dawn")),
                ("notifications", StoryImporter.Get("ending-notifications")),
                ("lobbyCard", StoryImporter.Get("ending-lobby")),
                ("line", StoryImporter.Get("ending-line")),
                ("card", StoryImporter.Get("ending-card")),
                ("credits", StoryImporter.Get("credits")),
                ("notes", StoryImporter.Get("notes-4472")),
                ("allNotesLine", StoryImporter.Get("ending-4472")),
                ("cameraRig", Object.FindAnyObjectByType<UnityEngine.Camera>().transform),
                ("lobbyView", lobby), ("streetView", new Vector2(0f, EndingCameraY)),
                ("blackout", blackout.gameObject), ("notificationTemplate", template), ("notificationArea", area),
                ("accessDenied", denied.gameObject), ("readerLight", readerLight.GetComponent<SpriteRenderer>()), ("deniedColor", theme.danger),
                ("clearer", clearer.transform), ("emptyChair", emptyChair),
                ("him", him.transform), ("walkFrom", new Vector2(-6f, -2.5f)), ("walkTo", new Vector2(7f, -2.5f)),
                ("cardRoot", card.gameObject), ("cardName", cardName), ("cardTitle", cardTitle),
                ("creditsRoot", creditsRoot.gameObject), ("creditsScroll", scroll), ("creditsText", creditsText),
                ("creditsRoleColor", UiTheme.Hex(theme.comment)));
            template.gameObject.SetActive(false);
            denied.gameObject.SetActive(false);
            emptyChair.SetActive(false);
            card.gameObject.SetActive(false);
            creditsRoot.gameObject.SetActive(false);

            BuildChurnGuard.SaveSceneIfChanged(scene, EndingScenePath);
        }

        /// <summary>Where the ending's lobby is built (world units; the camera moves there).</summary>
        private static readonly Vector2 LobbyOrigin = new Vector2(0f, 30f);

        // ---------- Epilogue ----------

        /// <summary>
        /// The epilogue (script v2): some years later, Employee 5119 at his old desk (the dragon still scratched into its
        /// corner); their screen (the files to tag, daniel_cho/frog_game), the frog game's title screen and his note.
        /// </summary>
        public static void BuildEpilogue()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiTheme theme = UiFactory.Theme();
            ProgressionData progression = MetaAssetBuilder.Load();
            Camera(ArtApplier.TintOf("work.void"), 5.5f, pixelPerfect: true);
            Look("Epilogue");
            OfficeLights(Vector2.zero, new Color(1f, 0.92f, 0.78f)); // morning through the windows

            Office(Vector2.zero, "");
            for (int i = 0; i < Desks.Length; i++)
            {
                Vector2 at = Desks[i] + new Vector2(0f, -0.75f);
                if (i == HisDesk)
                {
                    Prop("Employee5119", "epilogue.employee", at, 1f, 3);
                    Prop("DragonScratch", "epilogue.dragon", Desks[i] + new Vector2(0.55f, 0.15f), 0.35f, 2); // tiny, in the desk's corner
                }
                else if (i != EmptyDesk)
                    Prop($"Coworker{i}", "work.coworker", at, 1f, 3);
            }

            UiFactory.EventSystem();
            SoundBankBuilder.AddToScene(playMusic: false);
            DialogueRunner runner = Game.Story.EditorTools.DialogueUiBuilder.Build(theme);
            Canvas canvas = UiFactory.Canvas("EpilogueUi", Game.Story.EditorTools.DialogueUiBuilder.SortingOrder - 5, theme);
            var center = new Vector2(0.5f, 0.5f);

            // Their screen: the archive's files to tag.
            RectTransform files = UiFactory.Rect(canvas.transform, "Files", center, center, center, new Vector2(0f, 150f), new Vector2(980f, 420f));
            UiFactory.Image(files, theme.background);
            UiFactory.Label(UiFactory.Rect(files, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -16f),
                new Vector2(-40f, 44f)), "// archive: tag old files", theme.smallSize, theme.comment, TextAnchor.MiddleLeft);
            string[] rows =
            {
                "archive/cyberjunk_2177/          [tagged: training]",
                "archive/elden_necklace/          [tagged: training]",
                "archive/messages_ground/         [tagged: training]",
                "daniel_cho/frog_game/            [ untagged ]",
            };
            Graphic untagged = null;
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = UiFactory.Rect(files, $"Row{i}", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f),
                    new Vector2(0f, -80f - i * 70f), new Vector2(-40f, 58f));
                Image back = UiFactory.Image(row, i == rows.Length - 1 ? theme.panelHover : theme.panel);
                UiFactory.Label((Transform)row, "Text", rows[i], theme.bodySize, i == rows.Length - 1 ? theme.text : theme.dimText, TextAnchor.MiddleLeft, inset: 18f);
                if (i == rows.Length - 1)
                    untagged = back;
            }
            files.gameObject.SetActive(false);

            // The frog game's title screen (a bad little platformer), and the text file next to it.
            RectTransform frogTitle = UiFactory.Rect(canvas.transform, "FrogTitle", center, center, center, new Vector2(-180f, 140f), new Vector2(980f, 560f));
            UiFactory.Image(frogTitle, new Color(0.08f, 0.16f, 0.1f, 1f));
            RectTransform ground = UiFactory.Rect(frogTitle, "Ground", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 70f));
            UiFactory.Image(ground, new Color(0.25f, 0.45f, 0.2f, 1f));
            RectTransform frog = UiFactory.Rect(frogTitle, "Frog", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 70f), new Vector2(120f, 120f));
            Image frogImage = UiFactory.Image(frog, ArtApplier.TintOf("frog.frog"));
            frogImage.sprite = ArtApplier.SpriteOf("frog.frog");
            frogImage.preserveAspect = true;
            Text frogName = UiFactory.Label(UiFactory.Rect(frogTitle, "Name", center, center, center, new Vector2(0f, 150f), new Vector2(940f, 120f)),
                "", theme.titleSize - 30, new Color(0.7f, 1f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Text frogTagline = UiFactory.Label(UiFactory.Rect(frogTitle, "Tagline", center, center, center, new Vector2(0f, 50f), new Vector2(940f, 60f)),
                "", theme.headingSize, theme.text, TextAnchor.MiddleCenter);
            frogTitle.gameObject.SetActive(false);
            RectTransform noteWindow = UiFactory.Rect(canvas.transform, "Note", center, center, center, new Vector2(560f, 60f), new Vector2(560f, 340f));
            UiFactory.Image(noteWindow, theme.background);
            UiFactory.Label(UiFactory.Rect(noteWindow, "Tab", new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, -10f),
                new Vector2(-30f, 40f)), "note.txt", theme.smallSize, theme.comment, TextAnchor.MiddleLeft);
            Text noteText = UiFactory.Label(UiFactory.Rect(noteWindow, "Text", Vector2.zero, Vector2.one, center, new Vector2(0f, -20f), new Vector2(-40f, -80f)),
                "", theme.bodySize, theme.text, TextAnchor.UpperLeft);
            noteWindow.gameObject.SetActive(false);

            Canvas top = UiFactory.Canvas("EpilogueBlack", 30, theme);
            RectTransform black = UiFactory.Fill(top.transform, "Black");
            UiFactory.Image(black, Color.black);
            var blackGroup = black.gameObject.AddComponent<CanvasGroup>();
            blackGroup.alpha = 0f;
            blackGroup.blocksRaycasts = false;

            var epilogue = new GameObject("EpilogueSequence").AddComponent<EpilogueSequence>();
            EditorAssetUtil.Set(epilogue,
                ("progression", progression), ("runner", runner),
                ("card", StoryImporter.Get("epilogue-card")),
                ("morning", StoryImporter.Get("epilogue-morning")),
                ("labels", StoryImporter.Get("epilogue-labels")),
                ("frogGame", StoryImporter.Get("epilogue-frog-game")),
                ("note", StoryImporter.Get("epilogue-note")),
                ("files", files.gameObject), ("untaggedRow", untagged),
                ("frogTitle", frogTitle.gameObject), ("frogName", frogName), ("frogTagline", frogTagline),
                ("noteWindow", noteWindow.gameObject), ("noteText", noteText), ("frog", frog),
                ("blackout", blackGroup));

            BuildChurnGuard.SaveSceneIfChanged(scene, EpilogueScenePath);
        }

        // ---------- Helpers ----------

        private const float EndingCameraY = -1.3f;

        private static void Camera(Color background, float size, bool pixelPerfect = false, float cameraY = 0f)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, cameraY, -10f);
            var camera = go.AddComponent<UnityEngine.Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true; // the place's look (S8)
            if (pixelPerfect)
                PlaytestSceneBuilder.AddPixelPerfect(go, 320, 180); // orthographic size 5.63, 6x at 1080p
        }

        /// <summary>A sprite from the art library at a uniform scale (16 px = 1 unit at scale 1).</summary>
        private static GameObject Prop(string name, string key, Vector2 position, float scale, int order)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            ArtApplier.Paint(sr, key);
            sr.sortingOrder = order;
            return go;
        }

        /// <summary>A sprite from the art library repeated over size (world units).</summary>
        private static GameObject Tiled(string name, string key, Vector2 position, Vector2 size, int order)
        {
            GameObject go = Prop(name, key, position, 1f, order);
            ArtApplier.Tile(go.GetComponent<SpriteRenderer>(), size);
            return go;
        }

        /// <summary>
        /// The place's look (S8 item 12): global light and post-processing from Data/Art/Look/LevelLook_{key}, and its
        /// motes from Data/Art/Atmosphere/Atmosphere_{key} when there is one.
        /// </summary>
        private static void Look(string key)
        {
            Light2D global = PlaytestSceneBuilder.CreateGlobalLight();
            PlaytestSceneBuilder.AddLighting(LevelLookBuilder.Place(key), global, null);
            Game.Art.FloorAtmosphereData motes = FloorAtmosphereBuilder.Place(key);
            if (motes != null)
                EditorAssetUtil.Set(new GameObject("Atmosphere").AddComponent<Game.Art.Atmosphere>(), ("place", (object)motes));
        }

        /// <summary>
        /// Look pass 2: the apartment's floor without a repeating tile: one warm plain colour, plank seams every unit with
        /// staggered joints, a few faint knots (all Kenney cells, seeded, so the scene builds the same every time).
        /// </summary>
        private static void Floorboards(Vector2 size)
        {
            Color plank = new Color(0.2f, 0.135f, 0.09f), seam = new Color(0.13f, 0.085f, 0.055f), knot = new Color(0.26f, 0.18f, 0.12f);
            Cell("Floor", 8, 5, Vector2.zero, size, plank, -10);
            var random = new System.Random(14);
            for (int row = 0; row < (int)size.y; row++)
            {
                float y = -size.y / 2f + row;
                if (row > 0)
                    Cell($"Seam{row}", 8, 5, new Vector2(0f, y), new Vector2(size.x, 0.0625f), seam, -9);
                float x = -size.x / 2f + 1.5f + (float)random.NextDouble() * 2.5f;
                for (int j = 0; x < size.x / 2f - 0.5f; j++)
                {
                    Cell($"Joint{row}-{j}", 8, 5, new Vector2(x, y + 0.5f), new Vector2(0.0625f, 1f), seam, -9);
                    x += 3f + (float)random.NextDouble() * 2.5f;
                }
                if (random.NextDouble() < 0.6)
                    Cell($"Knot{row}", 46, 17, new Vector2(-size.x / 2f + 0.5f + (float)random.NextDouble() * (size.x - 1f), y + 0.5f),
                        Vector2.one * 0.7f, knot, -9);
            }
        }

        /// <summary>Look pass 2: a rug in the middle of the room (border, body, a trim line).</summary>
        private static void Rug(Vector2 at, Vector2 size)
        {
            Cell("RugBorder", 8, 5, at, size, new Color(0.42f, 0.27f, 0.12f), -8);
            Cell("Rug", 8, 5, at, size - Vector2.one * 0.3f, new Color(0.16f, 0.24f, 0.27f), -7);
            Cell("RugTrim", 8, 5, at, size - Vector2.one * 0.7f, new Color(0.62f, 0.45f, 0.22f), -6);
            Cell("RugCentre", 8, 5, at, size - Vector2.one * 0.8f, new Color(0.16f, 0.24f, 0.27f), -5);
        }

        /// <summary>A Kenney 1-bit cell as a sprite (16 px = 1 unit at scale 1), tinted.</summary>
        private static GameObject Cell(string name, int col, int row, Vector2 position, Vector2 scale, Color tint, int order)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = KenneyPack.Cell(col, row);
            sr.color = tint;
            sr.sortingOrder = order;
            return go;
        }

        /// <summary>The shared night skyline (look pass 2 item F), bottom-centre at position, built at runtime by WorldSkyline.</summary>
        private static Game.Art.WorldSkyline WorldSkyline(string name, Vector2 position, float width, float height, float unitsPerPixel,
            int baseOrder, int seed, float glowBoost = 1f, float glowReach = 1f)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var skyline = go.AddComponent<Game.Art.WorldSkyline>();
            EditorAssetUtil.Set(skyline, ("skyline", SkylineBuilder.Load()), ("square", KenneyPack.Cell(8, 5)),
                ("material", LevelLookBuilder.UnlitMaterial), ("width", width), ("height", height), ("unitsPerPixel", unitsPerPixel),
                ("baseOrder", baseOrder), ("seed", seed), ("glowBoost", glowBoost), ("glowReach", glowReach));
            return skyline;
        }

        private static Light2D PointLight(string name, Vector2 at, Color color, float radius, float intensity)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.15f;
            light.falloffIntensity = 0.75f;
            return light;
        }

        /// <summary>The office's light: daylight along the windows, and (optionally) each monitor's glow.</summary>
        private static void OfficeLights(Vector2 origin, Color window, bool monitors = true)
        {
            for (int i = 0; i < 3; i++)
                PointLight($"WindowLight{i}", origin + new Vector2(-5.5f + i * 5.5f, 3.6f), window, 5f, 0.7f);
            if (!monitors)
                return;
            for (int i = 0; i < Desks.Length; i++)
                PointLight($"MonitorLight{i}", origin + Desks[i] + new Vector2(0f, 0.45f), new Color(0.45f, 0.75f, 1f), 1.4f, 0.5f);
        }

        private static GameObject Shape(string name, PlaceholderShape shape, Vector2 position, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSprites.Get(shape);
            sr.color = color;
            sr.sortingOrder = order;
            return go;
        }

        private static void Wall(string name, Vector2 position, Vector2 size)
        {
            GameObject wall = Tiled(name, "hub.wall", position, size, SortingOrders.Walls);
            wall.AddComponent<BoxCollider2D>().size = size;
        }

        /// <summary>
        /// Things in the apartment (docs/script-v2.md): each shows once its condition is met; E plays his line once.
        /// Ids are saved (SaveData.apartmentSeen): keep them.
        /// </summary>
        private static List<ApartmentObject> BuildApartment()
        {
            var list = new List<ApartmentObject>();
            // The window: no sprite of its own (the window strip and skyline are above); a zone under it.
            list.Add(Thing("Window", null, new Vector2(0f, 3.5f), 1f, 0, "window", "[E] window.look();", "hub-window", solid: false,
                zone: new Vector2(3f, 1.4f)));
            ApartmentObject reopened = Thing("LaptopOpen", "hub.laptop.open", new Vector2(-2.2f, -3.3f), 0.9f, -4, "laptop-frog",
                "[E] laptop.open();", "hub-laptop-frog", solid: true);
            SetCondition(reopened, ApartmentObject.Appears.AfterReachingLevel, level: 2);
            ApartmentObject laptop = Thing("Laptop", "hub.laptop", new Vector2(-2.2f, -3.3f), 0.9f, -4, "laptop",
                "[E] laptop.look();", "hub-laptop", solid: true);
            EditorAssetUtil.Set(laptop, ("replacedBy", reopened));
            list.Add(laptop);
            list.Add(reopened);
            list.Add(Thing("Fridge", "hub.fridge", new Vector2(6.2f, 0.9f), 1.5f, -4, "fridge", "[E] fridge.look();", "hub-fridge", solid: true));
            ApartmentObject drawing = Thing("FridgeDrawing", "hub.drawing", new Vector2(6.2f, 1.05f), 0.55f, -3, "drawing",
                "[E] drawing.look();", "hub-drawing", solid: false, assist: "hub-assist-dragon");
            SetCondition(drawing, ApartmentObject.Appears.AfterFragment, fragment: "fridge-drawing");
            list.Add(drawing);
            ApartmentObject dice = Thing("Dice", "hub.dice", new Vector2(-4.1f, 2.55f), 0.45f, 2, "dice", "[E] dice.roll();", "hub-dice", solid: false);
            SetCondition(dice, ApartmentObject.Appears.AfterFragment, fragment: "lucky-dice");
            list.Add(dice);
            return list;
        }

        private static ApartmentObject Thing(string name, string key, Vector2 position, float scale, int order, string id, string prompt,
                                             string line, bool solid, Vector2? zone = null, string assist = null)
        {
            GameObject go = key != null ? Prop(name, key, position, scale, order) : new GameObject(name);
            if (key == null)
                go.transform.position = position;
            if (solid)
                go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var trigger = new GameObject("UseZone");
            trigger.transform.SetParent(go.transform, false);
            var box = trigger.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = zone ?? Vector2.one * (1f + 2.4f / scale);
            var interactable = trigger.AddComponent<HubInteractable>();
            EditorAssetUtil.Set(interactable, ("prompt", prompt));
            var thing = go.AddComponent<ApartmentObject>();
            EditorAssetUtil.Set(thing, ("id", id), ("interactable", interactable), ("line", StoryImporter.Get(line)),
                ("assistLine", assist != null ? StoryImporter.Get(assist) : null));
            return thing;
        }

        private static void SetCondition(ApartmentObject thing, ApartmentObject.Appears appears, int level = 2, string fragment = "")
        {
            var so = new SerializedObject(thing);
            so.FindProperty("appears").enumValueIndex = (int)appears;
            so.FindProperty("level").intValue = level;
            so.FindProperty("fragmentEntryId").stringValue = fragment;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static HubInteractable Interactable(string name, string key, Vector2 position, float scale, string prompt)
        {
            GameObject go = Prop(name, key, position, scale, 0);
            go.AddComponent<BoxCollider2D>().size = Vector2.one; // solid (one 16 px cell, scaled)
            var trigger = new GameObject("UseZone");
            trigger.transform.SetParent(go.transform, false);
            var zone = trigger.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            zone.size = Vector2.one * (1f + 2.4f / scale); // reach ~1.2 units past the object
            var interactable = trigger.AddComponent<HubInteractable>();
            EditorAssetUtil.Set(interactable, ("prompt", prompt));
            return interactable;
        }
    }
}
