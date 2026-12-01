using System.Collections.Generic;
using UnityEngine;

namespace Game.Art
{
    /// <summary>
    /// Every sprite and tint the builders put on screen, by key (e.g. "l1.enemy.ranged", "player.body", "l2.floor").
    /// Data/Art/ArtLibrary.asset is created by Tools > Art > Create Art Library with the Kenney 1-Bit Pack defaults
    /// (docs/art.md lists them); Tools > Art > Apply Art Library (and Build Playable Scenes) copies it onto the prefabs,
    /// tiles and scenes. To swap in new art, change an entry here and run Apply: no code changes.
    /// Entries with no sprite only carry a colour (backgrounds, telegraph red, glow colours).
    /// </summary>
    [CreateAssetMenu(menuName = "Unprompted/Art Library", fileName = "ArtLibrary")]
    public class ArtLibrary : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            [SerializeField] private string key;
            [SerializeField] private Sprite sprite;
            [Tooltip("Multiplied with the sprite. White keeps a full-colour sprite as drawn.")]
            [SerializeField] private Color tint = Color.white;
            [Tooltip("Mirror the sprite, e.g. a gun drawn pointing left that should point right (+X).")]
            [SerializeField] private bool flipX;
            [Tooltip("Where it is used and what it was picked from.")]
            [SerializeField, TextArea(1, 3)] private string note;

            public string Key => key;
            public Sprite Sprite => sprite;
            public Color Tint => tint;
            public bool FlipX => flipX;
            public string Note => note;

            public Entry(string key, Sprite sprite, Color tint, bool flipX, string note)
            {
                this.key = key;
                this.sprite = sprite;
                this.tint = tint;
                this.flipX = flipX;
                this.note = note;
            }
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public Entry Find(string key)
        {
            foreach (Entry e in entries)
                if (e != null && e.Key == key)
                    return e;
            return null;
        }

        public bool Has(string key) => Find(key) != null;

        /// <summary>The entry's sprite, or null if there's no such key (or it has no sprite).</summary>
        public Sprite SpriteOf(string key) => Find(key)?.Sprite;

        /// <summary>The entry's tint, or the fallback if there's no such key.</summary>
        public Color TintOf(string key, Color fallback)
        {
            Entry e = Find(key);
            return e != null ? e.Tint : fallback;
        }

#if UNITY_EDITOR
        /// <summary>Editor builders: adds the entry, or replaces the one with the same key.</summary>
        public void Put(Entry entry)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].Key == entry.Key)
                {
                    entries[i] = entry;
                    return;
                }
            }
            entries.Add(entry);
        }

        /// <summary>Editor builders: keeps the entries in this key order (unknown keys go last, in their old order).</summary>
        public void SortBy(IList<string> order)
        {
            entries.Sort((a, b) =>
            {
                int ia = a != null ? order.IndexOf(a.Key) : -1, ib = b != null ? order.IndexOf(b.Key) : -1;
                if (ia < 0) ia = int.MaxValue;
                if (ib < 0) ib = int.MaxValue;
                return ia.CompareTo(ib);
            });
        }
#endif
    }
}
