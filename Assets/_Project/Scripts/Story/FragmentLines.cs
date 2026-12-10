using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Each imagination fragment is a trace a real person left in the archive's files (docs/script-v2.md, "Daniel's
    /// arc"). When he takes one (GameEvents.FragmentCollected), his line for it plays (`fragment-&lt;id&gt;`, docs/story.md)
    /// once the fragment screen has closed.
    /// </summary>
    public class FragmentLines : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public UpgradeData fragment;
            public DialogueData line;
        }

        [SerializeField] private DialogueRunner runner;
        [SerializeField] private List<Entry> lines = new List<Entry>();
        [Tooltip("Longest wait (real seconds) for the fragment screen or another line to close.")]
        [SerializeField, Min(1f)] private float waitLimit = 20f;

        /// <summary>The last line played for a pickup (smoke test).</summary>
        public DialogueData LastPlayed { get; private set; }

        private void OnEnable() => GameEvents.FragmentCollected += HandleCollected;
        private void OnDisable() => GameEvents.FragmentCollected -= HandleCollected;

        public DialogueData LineFor(UpgradeData fragment)
        {
            foreach (Entry e in lines)
                if (e != null && e.fragment != null && e.fragment == fragment)
                    return e.line;
            return null;
        }

        private void HandleCollected(UpgradeData fragment)
        {
            DialogueData line = LineFor(fragment);
            if (line != null)
                StartCoroutine(PlayWhenFree(line));
        }

        private IEnumerator PlayWhenFree(DialogueData line)
        {
            yield return null;
            float giveUp = Time.realtimeSinceStartup + waitLimit;
            while (Time.realtimeSinceStartup < giveUp && (runner == null || runner.IsPlaying || GamePause.IsPaused))
                yield return null;
            if (runner != null && runner.Play(line))
                LastPlayed = line;
        }
    }
}
