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
        public event Action<HubInteractable> Used;

        public void Use() => Used?.Invoke(this);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<HubWalker>() != null)
                PlayerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<HubWalker>() != null)
                PlayerInRange = false;
        }
    }
}
