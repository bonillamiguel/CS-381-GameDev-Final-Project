using System.Collections.Generic;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// archive.index: every bestiary entry, in the order the screen lists them (Data/Meta/Bestiary.asset, built by
    /// BestiaryBuilder). Unlocked entries are saved by id (SaveData.bestiary).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Bestiary", fileName = "Bestiary")]
    public class BestiaryData : ScriptableObject
    {
        [SerializeField] private List<BestiaryEntryData> entries = new List<BestiaryEntryData>();

        public IReadOnlyList<BestiaryEntryData> Entries => entries;

        /// <summary>The entry unlocked by this name (an enemy's or fragment's display name), or null.</summary>
        public BestiaryEntryData FindByKey(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            foreach (BestiaryEntryData e in entries)
                if (e != null && e.UnlockKey == key)
                    return e;
            return null;
        }

        public List<BestiaryEntryData> OfKind(BestiaryKind kind)
        {
            var list = new List<BestiaryEntryData>();
            foreach (BestiaryEntryData e in entries)
                if (e != null && e.Kind == kind)
                    list.Add(e);
            return list;
        }

        public bool IsUnlocked(BestiaryEntryData entry) => entry != null && SaveSystem.Data.HasBestiary(entry.Id);

        /// <summary>Unlocks the entry for this name (and saves). True if it was new.</summary>
        public bool Unlock(string key)
        {
            BestiaryEntryData entry = FindByKey(key);
            if (entry == null || !SaveSystem.Data.AddBestiary(entry.Id))
                return false;
            SaveSystem.Save();
            return true;
        }
    }
}
