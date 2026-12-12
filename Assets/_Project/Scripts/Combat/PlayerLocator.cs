using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Remembers the player from GameEvents.PlayerSpawned so enemies spawned later can find their target
    /// without GameObject.Find or a scene reference. Null until a player has spawned (or after it is destroyed).
    /// </summary>
    public static class PlayerLocator
    {
        public static GameObject Player { get; private set; }
        public static Health PlayerHealth { get; private set; }

        public static Transform PlayerTransform => Player != null ? Player.transform : null;
        public static bool PlayerAlive => Player != null && (PlayerHealth == null || !PlayerHealth.IsDead);
        /// <summary>Alive and not hidden: enemies only target the player when this is true.</summary>
        public static bool PlayerTargetable => PlayerAlive && !PlayerHidden;
        /// <summary>
        /// True for a moment after HideFor (e.g. the Bloodhound's Shuffle upgrade): enemies lose track. S19: real seconds
        /// (Time.unscaledTime), so slow motion doesn't stretch it.
        /// </summary>
        public static bool PlayerHidden => Time.unscaledTime < hiddenUntil;

        private static float hiddenUntil = -1f;
        private static float hiddenSince = -1f;

        /// <summary>
        /// S19 item 3: real seconds since the player went hidden (0 when not hidden). Enemies compare it with their own
        /// EnemyBase.LoseTrackSeconds: most stay lost for the whole hide, bosses only briefly, ASSIST never.
        /// </summary>
        public static float HiddenFor => PlayerHidden ? Time.unscaledTime - hiddenSince : 0f;

        /// <summary>Enemies lose track of the player for this many real seconds (they stop and wait).</summary>
        public static void HideFor(float seconds)
        {
            if (!PlayerHidden)
                hiddenSince = Time.unscaledTime;
            hiddenUntil = Mathf.Max(hiddenUntil, Time.unscaledTime + seconds);
        }

        // After GameEvents clears its listeners (SubsystemRegistration), before the first scene loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Init()
        {
            Player = null;
            PlayerHealth = null;
            hiddenUntil = -1f;
            hiddenSince = -1f;
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
        }

        private static void HandlePlayerSpawned(GameObject player)
        {
            Player = player;
            PlayerHealth = player != null ? player.GetComponent<Health>() : null;
            hiddenUntil = -1f;
        }
    }
}
