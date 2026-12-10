using System;
using System.Collections.Generic;
using Game.Core;
using Game.Player;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Something in a level the player can read with the interact key (E): a message an old player left on the ground in
    /// Elden Necklace, a note from Employee 4472. Its text is lines of a DialogueData (docs/story.md), shown in the dialogue
    /// box by the scene's ReadableReader. While the player stands on its trigger it claims the interact key
    /// (InteractFocus), so E reads instead of drinking the flask.
    /// Placed by GroundMessages / NoteSpawner, which set what it shows with Show().
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Readable : MonoBehaviour
    {
        [SerializeField] private DialogueData source;
        [Tooltip("First line of Source to show (-1 = every line).")]
        [SerializeField, Min(-1)] private int firstLine = -1;
        [SerializeField, Min(1)] private int lineCount = 1;
        [Tooltip("Shown at the bottom of the screen while the player is on it.")]
        [SerializeField] private string prompt = "[E] read";
        [Tooltip("Tag on the player's collider or on the object that has its Rigidbody2D.")]
        [SerializeField] private string playerTag = "Player";

        private static readonly List<Readable> inRange = new List<Readable>();

        /// <summary>Readables the player stands on, most recent last.</summary>
        public static IReadOnlyList<Readable> InRange => inRange;

        /// <summary>The one E reads: the last one the player stepped onto, or null.</summary>
        public static Readable Current
        {
            get
            {
                inRange.RemoveAll(r => r == null);
                return inRange.Count > 0 ? inRange[inRange.Count - 1] : null;
            }
        }

        public DialogueData Source => source;
        public int FirstLine => firstLine < 0 ? 0 : firstLine;
        public int LineCount => firstLine < 0 ? (source != null ? source.Lines.Count : 0) : lineCount;
        public string Prompt => prompt;
        public bool PlayerInRange => inRange.Contains(this);
        public int TimesRead { get; private set; }

        /// <summary>The text (speaker: line) it shows, for the smoke test.</summary>
        public string Text
        {
            get
            {
                if (source == null)
                    return "";
                var parts = new List<string>();
                for (int i = FirstLine; i < FirstLine + LineCount && i < source.Lines.Count; i++)
                    parts.Add($"{source.Lines[i].speaker}: {source.Lines[i].text}");
                return string.Join("\n", parts);
            }
        }

        /// <summary>Raised each time it's read (the ReadableReader opened it).</summary>
        public event Action<Readable> Read;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => inRange.Clear();

        /// <summary>What it shows: count lines of data from line first (first -1 = all of them).</summary>
        public void Show(DialogueData data, int first, int count = 1, string promptText = null)
        {
            source = data;
            firstLine = first;
            lineCount = Mathf.Max(1, count);
            if (!string.IsNullOrEmpty(promptText))
                prompt = promptText;
        }

        /// <summary>Is there a readable under parent within radius of at? (Spawners keep them apart.)</summary>
        public static bool AnyWithin(Transform parent, Vector2 at, float radius)
        {
            if (parent == null)
                return false;
            foreach (Readable r in parent.GetComponentsInChildren<Readable>())
                if (Vector2.Distance(r.transform.position, at) < radius)
                    return true;
            return false;
        }

        /// <summary>Called by the ReadableReader when it opens this one.</summary>
        public void MarkRead()
        {
            TimesRead++;
            Read?.Invoke(this);
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other) || inRange.Contains(this))
                return;
            inRange.Add(this);
            InteractFocus.Claim(this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other))
                Leave();
        }

        private void OnDisable() => Leave();

        private void Leave()
        {
            inRange.Remove(this);
            InteractFocus.Release(this);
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
