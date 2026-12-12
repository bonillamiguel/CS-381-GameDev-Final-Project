using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Game-feel tunables (S8 item 11): death bursts, hit sparks, the muzzle flash and the dash afterimages, played by
    /// FeelEffects. Data/Feel/Feel.asset, made create-only by FeelBuilder. (Hit flash: DamageFlash on every enemy and
    /// the player. Shake: ScreenShake on the camera. Camera lead: CameraFollow. Scene fades: SceneFader.)
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Feel", fileName = "Feel")]
    public class FeelData : ScriptableObject
    {
        [Tooltip("URP's Sprite-Unlit-Default: effects stay bright under the level's lights.")]
        public Material unlitMaterial;

        [Header("Death burst (enemy colour)")]
        public Sprite chunkSprite;
        [Min(0)] public int chunks = 9;
        public Vector2 chunkSpeed = new Vector2(3f, 7f);
        public Vector2 chunkLifetime = new Vector2(0.3f, 0.55f);
        public Vector2 chunkScale = new Vector2(0.35f, 0.6f);
        [Min(0f)] public float chunkDrag = 6f;
        public Sprite ringSprite;
        public Color ringColor = new Color(1f, 1f, 1f, 0.85f);
        [Min(0.01f)] public float ringTime = 0.2f;
        public Vector2 ringScale = new Vector2(0.6f, 2.2f);
        [Tooltip("Bosses: this many times the chunks and the ring size.")]
        [Min(1f)] public float bossMultiplier = 4f;

        [Header("Hit spark")]
        [Min(0)] public int sparkChunks = 3;
        public Color sparkColor = new Color(1f, 1f, 0.9f, 1f);
        [Min(0.1f)] public float sparkSpeed = 4f;

        [Header("Muzzle flash")]
        public Sprite muzzleSprite;
        public Color muzzleColor = new Color(1f, 1f, 0.75f, 0.95f);
        [Min(0.01f)] public float muzzleTime = 0.06f;
        public Vector2 muzzleScale = new Vector2(0.7f, 0.5f);

        [Header("Dash afterimages")]
        public Color trailColor = new Color(0.45f, 1f, 0.6f, 0.55f);
        [Min(0.01f)] public float trailDuration = 0.16f;
        [Min(0.01f)] public float trailInterval = 0.03f;
        [Min(0.01f)] public float trailLifetime = 0.22f;

        [Header("Sorting")]
        public int effectsOrder = 20;
        public int muzzleOrder = 16;
        public int trailOrder = 14;
        [Min(16)] public int poolSize = 220;
    }
}
