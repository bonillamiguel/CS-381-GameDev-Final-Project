using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Keeps Health's max HP equal to the MaxHealth stat, so upgrades like "maxHP += 15" work.
    /// Gaining max HP also heals by the difference (Health.SetMaxHealth).
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerStatsHolder))]
    public class PlayerHealthSync : MonoBehaviour
    {
        private Health health;
        private PlayerStatsHolder statsHolder;

        private void Awake()
        {
            health = GetComponent<Health>();
            statsHolder = GetComponent<PlayerStatsHolder>();
        }

        private void OnEnable() => statsHolder.Stats.Changed += Sync;
        private void OnDisable() => statsHolder.Stats.Changed -= Sync;
        private void Start() => Sync();

        private void Sync()
        {
            float max = Mathf.Max(1f, statsHolder.Stats.Get(StatType.MaxHealth));
            if (!Mathf.Approximately(max, health.Max))
                health.SetMaxHealth(max, healByDifference: true);
        }
    }
}
