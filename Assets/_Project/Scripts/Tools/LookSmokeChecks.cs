using System;
using Game.Art;
using Game.Combat;
using Game.Dungeon;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Tools
{
    /// <summary>
    /// S8 look items: each level's lights and post-processing (item 8).
    /// </summary>
    public class LookSmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public LookSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>Item 8: the level's look is on (lights, volume, camera post, player light, unlit player and telegraphs).</summary>
        public void Lighting(string tag, int level, FloorGenerator generator)
        {
            var lighting = UnityEngine.Object.FindAnyObjectByType<LevelLighting>();
            check(lighting != null && lighting.Look != null && lighting.Look.name.EndsWith($"L{level}"),
                $"{tag} look: LevelLighting with LevelLook_L{level} ({(lighting != null && lighting.Look != null ? lighting.Look.name : "none")})");
            if (lighting == null || lighting.Look == null)
                return;
            LevelLookData look = lighting.Look;

            VolumeProfile profile = lighting.Profile;
            bool bloom = profile != null && profile.TryGet(out Bloom b) && b.active && Mathf.Approximately(b.intensity.value, look.bloomIntensity);
            bool vignette = profile != null && profile.TryGet(out Vignette v) && v.active && Mathf.Approximately(v.intensity.value, look.vignetteIntensity);
            bool grading = profile != null && profile.TryGet(out ColorAdjustments c) && c.active && Mathf.Approximately(c.saturation.value, look.saturation);
            check(bloom && vignette && grading, $"{tag} look: volume has bloom {bloom}, vignette {vignette}, colour grading {grading}");

            Camera camera = Camera.main;
            var data = camera != null ? camera.GetComponent<UniversalAdditionalCameraData>() : null;
            check(data != null && data.renderPostProcessing, $"{tag} look: camera renders post-processing");

            Light2D global = null;
            foreach (Light2D l in UnityEngine.Object.FindObjectsByType<Light2D>())
                if (l.lightType == Light2D.LightType.Global)
                    global = l;
            check(global != null && Mathf.Approximately(global.intensity, look.globalIntensity) && global.color == look.globalColor,
                $"{tag} look: global light {global?.color} x{global?.intensity}");

            check(lighting.PlayerLight != null && lighting.PlayerLight.transform.IsChildOf(PlayerLocator.PlayerTransform),
                $"{tag} look: the player carries a light");
            bool playerUnlit = PlayerLocator.Player != null;
            if (playerUnlit)
                foreach (SpriteRenderer sr in PlayerLocator.Player.GetComponentsInChildren<SpriteRenderer>(true))
                    playerUnlit &= sr.sharedMaterial == lighting.UnlitMaterial;
            check(playerUnlit && lighting.UnlitMaterial != null, $"{tag} look: the player's sprites are unlit (brightest)");
            check(Telegraph.DefaultMaterial != null && Telegraph.DefaultMaterial == lighting.UnlitMaterial,
                $"{tag} look: telegraphs are drawn unlit (red stays red)");

            int expected = generator != null ? generator.AllRooms.Count * Mathf.Min(look.accentsPerRoom, 4) : 0;
            check(look.accentColors.Count == 0 || lighting.Accents.Count == expected,
                $"{tag} look: {lighting.Accents.Count} accent lights in {generator?.AllRooms.Count} rooms (expected {expected})");
            log($"{tag} look: {look.name} global {look.globalColor} bloom {look.bloomIntensity} vignette {look.vignetteIntensity}");
        }
    }
}
