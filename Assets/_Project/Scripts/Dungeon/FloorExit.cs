using Game.Core;
using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// The way down in a room floor's exit room: stepping on it raises GameEvents.FloorExitReached once, and the
    /// RunManager moves the run to the next floor (after the floor's outro beat). Sits in the middle of the exit room,
    /// on a trigger collider. Built by RoomPrefabBuilder.AddFloorExit.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FloorExit : MonoBehaviour
    {
        [Tooltip("Tag on the player's collider or on the object that has its Rigidbody2D.")]
        [SerializeField] private string playerTag = "Player";

        public bool Used { get; private set; }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Used || !IsPlayer(other))
                return;
            Use();
        }

        /// <summary>Takes the exit (also used by the smoke test).</summary>
        public void Use()
        {
            if (Used)
                return;
            Used = true;
            GameEvents.RaiseFloorExitReached(gameObject);
        }

        private bool IsPlayer(Collider2D other)
        {
            if (other.CompareTag(playerTag))
                return true;
            Rigidbody2D body = other.attachedRigidbody;
            return body != null && body.CompareTag(playerTag);
        }
    }
}
