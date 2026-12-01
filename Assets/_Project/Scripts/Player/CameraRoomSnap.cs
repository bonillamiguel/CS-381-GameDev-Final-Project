using Game.Core;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Put next to CameraFollow. Jumps the camera onto the player whenever a room is entered, so going
    /// through a door (which moves the player to another room) doesn't make the camera slide across the void.
    /// </summary>
    [RequireComponent(typeof(CameraFollow))]
    public class CameraRoomSnap : MonoBehaviour
    {
        private CameraFollow follow;

        private void Awake() => follow = GetComponent<CameraFollow>();
        private void OnEnable() => GameEvents.RoomEntered += HandleRoomEntered;
        private void OnDisable() => GameEvents.RoomEntered -= HandleRoomEntered;

        private void HandleRoomEntered(GameObject room) => follow.SnapToTarget();
    }
}
