using System.Collections.Generic;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Art.EditorTools
{
    /// <summary>
    /// Makes Data/Art/Look/LevelLook_*.asset, one look per level and story place (S8 item 8): lights and
    /// post-processing. Create-only: an existing asset is never overwritten, so tune the looks in the Inspector.
    /// Level 1 Cyberjunk is a neon night (magenta and cyan, strong bloom, flickering accents), Level 2 Elden Necklace a
    /// warm gold dusk, Level 3 the Core a cold pale void (desaturated). The player is always the brightest thing.
    /// </summary>
    public static class LevelLookBuilder
    {
        public const string Folder = "Assets/_Project/Data/Art/Look";

        public static string PathFor(string key) => $"{Folder}/LevelLook_{key}.asset";

        public static LevelLookData Level(int number) => AssetDatabase.LoadAssetAtPath<LevelLookData>(PathFor($"L{number}"));

        public static LevelLookData Place(string key) => AssetDatabase.LoadAssetAtPath<LevelLookData>(PathFor(key));

        /// <summary>URP's unlit sprite material (the player and telegraphs use it so lights never darken them).</summary>
        public static Material UnlitMaterial => AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        public static void Build()
        {
            EditorAssetUtil.EnsureFolder(Folder);
            Make("L1", global: (C(0.55f, 0.6f, 0.85f), 0.75f), player: (C(0.85f, 0.95f, 1f), 1.1f, 6.5f),
                accents: new List<Color> { C(1f, 0.25f, 0.8f), C(0.2f, 0.9f, 1f) }, accent: (0.9f, 5.5f, 2, 0.6f),
                bloom: (1.2f, 0.85f, C(1f, 0.85f, 1f)), vignette: (0.32f, C(0.05f, 0f, 0.12f)),
                grading: (0.05f, 12f, 15f, C(0.95f, 0.95f, 1f)));
            Make("L2", global: (C(1f, 0.85f, 0.65f), 0.8f), player: (C(1f, 0.95f, 0.8f), 1f, 6f),
                accents: new List<Color> { C(1f, 0.75f, 0.3f), C(1f, 0.45f, 0.15f) }, accent: (0.75f, 5f, 2, 0f),
                bloom: (0.8f, 0.9f, C(1f, 0.9f, 0.7f)), vignette: (0.35f, C(0.12f, 0.05f, 0f)),
                grading: (0f, 8f, 5f, C(1f, 0.97f, 0.9f)));
            // S8 review: the pale floor bloomed everywhere at threshold 0.8; now only real highlights glow, a touch darker.
            // S8 build 2: the player light (0.5, radius 5) still lit the floor around him past the bloom threshold, a white
            // blot in every Core shot; 0.3 keeps global + player light (1.02) under it.
            Make("L3", global: (C(0.85f, 0.92f, 1f), 0.72f), player: (C(0.85f, 0.92f, 1f), 0.3f, 4f),
                accents: new List<Color> { C(0.6f, 0.8f, 1f), C(0.85f, 0.9f, 1f) }, accent: (0.35f, 5f, 2, 0f),
                bloom: (0.35f, 1.15f, Color.white), vignette: (0.4f, C(0f, 0.02f, 0.06f)),
                grading: (-0.2f, 28f, -25f, C(0.95f, 0.98f, 1f)));

            // Story places (S8 item 12): no room accents; the scene builder places their own lights.
            var none = new List<Color>();
            Make("Opening", global: (C(0.6f, 0.65f, 0.9f), 0.75f), player: (Color.white, 0.8f, 5f), accents: none,
                accent: (0f, 1f, 0, 0f), bloom: (0.9f, 0.85f, Color.white), vignette: (0.4f, C(0.02f, 0.02f, 0.06f)),
                grading: (0f, 10f, -5f, Color.white));
            // The office: flat fluorescent light, a little cold and washed out.
            Make("Workplace", global: (C(0.88f, 0.93f, 1f), 0.92f), player: (Color.white, 0.6f, 4f), accents: none,
                accent: (0f, 1f, 0, 0f), bloom: (0.6f, 0.9f, C(0.85f, 0.95f, 1f)), vignette: (0.3f, C(0.02f, 0.03f, 0.06f)),
                grading: (0f, 6f, -15f, C(0.95f, 0.98f, 1f)));
            // Home: dim, warm, the orange city glow through the window.
            Make("Hub", global: (C(1f, 0.8f, 0.62f), 0.72f), player: (C(1f, 0.92f, 0.8f), 0.9f, 4.5f), accents: none,
                accent: (0f, 1f, 0, 0f), bloom: (0.9f, 0.85f, C(1f, 0.85f, 0.7f)), vignette: (0.42f, C(0.08f, 0.03f, 0f)),
                grading: (0f, 8f, 5f, C(1f, 0.95f, 0.88f)));
            // 6 AM: cold, grey, drained.
            Make("Ending", global: (C(0.78f, 0.82f, 0.95f), 0.85f), player: (Color.white, 0.6f, 4f), accents: none,
                accent: (0f, 1f, 0, 0f), bloom: (1f, 0.8f, C(1f, 0.75f, 0.5f)), vignette: (0.45f, C(0.02f, 0.02f, 0.04f)),
                grading: (0f, 12f, -30f, Color.white));
            // Morning, years later: soft, a little warmer than the office used to be.
            Make("Epilogue", global: (C(1f, 0.96f, 0.88f), 0.95f), player: (Color.white, 0.6f, 4f), accents: none,
                accent: (0f, 1f, 0, 0f), bloom: (0.7f, 0.88f, C(1f, 0.95f, 0.85f)), vignette: (0.25f, C(0.05f, 0.04f, 0.02f)),
                grading: (0.05f, 6f, 0f, C(1f, 0.98f, 0.94f)));

            // One-time migrations of assets the S8 build made with the old values (left alone once tuned in the Inspector).
            Migrate("L3", "playerLightIntensity", 0.5f, 0.3f);
            Migrate("L3", "playerLightRadius", 5f, 4f);
        }

        /// <summary>Writes a float field of an existing look directly, but only while it still holds the builder's old value.</summary>
        private static void Migrate(string key, string field, float old, float now)
        {
            LevelLookData look = Place(key);
            if (look == null)
                return;
            var so = new SerializedObject(look);
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            if (!Mathf.Approximately(p.floatValue, old))
                return;
            p.floatValue = now;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(look);
            Debug.Log($"[LevelLookBuilder] {look.name}: {field} {old} -> {now}.", look);
        }

        private static void Make(string key, (Color color, float intensity) global,
            (Color color, float intensity, float radius) player, List<Color> accents,
            (float intensity, float radius, int perRoom, float flicker) accent,
            (float intensity, float threshold, Color tint) bloom, (float intensity, Color color) vignette,
            (float exposure, float contrast, float saturation, Color filter) grading)
        {
            var look = EditorAssetUtil.LoadOrCreate<LevelLookData>(PathFor(key));
            EditorAssetUtil.Set(look,
                ("globalColor", global.color), ("globalIntensity", global.intensity),
                ("playerLight", true), ("playerLightColor", player.color), ("playerLightIntensity", player.intensity),
                ("playerLightRadius", player.radius), ("playerUnlit", true), ("telegraphsUnlit", true),
                ("accentColors", accents), ("accentIntensity", accent.intensity), ("accentRadius", accent.radius),
                ("accentsPerRoom", accent.perRoom), ("accentFlicker", accent.flicker),
                ("bloomIntensity", bloom.intensity), ("bloomThreshold", bloom.threshold), ("bloomTint", bloom.tint),
                ("vignetteIntensity", vignette.intensity), ("vignetteColor", vignette.color),
                ("postExposure", grading.exposure), ("contrast", grading.contrast), ("saturation", grading.saturation),
                ("colorFilter", grading.filter));
        }
    }
}
