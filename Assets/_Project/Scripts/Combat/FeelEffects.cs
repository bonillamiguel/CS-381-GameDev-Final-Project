using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Game-feel effects from FeelData (S8 item 11): a burst of chunks in the enemy's colour and a flash ring when an
    /// enemy dies (bigger for bosses), a small spark on each hit, a muzzle flash on each shot, afterimages during a dash.
    /// One pooled set of sprites, drawn unlit. Listens to GameEvents and to the player's PlayerWeapon.Fired.
    /// </summary>
    public class FeelEffects : MonoBehaviour
    {
        [SerializeField] private FeelData feel;

        private class Bit
        {
            public SpriteRenderer R;
            public Vector2 Vel;
            public float Age, Life, Scale0, Scale1, Drag;
            public Color Colour;
            public bool Active;
        }

        private readonly List<Bit> pool = new List<Bit>();
        private int next;
        private Game.Player.PlayerWeapon weapon;
        private float trailUntil, trailNext;
        private readonly System.Random random = new System.Random(7);

        /// <summary>Since the game started (smoke).</summary>
        public static int Bursts { get; private set; }
        public static int Sparks { get; private set; }
        public static int MuzzleFlashes { get; private set; }
        public static int Afterimages { get; private set; }
        public static int FlashesAdded { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Bursts = Sparks = MuzzleFlashes = Afterimages = FlashesAdded = 0;

        private void OnEnable()
        {
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.BossDefeated += HandleBossDefeated;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.PlayerDashed += HandleDashed;
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
        }

        private void OnDisable()
        {
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.BossDefeated -= HandleBossDefeated;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.PlayerDashed -= HandleDashed;
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            if (weapon != null)
                weapon.Fired -= HandleFired;
        }

        private void Start()
        {
            if (weapon == null && PlayerLocator.Player != null)
                HandlePlayerSpawned(PlayerLocator.Player);
        }

        private void HandlePlayerSpawned(GameObject player)
        {
            if (weapon != null)
                weapon.Fired -= HandleFired;
            weapon = player != null ? player.GetComponentInChildren<Game.Player.PlayerWeapon>() : null;
            if (weapon != null)
                weapon.Fired += HandleFired;
        }

        private float Range(Vector2 r) => r.x + (float)random.NextDouble() * (r.y - r.x);

        private Bit Take()
        {
            if (pool.Count < feel.poolSize)
            {
                var go = new GameObject("Fx");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                if (feel.unlitMaterial != null)
                    r.sharedMaterial = feel.unlitMaterial;
                var b = new Bit { R = r };
                pool.Add(b);
                return b;
            }
            Bit oldest = pool[next];
            next = (next + 1) % pool.Count;
            return oldest;
        }

        private void Spawn(Sprite sprite, Color colour, Vector2 at, Vector2 vel, float life, float scale0, float scale1, float drag,
            int order, float angle = 0f, bool flip = false, Vector3? fullScale = null)
        {
            if (sprite == null)
                return;
            Bit b = Take();
            b.R.sprite = sprite;
            b.R.sortingOrder = order;
            b.R.flipX = flip;
            b.R.color = colour;
            b.R.enabled = true;
            b.R.transform.position = at;
            b.R.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            b.R.transform.localScale = fullScale ?? Vector3.one * scale0;
            b.Vel = vel;
            b.Age = 0f;
            b.Life = life;
            b.Scale0 = fullScale.HasValue ? -1f : scale0;
            b.Scale1 = scale1;
            b.Drag = drag;
            b.Colour = colour;
            b.Active = true;
        }

        // ---------- Bursts ----------

        private static Color ColourOf(GameObject go)
        {
            if (go == null)
                return Color.white;
            foreach (SpriteRenderer r in go.GetComponentsInChildren<SpriteRenderer>())
                if (r.sprite != null && r.enabled && r.color.a > 0.5f)
                    return new Color(r.color.r, r.color.g, r.color.b, 1f);
            return Color.white;
        }

        private void Burst(Vector2 at, Color colour, float multiplier)
        {
            if (feel == null)
                return;
            int count = Mathf.RoundToInt(feel.chunks * multiplier);
            for (int i = 0; i < count; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float speed = Range(feel.chunkSpeed) * (multiplier > 1f ? 1.4f : 1f);
                float size = Range(feel.chunkScale);
                Spawn(feel.chunkSprite, colour, at, dir * speed, Range(feel.chunkLifetime) * (multiplier > 1f ? 1.6f : 1f),
                    size, size * 0.2f, feel.chunkDrag, feel.effectsOrder, a * Mathf.Rad2Deg);
            }
            float ring = multiplier > 1f ? Mathf.Sqrt(multiplier) : 1f;
            Spawn(feel.ringSprite, feel.ringColor, at, Vector2.zero, feel.ringTime * ring, feel.ringScale.x * ring,
                feel.ringScale.y * ring, 0f, feel.effectsOrder + 1);
            Bursts++;
        }

        private void HandleEnemyKilled(GameObject enemy, EnemyData data)
        {
            if (enemy != null)
                Burst(enemy.transform.position, ColourOf(enemy), 1f);
        }

        private void HandleBossDefeated(GameObject boss)
        {
            if (boss != null && feel != null)
                Burst(boss.transform.position, ColourOf(boss), feel.bossMultiplier);
        }

        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info)
        {
            // Hit flash for anything that was built without one (it flashes from the next hit on).
            if (enemy != null && enemy.GetComponentInChildren<DamageFlash>() == null)
            {
                enemy.AddComponent<DamageFlash>();
                FlashesAdded++;
            }
            if (enemy == null || feel == null || feel.sparkChunks <= 0)
                return;
            Vector2 at = enemy.transform.position;
            for (int i = 0; i < feel.sparkChunks; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f;
                Spawn(feel.chunkSprite, feel.sparkColor, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * feel.sparkSpeed,
                    0.15f, 0.3f, 0.05f, feel.chunkDrag, feel.effectsOrder, a * Mathf.Rad2Deg);
            }
            Sparks++;
        }

        // ---------- Muzzle flash ----------

        private void HandleFired(Vector2 dir)
        {
            if (feel == null || weapon == null || feel.muzzleSprite == null)
                return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 at = (Vector2)weapon.Muzzle.position + dir.normalized * 0.35f;
            Spawn(feel.muzzleSprite, feel.muzzleColor, at, Vector2.zero, feel.muzzleTime, 0f, 0f, 0f, feel.muzzleOrder, angle,
                fullScale: new Vector3(feel.muzzleScale.x, feel.muzzleScale.y, 1f));
            MuzzleFlashes++;
        }

        // ---------- Dash afterimages ----------

        private void HandleDashed(Vector2 dir)
        {
            if (feel == null)
                return;
            trailUntil = Time.time + feel.trailDuration;
            trailNext = Time.time;
        }

        private void Afterimage()
        {
            GameObject player = PlayerLocator.Player;
            if (player == null)
                return;
            foreach (SpriteRenderer r in player.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r.sprite == null || !r.enabled || r.color.a < 0.5f || r.sortingOrder < 10)
                    continue;
                Spawn(r.sprite, feel.trailColor, r.transform.position, Vector2.zero, feel.trailLifetime, 0f, 0f, 0f,
                    feel.trailOrder, r.transform.eulerAngles.z, r.flipX, r.transform.lossyScale);
            }
            Afterimages++;
        }

        private void Update()
        {
            if (feel == null)
                return;
            float dt = Time.deltaTime;
            if (Time.time < trailUntil && Time.time >= trailNext)
            {
                trailNext = Time.time + feel.trailInterval;
                Afterimage();
            }
            foreach (Bit b in pool)
            {
                if (!b.Active)
                    continue;
                b.Age += dt;
                float k = b.Age / b.Life;
                if (k >= 1f)
                {
                    b.Active = false;
                    b.R.enabled = false;
                    continue;
                }
                if (b.Drag > 0f)
                    b.Vel *= Mathf.Max(0f, 1f - b.Drag * dt);
                b.R.transform.position += (Vector3)(b.Vel * dt);
                if (b.Scale0 >= 0f)
                    b.R.transform.localScale = Vector3.one * Mathf.Lerp(b.Scale0, b.Scale1, k);
                b.R.color = new Color(b.Colour.r, b.Colour.g, b.Colour.b, b.Colour.a * (1f - k * k));
            }
        }
    }
}
