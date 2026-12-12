using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// The fragment floating in a fragment room (#40). The FragmentScreen opens when the player walks in; it stays until
    /// a fragment is taken in its room (leaving without one keeps it, S5 playtest). Talks only through GameEvents.
    /// </summary>
    public class FragmentVisual : MonoBehaviour
    {
        private GameObject room;
        private bool inRoom; // the player is in this fragment's room (the last RoomEntered)
        private bool popped;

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
            inRoom = entered != null && entered == room;
            // Look pass 3: it pops in the first time you walk into its room.
            if (inRoom && !popped && TryGetComponent(out PopIn pop))
            {
                popped = true;
                pop.Play();
            }
        }

        private void HandleFragmentCollected(UpgradeData _)
        {
            if (inRoom)
                gameObject.SetActive(false);
        }
    }
}
