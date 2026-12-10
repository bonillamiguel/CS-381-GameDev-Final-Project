using System;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Put on the camera (next to CameraFollow). Shakes on hits, kills and boss deaths, and on request:
    ///   ScreenShake.Shake(0.3f, 0.2f);
    /// The offset is removed in Update and re-added after everything else in LateUpdate, so CameraFollow
    /// never sees it. Uses unscaled time so it works during hit-stop.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class ScreenShake : MonoBehaviour
    {
        [Header("Automatic shakes (amplitude in world units, duration in seconds)")]
        [SerializeField] private Vector2 playerHit = new Vector2(0.3f, 0.2f);
        [SerializeField] private Vector2 enemyHit = new Vector2(0.05f, 0.06f);
        [SerializeField] private Vector2 enemyCritHit = new Vector2(0.12f, 0.08f);
        [SerializeField] private Vector2 enemyKilled = new Vector2(0.12f, 0.1f);
        [SerializeField] private Vector2 bossDefeated = new Vector2(0.7f, 0.7f);
        [SerializeField, Min(0f)] private float maxAmplitude = 0.8f;
        [Tooltip("How fast the shake wobbles (noise, not random jumps; S8).")]
        [SerializeField, Min(0.1f)] private float frequency = 22f;
        [Tooltip("Falloff curve: 1 = linear, 2 = strong at first then quickly calm.")]
        [SerializeField, Min(0.5f)] private float falloffPower = 2f;
        [Tooltip("Shakes also tilt the view (degrees at full strength per unit of amplitude). Keep 0 with a Pixel Perfect Camera: a tilted view breaks the pixel grid.")]
        [SerializeField, Min(0f)] private float tilt = 0f;

        private static event Action<float, float> Requested;

        private Vector3 applied;
        private float appliedTilt;
        private float seed;

        /// <summary>The shake right now (smoke).</summary>
        public float Strength => timeLeft > 0f && duration > 0f ? amplitude * Mathf.Pow(Mathf.Clamp01(timeLeft / duration), falloffPower) : 0f;
        private float amplitude;
        private float duration;
        private float timeLeft;

        /// <summary>Starts or strengthens a shake on every ScreenShake in the scene.</summary>
        public static void Shake(float amplitude, float duration) => Requested?.Invoke(amplitude, duration);

        private void OnEnable()
        {
            Requested += Add;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.BossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            Requested -= Add;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.BossDefeated -= HandleBossDefeated;
            RemoveOffset();
        }

        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => Add(playerHit);
        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info) => Add(info.IsCritical ? enemyCritHit : enemyHit);
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Add(enemyKilled);
        private void HandleBossDefeated(GameObject boss) => Add(bossDefeated);

        private void Add(Vector2 shake) => Add(shake.x, shake.y);

        private void Add(float newAmplitude, float newDuration)
        {
            if (newAmplitude <= 0f || newDuration <= 0f)
                return;
            // Keep whichever shake is currently stronger.
            float currentStrength = timeLeft > 0f ? amplitude * (timeLeft / duration) : 0f;
            if (newAmplitude < currentStrength)
                return;
            amplitude = Mathf.Min(newAmplitude, maxAmplitude);
            duration = newDuration;
            timeLeft = newDuration;
        }

        private void Update() => RemoveOffset();

        private void LateUpdate()
        {
            if (timeLeft <= 0f)
                return;
            timeLeft -= Time.unscaledDeltaTime;
            float strength = Strength;
            // Perlin noise: a smooth wobble, and it doesn't use UnityEngine.Random (gameplay randomness stays the same).
            seed += Time.unscaledDeltaTime * frequency;
            Vector2 offset = new Vector2(Mathf.PerlinNoise(seed, 0.37f) * 2f - 1f, Mathf.PerlinNoise(0.71f, seed) * 2f - 1f) * strength;
            applied = new Vector3(offset.x, offset.y, 0f);
            transform.position += applied;
            appliedTilt = (Mathf.PerlinNoise(seed * 0.5f, 5.3f) * 2f - 1f) * tilt * strength;
            transform.rotation *= Quaternion.Euler(0f, 0f, appliedTilt);
        }

        private void RemoveOffset()
        {
            transform.position -= applied;
            applied = Vector3.zero;
            if (appliedTilt != 0f)
            {
                transform.rotation *= Quaternion.Euler(0f, 0f, -appliedTilt);
                appliedTilt = 0f;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Requested = null;
    }
}
