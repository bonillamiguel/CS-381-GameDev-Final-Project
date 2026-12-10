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

        private static Particles Words(int count, Color tint) => new Particles
        {
            name = "Word", sprites = Letters(), tint = tint, count = count,
            velocityMin = new Vector2(-0.2f, 0.1f), velocityMax = new Vector2(0.2f, 0.35f), sway = 0.3f, swaySpeed = 0.7f,
            scale = new Vector2(0.45f, 0.45f), sizeJitter = 0.3f, alphaMin = 0.15f, alphaMax = 0.4f, overRooms = false,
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

        private const string GoldenTreeName = "The golden tree";
        private static readonly Color TreeTint = C(0.6f, 0.46f, 0.18f, 0.12f);
        private static readonly Vector2 TreeScale = new Vector2(5.5f, 5.5f);
        private const float TreeY = 5.5f;
        // What the S8 build made (S8 build 2 migrates it once).
        private static readonly Color OldTreeTint = C(0.62f, 0.48f, 0.2f, 0.22f);
        private static readonly Vector2 OldTreeScale = new Vector2(9f, 9f);

        /// <summary>
        /// Level 2: the golden tree of an existing atmosphere asset gets the new size, height and tint, but only while it
        /// still has the S8 build's values (a tree tuned in the Inspector is left alone).
        /// </summary>
        private static void MigrateGoldenTree(int floor)
        {
            var d = AssetDatabase.LoadAssetAtPath<FloorAtmosphereData>(PathFor(2, floor));
            if (d == null)
                return;
            var so = new SerializedObject(d);
            SerializedProperty list = EditorAssetUtil.Prop(so, "backdrops");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty b = list.GetArrayElementAtIndex(i);
                if (b.FindPropertyRelative("name").stringValue != GoldenTreeName)
                    continue;
                SerializedProperty tint = b.FindPropertyRelative("tint"), scale = b.FindPropertyRelative("scale");
                if (!Close(tint.colorValue, OldTreeTint) || scale.vector2Value != OldTreeScale)
                    continue;
                tint.colorValue = TreeTint;
                scale.vector2Value = TreeScale;
                b.FindPropertyRelative("y").floatValue = TreeY;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(d);
                Debug.Log($"[FloorAtmosphereBuilder] {d.name}: the golden tree is smaller and fainter now.", d);
            }
        }

        private static bool Close(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.005f && Mathf.Abs(a.g - b.g) < 0.005f && Mathf.Abs(a.b - b.b) < 0.005f && Mathf.Abs(a.a - b.a) < 0.005f;

        private static List<Backdrop> GoldenTree(Color tree, Color forest) => new List<Backdrop>
        {
            // Far away and faint (S8 review: at 14 units and half alpha it was a flat yellow block over the void; S8 build 2:
            // at 9 units the tile's gaps read as a brown face over Limpgrave's start room, so smaller and fainter still).
            new Backdrop { name = GoldenTreeName, sprites = S((4, 2)), tint = tree, count = 1, spacing = 400f,
                scale = TreeScale, y = TreeY, parallax = 0.97f, order = -20 },
            new Backdrop { name = "Forest line", sprites = S((0, 1), (2, 1), (4, 1), (1, 1)), tint = forest, count = 18, spacing = 2.2f,
                scale = new Vector2(2.5f, 2.5f), y = -5f, parallax = 0.85f, order = -19 },
        };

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

            Color tree = TreeTint, forest = C(0.13f, 0.15f, 0.11f);
            Make(2, 1, new List<Particles> { Embers(25), Leaves(28) }, backdrops: GoldenTree(tree, forest));
            Make(2, 2, new List<Particles> { Embers(40), Leaves(12) }, backdrops: GoldenTree(tree, forest));
            Make(2, 3, new List<Particles> { Embers(60), Leaves(8) }, backdrops: GoldenTree(tree, forest));
            for (int floor = 1; floor <= 3; floor++)
                MigrateGoldenTree(floor);

            Color frames = C(0.8f, 0.84f, 0.92f, 0.35f);
            Make(3, 1, new List<Particles> { Words(45, C(0.55f, 0.68f, 0.95f)) }, backdrops: WhiteVoid(frames),
                ripples: new FloorAtmosphereData.Ripples { sprite = KenneyPack.Cell(24, 14), tint = C(0.55f, 0.7f, 0.95f, 0.7f),
                    perSecond = 1.5f, lifetime = 1.8f, startScale = 0.4f, endScale = 2.4f });
            var copiedSky = Skyline(C(0.72f, 0.75f, 0.82f, 0.6f), C(0.78f, 0.8f, 0.86f, 0.6f), C(0.6f, 0.65f, 0.75f, 0.4f));
            copiedSky.AddRange(GoldenTree(C(0.85f, 0.8f, 0.6f, 0.18f), C(0.75f, 0.77f, 0.8f, 0.4f)));
            Make(3, 2, new List<Particles> { Rain(35, 0.2f), Embers(12), Words(15, C(0.55f, 0.6f, 0.75f)) }, backdrops: copiedSky,
                glitch: new FloorAtmosphereData.Glitch { perSecond = 6f, duration = 0.15f, offset = 0.35f,
                    colorA = C(0.3f, 1f, 1f), colorB = C(1f, 0.85f, 0.35f) });
            Make(3, 3, new List<Particles> { Words(12, C(0.75f, 0.8f, 0.9f)) }, backdrops: WhiteVoid(C(0.85f, 0.88f, 0.95f, 0.25f)));
            Places();
        }

        private static void Make(int level, int floor, List<Particles> particles, List<Backdrop> backdrops, float neon = 0f,
            FloorAtmosphereData.Ripples ripples = null, FloorAtmosphereData.Glitch glitch = null)
        {
            var d = EditorAssetUtil.LoadOrCreate<FloorAtmosphereData>(PathFor(level, floor));
            EditorAssetUtil.Set(d, ("level", level), ("floor", floor), ("particles", particles), ("backdrops", backdrops),
                ("neonFlicker", neon));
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
                    case Color c: child.colorValue = c; break;
                    case Object o: child.objectReferenceValue = o; break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
