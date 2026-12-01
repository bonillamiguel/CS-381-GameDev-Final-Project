using Game.Core;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// Bleeding (the Creeks of Ketchup upgrade). Added to an enemy at runtime by PlayerUpgradeEffects: every hit
    /// adds a stack (up to MaxStacks) and refreshes the duration; every tick it deals damagePerStack x stacks per
    /// second. The ticks have no direction (shields don't block them) and no knockback, and their Source is the
    /// enemy itself, so they don't trigger on-hit upgrades again. Removes itself when the bleed runs out.
    /// </summary>
    public class BleedStatus : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float tickInterval = 0.5f;

        private Health health;
        private float damagePerStack;
        private int maxStacks = 1;
        private float duration = 3f;
        private float endTime;
        private float nextTick;

        public int Stacks { get; private set; }

        private void Awake() => health = GetComponent<Health>();

        /// <summary>Adds one stack and restarts the timer.</summary>
        public void AddStack(float damagePerStackPerSecond, int stackLimit, float seconds)
        {
            damagePerStack = damagePerStackPerSecond;
            maxStacks = Mathf.Max(1, stackLimit);
            duration = Mathf.Max(0.1f, seconds);
            Stacks = Mathf.Min(maxStacks, Stacks + 1);
            endTime = Time.time + duration;
            if (nextTick <= Time.time)
                nextTick = Time.time + tickInterval;
        }

        private void Update()
        {
            if (health == null || health.IsDead || Time.time >= endTime)
            {
                Destroy(this);
                return;
            }
            if (Time.time < nextTick)
                return;
            nextTick += tickInterval;
            float amount = damagePerStack * Stacks * tickInterval;
            health.TakeDamage(new DamageInfo(amount, Team.Player, gameObject));
        }
    }
}
