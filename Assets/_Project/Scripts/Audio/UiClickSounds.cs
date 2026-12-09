using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Audio
{
    /// <summary>
    /// Plays the SoundBank's UI click when any Button in the scene is pressed (mouse or keyboard submit).
    /// Buttons are found by type (never by name), including ones that are hidden or made later (upgrade cards,
    /// level select): the scene is rescanned every few tenths of a second, and each button is hooked once.
    /// Sits on the AudioManager's object.
    /// </summary>
    [RequireComponent(typeof(AudioManager))]
    public class UiClickSounds : MonoBehaviour
    {
        [Tooltip("How often (real seconds) to look for new buttons.")]
        [SerializeField, Min(0.05f)] private float rescanSeconds = 0.25f;

        private readonly HashSet<Button> hooked = new HashSet<Button>();
        private AudioManager audioManager;
        private float nextScan;

        /// <summary>How many buttons have a click sound (for the smoke test).</summary>
        public int HookedCount => hooked.Count;

        private void Awake() => audioManager = GetComponent<AudioManager>();

        private void Update()
        {
            if (Time.unscaledTime < nextScan)
                return;
            nextScan = Time.unscaledTime + rescanSeconds;
            Rescan();
        }

        public void Rescan()
        {
            hooked.RemoveWhere(b => b == null);
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (hooked.Add(button))
                    button.onClick.AddListener(audioManager.PlayUiClick);
        }
    }
}
