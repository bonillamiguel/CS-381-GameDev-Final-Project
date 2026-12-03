using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// The fragment floating in a fragment room (#40). The FragmentScreen opens the first time the player walks in; once
    /// a fragment has been taken there, or the player has been in and left, there's nothing left to take, so it goes away.
    /// Talks only through GameEvents.
    /// </summary>
    public class FragmentVisual : MonoBehaviour
    {
        private GameObject room;
        private bool visited;

        private void Awake()
        {
            var r = GetComponentInParent<Room>();
            room = r != null ? r.gameObject : null;
        }

        private void OnEnable()
        {
            GameEvents.RoomEntered += HandleRoomEntered;
            GameEvents.FragmentCollected += HandleFragmentCollected;
        }

        private void OnDisable()
        {
            GameEvents.RoomEntered -= HandleRoomEntered;
            GameEvents.FragmentCollected -= HandleFragmentCollected;
        }

        private void HandleRoomEntered(GameObject entered)
        {
            if (entered == room)
                visited = true;
            else if (visited)
                gameObject.SetActive(false);
        }

        private void HandleFragmentCollected(UpgradeData _)
        {
            if (visited)
                gameObject.SetActive(false);
        }
    }
}
