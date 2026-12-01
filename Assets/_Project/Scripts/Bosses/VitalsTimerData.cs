using UnityEngine;

namespace Game.Bosses
{
    /// <summary>What happens when the vitals timer reaches zero.</summary>
    public enum VitalsExpiry
    {
        KillPlayer,      // the player dies at once
        DamageOverTime,  // the player loses damagePerSecond HP every second until the fight ends
    }

    /// <summary>
    /// Settings of the vitals timer in the final fight (see VitalsTimer). The player's body is still in the chair
    /// while they're inside the archive; the timer is how long it can keep going.
    /// </summary>
    [CreateAssetMenu(fileName = "Vitals_", menuName = "Unprompted/Vitals Timer")]
    public class VitalsTimerData : ScriptableObject
    {
        [Tooltip("Seconds from the start of the fight until the timer runs out.")]
        [SerializeField, Min(1f)] private float durationSeconds = 180f;
        [SerializeField] private VitalsExpiry onExpiry = VitalsExpiry.KillPlayer;
        [Tooltip("DamageOverTime only: HP per second once it has run out.")]
        [SerializeField, Min(0f)] private float damagePerSecond = 20f;

        public float DurationSeconds => durationSeconds;
        public VitalsExpiry OnExpiry => onExpiry;
        public float DamagePerSecond => damagePerSecond;
    }
}
