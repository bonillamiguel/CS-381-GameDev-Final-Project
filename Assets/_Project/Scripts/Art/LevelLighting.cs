using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Art
{
    /// <summary>
    /// Applies a LevelLookData to the scene (S8): the global 2D light, a light that follows the player, coloured accent
    /// lights in every room of the floor (when there's a FloorGenerator), and a global post-processing volume (bloom,
    /// vignette, colour adjustments) built from the look at runtime. The player's and the telegraphs' sprites use the
    /// unlit material when the look says so. S12: when the look has an enemy-shot outline, every enemy bullet launched in
    /// the scene gets it (the Core: a solid dark ring on its white floor).
    /// </summary>
    public class LevelLighting : MonoBehaviour
    {
        [SerializeField] private LevelLookData look;
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Volume volume;
        [Tooltip("Optional: the floor whose rooms get accent lights.")]
        [SerializeField] private FloorGenerator generator;
        [Tooltip("URP's Sprite-Unlit-Default.")]
        [SerializeField] private Material unlitMaterial;

        private readonly List<Light2D> accents = new List<Light2D>();
        private readonly List<float> accentSeeds = new List<float>();
        private Transform accentRoot;
        private VolumeProfile profile;

        public LevelLookData Look => look;
        public Light2D PlayerLight { get; private set; }
        public IReadOnlyList<Light2D> Accents => accents;
        public VolumeProfile Profile => profile;
        public Material UnlitMaterial => unlitMaterial;
        /// <summary>Enemy shots restyled with the look's outline (smoke).</summary>
        public int ShotsOutlined { get; private set; }

        private bool OutlinesShots => look != null && look.enemyShotOutline.a > 0f;

        private void Awake()
        {
            ApplyGlobal();
            BuildVolume();
            if (look != null && look.telegraphsUnlit)
                Game.Combat.Telegraph.DefaultMaterial = unlitMaterial;
        }

        private void OnEnable()
        {
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
            if (generator != null)
                generator.Generated += HandleGenerated;
            if (OutlinesShots)
                Game.Combat.Projectile.Launched += HandleShot;
        }

        private void OnDisable()
        {
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            if (generator != null)
                generator.Generated -= HandleGenerated;
            Game.Combat.Projectile.Launched -= HandleShot;
            if (Game.Combat.Telegraph.DefaultMaterial == unlitMaterial)
                Game.Combat.Telegraph.DefaultMaterial = null;
        }

        private void Start()
        {
            if (generator != null && generator.AllRooms.Count > 0)
                HandleGenerated(generator); // built in Awake, before this listened
            if (PlayerLight == null && Game.Combat.PlayerLocator.Player != null)
                HandlePlayerSpawned(Game.Combat.PlayerLocator.Player);
        }

        private void ApplyGlobal()
        {
            if (look == null || globalLight == null)
                return;
            globalLight.color = look.globalColor;
            globalLight.intensity = look.globalIntensity;
        }

        private void BuildVolume()
        {
            if (look == null || volume == null)
                return;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = $"{look.name} (runtime)";
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(look.bloomIntensity);
            bloom.threshold.Override(look.bloomThreshold);
            bloom.scatter.Override(look.bloomScatter);
            bloom.tint.Override(look.bloomTint);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(look.vignetteIntensity);
            vignette.color.Override(look.vignetteColor);
            vignette.smoothness.Override(0.45f);
            ColorAdjustments grading = profile.Add<ColorAdjustments>(true);
            grading.postExposure.Override(look.postExposure);
            grading.contrast.Override(look.contrast);
            grading.saturation.Override(look.saturation);
            grading.colorFilter.Override(look.colorFilter);
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.profile = profile;
        }

        /// <summary>S12: an enemy bullet gets the look's outline (pooled shots are restyled on every launch; cheap).</summary>
        private void HandleShot(Game.Combat.Projectile shot)
        {
            if (shot == null || shot.Team == Team.Player || !OutlinesShots)
                return;
            if (!shot.TryGetComponent(out SpriteOutline outline))
            {
                if (!shot.TryGetComponent(out SpriteRenderer _))
                    return;
                outline = shot.gameObject.AddComponent<SpriteOutline>();
            }
            outline.SetStyle(look.enemyShotOutline, look.enemyShotOutlinePixels, true);
            ShotsOutlined++;
        }

        private void HandlePlayerSpawned(GameObject player)
        {
            if (look == null || player == null)
                return;
            if (look.playerUnlit && unlitMaterial != null)
                foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
                    sr.sharedMaterial = unlitMaterial;
            if (!look.playerLight || PlayerLight != null)
                return;
            var go = new GameObject("PlayerLight");
            go.transform.SetParent(player.transform, false);
            PlayerLight = go.AddComponent<Light2D>();
            PlayerLight.lightType = Light2D.LightType.Point;
            PlayerLight.color = look.playerLightColor;
            PlayerLight.intensity = look.playerLightIntensity;
            PlayerLight.pointLightOuterRadius = look.playerLightRadius;
            PlayerLight.pointLightInnerRadius = look.playerLightRadius * 0.25f;
            PlayerLight.falloffIntensity = 0.7f;
        }

        private void HandleGenerated(FloorGenerator _)
        {
            if (accentRoot != null)
                Destroy(accentRoot.gameObject);
            accents.Clear();
            accentSeeds.Clear();
            if (look == null || look.accentColors.Count == 0 || look.accentsPerRoom <= 0 || generator == null)
                return;
            accentRoot = new GameObject("AccentLights").transform;
            Vector2[] corners = { new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, -1f) };
            int colour = 0;
            foreach (Room room in generator.AllRooms)
            {
                if (room == null)
                    continue;
                Vector2 half = room.Size * 0.5f * look.accentInset;
                for (int i = 0; i < look.accentsPerRoom && i < corners.Length; i++)
                {
                    var go = new GameObject($"Accent {room.name} {i}");
                    go.transform.SetParent(accentRoot, false);
                    go.transform.position = (Vector2)room.transform.position + Vector2.Scale(corners[i], half);
                    var light = go.AddComponent<Light2D>();
                    light.lightType = Light2D.LightType.Point;
                    light.color = look.accentColors[colour++ % look.accentColors.Count];
                    light.intensity = look.accentIntensity;
                    light.pointLightOuterRadius = look.accentRadius;
                    light.pointLightInnerRadius = look.accentRadius * 0.15f;
                    light.falloffIntensity = 0.8f;
                    accents.Add(light);
                    accentSeeds.Add(Random.value * 100f);
                }
            }
        }

        private void Update()
        {
            if (look == null || look.accentFlicker <= 0f)
                return;
            float t = Time.time;
            for (int i = 0; i < accents.Count; i++)
            {
                if (accents[i] == null)
                    continue;
                // Neon: mostly steady, with short drops.
                float n = Mathf.PerlinNoise(accentSeeds[i], t * 3f);
                float drop = n < 0.25f ? look.accentFlicker : 0f;
                accents[i].intensity = look.accentIntensity * (1f - drop);
            }
        }

        private void OnDestroy()
        {
            if (profile != null)
                Destroy(profile);
        }
    }
}
