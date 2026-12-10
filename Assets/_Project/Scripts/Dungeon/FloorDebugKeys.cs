using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Dungeon
{
    /// <summary>
    /// Test helper for generated floors: F10 moves the player to the boss room's doorway (just inside it),
    /// so the boss can be tested without clearing every room. Works in the Editor only, unless
    /// Allow In Builds is ticked. Put it next to the FloorGenerator.
    /// </summary>
    public class FloorDebugKeys : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [SerializeField] private Key jumpToBossKey = Key.F10;
        [SerializeField] private bool allowInBuilds = false;

        private GameObject player;

        private void Awake()
        {
            if (!Application.isEditor && !allowInBuilds)
                Destroy(this);
            if (generator == null)
                generator = GetComponent<FloorGenerator>();
        }

        private void OnEnable() => GameEvents.PlayerSpawned += HandlePlayerSpawned;
        private void OnDisable() => GameEvents.PlayerSpawned -= HandlePlayerSpawned;
        private void HandlePlayerSpawned(GameObject spawned) => player = spawned;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard[jumpToBossKey].wasPressedThisFrame)
                return;
            Room boss = generator != null ? generator.LastRoom : null; // the boss room, or the exit room on a room floor
            if (boss == null || player == null)
            {
                Debug.Log("[FloorDebugKeys] No boss room or player yet.", this);
                return;
            }

            Vector2 target = boss.transform.position;
            foreach (Door door in boss.Doors)
                if (door != null && door.IsConnected)
                    target = door.EntryPoint.position;

            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = target;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = target;
            Debug.Log($"[FloorDebugKeys] Moved the player into {boss.name}.", boss);
        }
    }
}
