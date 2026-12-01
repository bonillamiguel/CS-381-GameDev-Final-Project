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

        private static event Action<float, float> Requested;

        private Vector3 applied;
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
            float strength = amplitude * Mathf.Clamp01(timeLeft / duration);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * strength;
            applied = new Vector3(offset.x, offset.y, 0f);
            transform.position += applied;
        }

        private void RemoveOffset()
        {
            transform.position -= applied;
            applied = Vector3.zero;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Requested = null;
    }
}
