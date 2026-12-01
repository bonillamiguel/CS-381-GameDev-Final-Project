using System;
using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// One per level scene. Freezes the game for a few hundredths of a second on impactful hits
    /// (slows Time.timeScale to slowScale, then puts it back). Never touches time while the game is
    /// paused (GamePause), and stops itself when a pause starts.
    ///   HitStop.Request(0.05f); // from anywhere
    /// </summary>
    public class HitStop : MonoBehaviour
    {
        [Header("Durations (real seconds)")]
        [SerializeField, Min(0f)] private float enemyHit = 0.02f;
        [SerializeField, Min(0f)] private float enemyCritHit = 0.05f;
        [SerializeField, Min(0f)] private float enemyKilled = 0.05f;
        [SerializeField, Min(0f)] private float playerHit = 0.08f;
        [SerializeField, Min(0f)] private float bossDefeated = 0.3f;
        [Tooltip("Time scale during the stop. 0 = full freeze.")]
        [SerializeField, Range(0f, 1f)] private float slowScale = 0.02f;
        [Tooltip("A stop never lasts longer than this, however many hits stack up.")]
        [SerializeField, Min(0f)] private float maxDuration = 0.35f;

        private static event Action<float> Requested;
        private float remaining;

        public static void Request(float seconds) => Requested?.Invoke(seconds);

        private void OnEnable()
        {
            Requested += Begin;
            GamePause.PausedChanged += HandlePausedChanged;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.EnemyKilled += HandleEnemyKilled;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.BossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            Requested -= Begin;
            GamePause.PausedChanged -= HandlePausedChanged;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.EnemyKilled -= HandleEnemyKilled;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.BossDefeated -= HandleBossDefeated;
            End();
        }

        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info) => Begin(info.IsCritical ? enemyCritHit : enemyHit);
        private void HandleEnemyKilled(GameObject enemy, EnemyData data) => Begin(enemyKilled);
        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => Begin(playerHit);
        private void HandleBossDefeated(GameObject boss) => Begin(bossDefeated);

        private void HandlePausedChanged(bool paused)
        {
            if (paused)
                remaining = 0f; // the pause owns time now; resuming sets it back to 1
        }

        private void Begin(float seconds)
        {
            if (seconds <= 0f || GamePause.IsPaused)
                return;
            remaining = Mathf.Min(Mathf.Max(remaining, seconds), maxDuration);
            Time.timeScale = slowScale;
        }

        private void Update()
        {
            if (remaining <= 0f)
                return;
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f)
                End();
        }

        private void End()
        {
            remaining = 0f;
            if (!GamePause.IsPaused)
                Time.timeScale = GamePause.NormalTimeScale; // 1, or slow motion
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Requested = null;
    }
}
