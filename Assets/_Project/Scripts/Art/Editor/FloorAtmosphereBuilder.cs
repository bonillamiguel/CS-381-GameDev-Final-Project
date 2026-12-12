using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using Particles = Game.Art.FloorAtmosphereData.Particles;
using Backdrop = Game.Art.FloorAtmosphereData.Backdrop;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Makes Data/Art/Atmosphere/Atmosphere_L{level}-{floor}.asset (S8 item 10), from Kenney cells. Create-only: tune
    /// them in the Inspector. Cyberjunk: rain, flickering neon, the data-center skyline. Elden Necklace: embers, falling
    /// leaves, the golden tree on the horizon. Data Lake: floating word motes, ripples. Training Set: glitching
    /// stitched tiles under copied weather and copied skylines. ASSIST: the white void.
    /// </summary>
    public static class FloorAtmosphereBuilder
    {
        public const string Folder = "Assets/_Project/Data/Art/Atmosphere";

        public static string PathFor(int level, int floor) => $"{Folder}/Atmosphere_L{level}-{floor}.asset";

        public static string PlacePath(string key) => $"{Folder}/Atmosphere_{key}.asset";

        public static FloorAtmosphereData Place(string key) => AssetDatabase.LoadAssetAtPath<FloorAtmosphereData>(PlacePath(key));

        private static Particles Dust(int count, Color tint, Vector2 velocityMin, Vector2 velocityMax) => new Particles
        {
            name = "Dust", sprites = S((27, 20)), tint = tint, count = count, velocityMin = velocityMin, velocityMax = velocityMax,
            sway = 0.25f, swaySpeed = 0.6f, scale = new Vector2(0.14f, 0.14f), sizeJitter = 0.4f, alphaMin = 0.12f, alphaMax = 0.35f,
            twinkle = 0.3f, overRooms = true,
        };

        /// <summary>The story places (S8 item 12): just slow motes, no backdrops (their cameras don't move).</summary>
        private static void Places()
        {
            MakePlace("Workplace", Dust(22, C(0.85f, 0.92f, 1f), new Vector2(-0.08f, -0.05f), new Vector2(0.08f, 0.1f)));
            MakePlace("Hub", Dust(30, C(1f, 0.75f, 0.45f), new Vector2(-0.1f, -0.06f), new Vector2(0.1f, 0.12f)));
            MakePlace("Opening", Dust(20, C(1f, 0.8f, 0.55f), new Vector2(-0.08f, -0.05f), new Vector2(0.08f, 0.1f))); // S19 item 5
            MakePlace("Ending", Dust(36, C(0.75f, 0.75f, 0.8f), new Vector2(-0.25f, -0.4f), new Vector2(0.05f, -0.15f))); // ash
            MakePlace("Epilogue", Dust(26, C(1f, 0.9f, 0.65f), new Vector2(-0.06f, -0.04f), new Vector2(0.06f, 0.1f)));
        }

        private static void MakePlace(string key, Particles particles)
        {
            var d = EditorAssetUtil.LoadOrCreate<FloorAtmosphereData>(PlacePath(key));
            EditorAssetUtil.Set(d, ("level", 0), ("floor", 0), ("particles", new List<Particles> { particles }),
                ("backdrops", new List<Backdrop>()), ("neonFlicker", 0f));
        }

        public static List<FloorAtmosphereData> LoadLevel(int level)
        {
            var list = new List<FloorAtmosphereData>();
            for (int floor = 1; floor <= 3; floor++)
            {
                var d = AssetDatabase.LoadAssetAtPath<FloorAtmosphereData>(PathFor(level, floor));
                if (d != null)
                    list.Add(d);
            }
            return list;
        }

        private static Color C(float r, float g, float b, float a = 1f) => new Color(r, g, b, a);
        private static List<Sprite> S(params (int col, int row)[] cells)
        {
            var list = new List<Sprite>();
            foreach (var (col, row) in cells)
                list.Add(KenneyPack.Cell(col, row));
            return list;
        }

        private static List<Sprite> Letters()
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 26; i++)
                list.Add(KenneyPack.Cell(35 + i % 13, 18 + i / 13));
            return list;
        }

        private static Particles Rain(int count, float alpha) => new Particles
        {
            name = "Rain", sprites = S((13, 3)), tint = C(0.62f, 0.78f, 1f), count = count,
            velocityMin = new Vector2(-4f, -21f), velocityMax = new Vector2(-3f, -16f), angle = -11f,
            scale = new Vector2(0.14f, 0.9f), sizeJitter = 0.25f, alphaMin = alpha * 0.5f, alphaMax = alpha, overRooms = true,
        };

        private static Particles Embers(int count) => new Particles
        {
            name = "Ember", sprites = S((27, 20)), tint = C(1f, 0.8f, 0.38f), count = count,
            velocityMin = new Vector2(-0.3f, 0.5f), velocityMax = new Vector2(0.35f, 1.4f), sway = 0.4f, swaySpeed = 1.6f,
            scale = new Vector2(0.2f, 0.2f), sizeJitter = 0.4f, alphaMin = 0.35f, alphaMax = 0.85f, twinkle = 0.6f, overRooms = true,
        };

        private static Particles Leaves(int count) => new Particles
        {
            name = "Leaf", sprites = S((29, 11)), tint = C(0.95f, 0.78f, 0.32f), count = count,
            velocityMin = new Vector2(0.3f, -1f), velocityMax = new Vector2(0.9f, -0.5f), sway = 0.8f, swaySpeed = 1.2f, spin = 90f,
            scale = new Vector2(0.45f, 0.45f), sizeJitter = 0.3f, alphaMin = 0.4f, alphaMax = 0.75f, overRooms = true,
        };

        /// <summary>The words floating in ASSIST's space: what people type to it.</summary>
        private static readonly string[] LakeWords =
        {
            "HELLO", "THANKS", "SORRY", "DRAFT", "HELP", "WHY", "OK", "AGAIN", "PLEASE", "UNDO", "MAYBE", "SEND", "RETRY",
            "FINE", "WAIT", "REDO", "NOTED", "SURE",
        };

        /// <summary>
        /// Look pass 3: whole floating words that drift slowly (the S8 particles were scattered single letters). A share of
        /// them stays near the player, fades out after a while and comes back a little ahead of where he's going.
        /// S12: outsideRooms keeps the rest in the void around the rooms and along their walls; maxInRoom caps the near ones.
        /// </summary>
        private static Particles Words(int count, Color tint, float alphaMin, float alphaMax, float nearPlayer = 0f,
            bool outsideRooms = false, int maxInRoom = -1) => new Particles
        {
            name = "Word", sprites = Letters(), words = new List<string>(LakeWords), letterSpacing = 1f, tint = tint, count = count,
            velocityMin = new Vector2(-0.12f, 0.03f), velocityMax = new Vector2(0.12f, 0.12f), sway = 0.15f, swaySpeed = 0.4f,
            scale = new Vector2(0.4f, 0.4f), sizeJitter = 0.15f, alphaMin = alphaMin, alphaMax = alphaMax, overRooms = false,
            nearPlayer = nearPlayer, nearRadius = 3.2f, nearLifetime = new Vector2(6f, 10f),
            outsideRooms = outsideRooms, edgeBand = 1.5f, maxInRoom = maxInRoom,
        };

        private static List<Backdrop> Skyline(Color far, Color near, Color lights) => new List<Backdrop>
        {
            new Backdrop { name = "Data centers (far)", sprites = S((3, 21), (5, 21), (4, 21), (7, 21), (6, 21), (5, 20)), tint = far,
                count = 12, spacing = 4.2f, scale = new Vector2(4f, 6f), y = -2.5f, parallax = 0.92f, order = -20 },
            new Backdrop { name = "Data-center lights", sprites = S((27, 20)), tint = lights,
                count = 30, spacing = 1.7f, scale = new Vector2(0.25f, 0.25f), y = -0.8f, parallax = 0.92f, order = -19 },
            new Backdrop { name = "Data centers (near)", sprites = S((4, 21), (6, 21), (3, 21), (7, 21)), tint = near,
                count = 14, spacing = 3.3f, scale = new Vector2(3f, 4f), y = -5f, parallax = 0.8f, order = -18 },
        };

        /// <summary>
        /// Look pass 2: atmosphere assets made by an older pass (the S8 builds) are rebuilt once. Raise it when a redesign
        /// has to reach assets a build already made. 4: S12, the Data Lake's words stay outside the rooms and along the
        /// walls (at most 3 near the player), lighter.
        /// </summary>
        public const int Version = 4;

        private const float TreeParallax = 0.97f;

        private static Backdrop TreePart(string name, (int col, int row) cell, Color tint, float x, float y, float sx, float sy, int order) =>
            new Backdrop { name = name, sprites = S(cell), tint = tint, count = 1, spacing = 400f, scale = new Vector2(sx, sy),
                x = x, y = y, parallax = TreeParallax, order = order };

        /// <summary>The canopy's leafy crowns (x, y, size), from the middle of the view: a wide low dome.</summary>
        private static readonly (float x, float y, float s)[] Crowns =
        {
            (0f, 7.45f, 1.25f), (-0.85f, 7.15f, 1f), (0.85f, 7.15f, 1f), (-0.45f, 7.8f, 0.9f), (0.5f, 7.8f, 0.85f),
            (-1.45f, 7f, 0.7f), (1.45f, 7f, 0.7f),
        };

        /// <summary>
        /// The golden tree far away on the horizon. Look pass 3: the pass-2 tree was a stack of huge solid blob tiles (an
        /// ochre mass over every room that seemed to stand on the top wall). Now it is small and high in the sky, its foot
        /// behind a line of far hills: a dark trunk that forks into bare branches, and a canopy of leafy crowns with a lit
        /// gold edge (a brighter copy of each crown just behind it, nudged up and right). Nothing reaches lower than the
        /// hills, about 5 units over the middle of the view, so a small room's top wall never seems to carry it; bigger
        /// rooms simply cover it (their backings are drawn over every backdrop). All pieces share one parallax.
        /// </summary>
        private static List<Backdrop> GoldenTree(Color canopy, Color edge, Color trunk, Color hills, Color forest)
        {
            var crown = (20, 5);
            var list = new List<Backdrop>();
            foreach (var (x, y, s) in Crowns)
                list.Add(TreePart("Golden tree lit edge", crown, edge, x + 0.05f, y + 0.07f, s * 1.08f, s * 1.08f, -24));
            list.Add(TreePart("Golden tree trunk", (19, 6), trunk, 0f, 5.9f, 0.8f, 1.5f, -23));
            list.Add(TreePart("Golden tree branches", (6, 2), trunk, 0f, 6.65f, 1.9f, 1.8f, -23));
            foreach (var (x, y, s) in Crowns)
                list.Add(TreePart("Golden tree crown", crown, canopy, x, y, s, s, -22));
            // The horizon: a far treeline the trunk's foot disappears behind.
            list.Add(new Backdrop { name = "Far hills", sprites = S((0, 1), (3, 1), (2, 1), (4, 1)), tint = hills, count = 48, spacing = 0.75f,
                scale = new Vector2(0.9f, 0.9f), y = 5.5f, parallax = TreeParallax, order = -21 });
            list.Add(new Backdrop { name = "Forest line", sprites = S((0, 1), (2, 1), (4, 1), (1, 1)), tint = forest, count = 18, spacing = 2.2f,
                scale = new Vector2(2.5f, 2.5f), y = -5f, parallax = 0.85f, order = -19 });
            return list;
        }
        private static List<Backdrop> WhiteVoid(Color frames) => new List<Backdrop>
        {
            new Backdrop { name = "Void frames (high)", sprites = S((19, 16), (25, 15)), tint = frames, count = 10, spacing = 6f,
                scale = new Vector2(3f, 3f), y = 3f, parallax = 0.9f, order = -20 },
            new Backdrop { name = "Void frames (low)", sprites = S((25, 15), (19, 16)), tint = frames, count = 8, spacing = 7.5f,
                scale = new Vector2(2f, 2f), y = -4f, parallax = 0.8f, order = -19 },
        };

        public static void Build()
        {
            EditorAssetUtil.EnsureFolder(Folder);
            Color skyFar = C(0.1f, 0.12f, 0.24f), skyNear = C(0.14f, 0.17f, 0.32f), skyLights = C(1f, 0.72f, 0.38f, 0.55f);
            Make(1, 1, new List<Particles> { Rain(150, 0.4f) }, neon: 0.6f, backdrops: Skyline(skyFar, skyNear, skyLights));
            Make(1, 2, new List<Particles> { Rain(60, 0.25f) }, neon: 0.7f, backdrops: Skyline(skyFar, skyNear, skyLights));
            Make(1, 3, new List<Particles> { Rain(190, 0.45f) }, neon: 0.5f, backdrops: Skyline(skyFar, skyNear, skyLights));

            // A small dark-gold tree with a lit edge, far behind the rooms, its foot behind the hills.
            Color canopy = C(0.4f, 0.3f, 0.1f), edge = C(1f, 0.84f, 0.42f, 0.85f), trunk = C(0.24f, 0.16f, 0.07f);
            Color hills = C(0.15f, 0.16f, 0.12f), forest = C(0.13f, 0.15f, 0.11f);
            Make(2, 1, new List<Particles> { Embers(25), Leaves(28) }, backdrops: GoldenTree(canopy, edge, trunk, hills, forest));
            Make(2, 2, new List<Particles> { Embers(40), Leaves(12) }, backdrops: GoldenTree(canopy, edge, trunk, hills, forest));
            Make(2, 3, new List<Particles> { Embers(60), Leaves(8) }, backdrops: GoldenTree(canopy, edge, trunk, hills, forest));

            Color frames = C(0.8f, 0.84f, 0.92f, 0.35f);
            // Look pass 2: on the off-white floor the pale-blue letters and rings vanished; dark blue-grey line art reads.
            // Look pass 3: whole words (more of them, slow, a few near the player) and soft rings that spread and fade (the
            // dotted circles read as targeting icons).
            // S12: most words float in the void around the rooms and along their walls, at most 3 near the player inside a
            // room, and lighter (the dark words over the fights were hard to read past: S11 playtest).
            Make(3, 1, new List<Particles> { Words(22, C(0.42f, 0.49f, 0.63f), 0.3f, 0.6f, nearPlayer: 0.15f, outsideRooms: true, maxInRoom: 3) },
                backdrops: WhiteVoid(frames),
                ripples: new FloorAtmosphereData.Ripples { sprite = KenneyPack.Cell(39, 13), tint = C(0.32f, 0.42f, 0.6f, 0.45f),
                    perSecond = 1.5f, lifetime = 2.8f, startScale = 0.4f, endScale = 3.2f, rings = 2, ringDelay = 0.45f });
            var copiedSky = Skyline(C(0.72f, 0.75f, 0.82f, 0.6f), C(0.78f, 0.8f, 0.86f, 0.6f), C(0.6f, 0.65f, 0.75f, 0.4f));
            copiedSky.AddRange(GoldenTree(C(0.8f, 0.77f, 0.66f), C(1f, 0.92f, 0.7f, 0.8f), C(0.6f, 0.58f, 0.52f), C(0.74f, 0.76f, 0.8f, 0.6f),
                C(0.75f, 0.77f, 0.8f, 0.4f)));
            Make(3, 2, new List<Particles> { Rain(35, 0.2f), Embers(12), Words(8, C(0.4f, 0.45f, 0.6f), 0.3f, 0.6f) }, backdrops: copiedSky,
                glitch: new FloorAtmosphereData.Glitch { perSecond = 6f, duration = 0.15f, offset = 0.35f,
                    colorA = C(0.3f, 1f, 1f), colorB = C(1f, 0.85f, 0.35f) });
            Make(3, 3, new List<Particles> { Words(5, C(0.55f, 0.6f, 0.7f), 0.15f, 0.35f) }, backdrops: WhiteVoid(C(0.85f, 0.88f, 0.95f, 0.25f)));
            Places();
        }

        private static void Make(int level, int floor, List<Particles> particles, List<Backdrop> backdrops, float neon = 0f,
            FloorAtmosphereData.Ripples ripples = null, FloorAtmosphereData.Glitch glitch = null)
        {
            EditorAssetUtil.RebuildIfOlder(PathFor(level, floor), "builderVersion", Version);
            var d = EditorAssetUtil.LoadOrCreate<FloorAtmosphereData>(PathFor(level, floor));
            EditorAssetUtil.Set(d, ("level", level), ("floor", floor), ("particles", particles), ("backdrops", backdrops),
                ("neonFlicker", neon), ("builderVersion", Version));
            if (ripples != null)
                SetNested(d, "ripples", ripples);
            if (glitch != null)
                SetNested(d, "glitch", glitch);
        }

        /// <summary>Writes a [Serializable] class field (EditorAssetUtil.Set takes lists of them, not single ones).</summary>
        private static void SetNested(Object target, string field, object value)
        {
            if (!EditorAssetUtil.MayWrite(target))
                return;
            var so = new SerializedObject(target);
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            foreach (System.Reflection.FieldInfo f in value.GetType().GetFields())
            {
                SerializedProperty child = p.FindPropertyRelative(f.Name);
                object v = f.GetValue(value);
                if (child == null)
                    continue;
                switch (v)
                {
                    case float x: child.floatValue = x; break;
                    case int i: child.intValue = i; break;
                    case Color c: child.colorValue = c; break;
                    case Object o: child.objectReferenceValue = o; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
