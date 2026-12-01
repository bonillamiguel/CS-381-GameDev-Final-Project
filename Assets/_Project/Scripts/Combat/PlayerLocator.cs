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

        // After GameEvents clears its listeners (SubsystemRegistration), before the first scene loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Init()
        {
            Player = null;
            PlayerHealth = null;
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
        }

        private static void HandlePlayerSpawned(GameObject player)
        {
            Player = player;
            PlayerHealth = player != null ? player.GetComponent<Health>() : null;
        }
    }
}
