using System;
using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Goes on a Door object together with a trigger collider that fills the doorway gap.
    /// When the player walks into it and the door is connected, not locked and not sealed, the player is
    /// moved to the connected door's EntryPoint in the neighbouring room (rooms don't touch; doors are
    /// the only way between them). The camera snaps there through RoomEntered (see CameraRoomSnap).
    /// </summary>
    [RequireComponent(typeof(Door), typeof(Collider2D))]
    public class DoorTransition : MonoBehaviour
    {
        [Tooltip("Tag on the player's collider or on the object that has its Rigidbody2D.")]
        [SerializeField] private string playerTag = "Player";
        [Tooltip("Seconds after a transition before any door works again, so you can't bounce straight back.")]
        [SerializeField, Min(0f)] private float cooldown = 0.35f;

        private static float lastTransitionTime = float.NegativeInfinity;
        private Door door;

        /// <summary>Raised after the player is moved: the door they left by and the door they arrived at.</summary>
        public static event Action<Door, Door> PlayerTransitioned;

        private void Awake()
        {
            door = GetComponent<Door>();
            if (!GetComponent<Collider2D>().isTrigger)
                Debug.LogWarning($"DoorTransition '{name}': the collider should have Is Trigger ticked.", this);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryTransition(other);

        // Also while standing in the doorway, e.g. waiting for the doors to unlock.
        private void OnTriggerStay2D(Collider2D other) => TryTransition(other);

        private void TryTransition(Collider2D other)
        {
            if (Time.time < lastTransitionTime + cooldown || !IsPlayer(other, out Rigidbody2D body))
                return;
            if (door.IsLocked || door.IsSealed || !door.IsConnected)
                return;
            Room room = door.Room;
            if (room != null && room.IsLocked)
                return;

            Door arrival = door.ConnectedDoor;
            Vector2 target = arrival.EntryPoint.position;
            body.position = target;
            body.transform.position = target;
            body.linearVelocity = Vector2.zero;
            lastTransitionTime = Time.time;
            PlayerTransitioned?.Invoke(door, arrival);
        }

        private bool IsPlayer(Collider2D other, out Rigidbody2D body)
        {
            body = other.attachedRigidbody;
            if (body == null)
                return false;
            return other.CompareTag(playerTag) || body.CompareTag(playerTag);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lastTransitionTime = float.NegativeInfinity;
            PlayerTransitioned = null;
        }
    }
}
