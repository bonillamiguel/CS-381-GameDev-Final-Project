using System;
using UnityEngine;

namespace Game.Hub
{
    /// <summary>
    /// Something in the Hub he can use (the desk, the terminal): a trigger collider; while the HubWalker is inside it,
    /// the HubDirector shows Prompt and the interact key calls Use(), which raises Used.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HubInteractable : MonoBehaviour
    {
        [Tooltip("Shown at the bottom of the screen while he's in range, e.g. \"[E] desk.start_run();\"")]
        [SerializeField] private string prompt = "[E] use";

        public string Prompt => prompt;
        public bool PlayerInRange { get; private set; }
        /// <summary>How far he is from it (while in range; picks the closest when several are).</summary>
        public float DistanceToPlayer => walker != null ? Vector2.Distance(walker.position, transform.position) : float.MaxValue;
        private Transform walker;
        public event Action<HubInteractable> Used;

        public void Use() => Used?.Invoke(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            HubWalker w = other.GetComponentInParent<HubWalker>();
            if (w != null)
            {
                PlayerInRange = true;
                walker = w.transform;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<HubWalker>() != null)
                PlayerInRange = false;
        }
    }
}
