using Game.Combat;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Bosses
{
    /// <summary>
    /// The vitals timer of the final fight. Put it on the final boss's prefab (ASSIST): it starts when the boss
    /// spawns (the fight starts) and stops when the boss dies, the player dies or the object goes away.
    /// While running it raises GameEvents.VitalsTimerChanged (the HUD shows it) a few times a second. S19: it counts
    /// real time (GamePause.RealDeltaTime: his real heartbeat), so slow motion (Sandwichvistan) doesn't stretch it;
    /// it still stops while the game is paused. At zero it raises GameEvents.VitalsExpired and does what
    /// the VitalsTimerData says (kill the player, or damage over time).
    /// Editor only: F11 sets the timer to debugSkipTo seconds, to test the ending without waiting.
    /// </summary>
    public class VitalsTimer : MonoBehaviour
    {
        [SerializeField] private VitalsTimerData settings;
        [Tooltip("Seconds between HUD updates while running.")]
        [SerializeField, Min(0.02f)] private float updateInterval = 0.1f;
        [SerializeField] private Key debugSkipKey = Key.F11;
        [SerializeField, Min(0f)] private float debugSkipTo = 10f;

        private Health bossHealth;
        private float secondsLeft;
        private float nextUpdate;
        private float damageAccumulator;
        private bool running;
        private bool expired;

        public bool Running => running;
        public bool Expired => expired;
        public float SecondsLeft => secondsLeft;
        public float Duration => settings != null ? settings.DurationSeconds : 0f;

        private void Awake() => bossHealth = GetComponentInParent<Health>();

        private void OnEnable()
        {
            if (bossHealth != null)
                bossHealth.Died += HandleBossDied;
            GameEvents.PlayerDied += Stop;
        }

        private void OnDisable()
        {
            if (bossHealth != null)
                bossHealth.Died -= HandleBossDied;
            GameEvents.PlayerDied -= Stop;
            Stop();
        }

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError($"{name}: VitalsTimer has no VitalsTimerData.", this);
                return;
            }
            secondsLeft = settings.DurationSeconds;
            running = true;
            Send();
        }

        private void Update()
        {
            if (!running)
                return;

            if (Application.isEditor && Keyboard.current != null && Keyboard.current[debugSkipKey].wasPressedThisFrame)
                secondsLeft = Mathf.Min(secondsLeft, debugSkipTo);

            if (!expired)
            {
                secondsLeft = Mathf.Max(0f, secondsLeft - GamePause.RealDeltaTime);
                if (secondsLeft <= 0f)
                    Expire();
            }
            else if (settings.OnExpiry == VitalsExpiry.DamageOverTime)
            {
                DamagePlayerOverTime();
            }

            if (Time.unscaledTime >= nextUpdate)
                Send();
        }

        private void Expire()
        {
            expired = true;
            Send();
            Debug.Log("[VitalsTimer] Vitals ran out.", this);
            GameEvents.RaiseVitalsExpired();
            if (settings.OnExpiry == VitalsExpiry.KillPlayer && PlayerLocator.PlayerHealth != null)
                PlayerLocator.PlayerHealth.Kill(gameObject); // ignores invincibility: time's up
        }

        private void DamagePlayerOverTime()
        {
            Health player = PlayerLocator.PlayerHealth;
            if (player == null || player.IsDead)
                return;
            damageAccumulator += settings.DamagePerSecond * GamePause.RealDeltaTime;
            if (damageAccumulator < 1f)
                return;
            float amount = Mathf.Floor(damageAccumulator);
            damageAccumulator -= amount;
            player.TakeDamage(new DamageInfo(amount, Team.Neutral, gameObject));
        }

        private void HandleBossDied(DamageInfo killingBlow) => Stop();

        private void Stop()
        {
            if (!running)
                return;
            running = false;
            GameEvents.RaiseVitalsTimerChanged(secondsLeft, Duration, false);
        }

        private void Send()
        {
            nextUpdate = Time.unscaledTime + updateInterval;
            GameEvents.RaiseVitalsTimerChanged(secondsLeft, Duration, true);
        }
    }
}
