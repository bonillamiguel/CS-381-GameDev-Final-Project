using System;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// The save file: SaveData as JSON in Application.persistentDataPath. One slot is active at a time:
    ///   "save"     the real save (continue / new game);
    ///   any other  a separate file, e.g. the playtest slot, which never touches the real save.
    /// Every change goes through here and is written straight away (Save()).
    ///
    ///   SaveSystem.UseSlot(SaveSystem.MainSlot);  SaveSystem.Wipe();          // new game
    ///   SaveSystem.Data.credits ...               SaveSystem.AddCredits(25);  // raises GameEvents.CreditsChanged
    ///
    /// With -smoketest on the command line, every slot lives in a "smoketest" subfolder, so the smoke test never
    /// touches a player's saves.
    /// </summary>
    public static class SaveSystem
    {
        public const string MainSlot = "save";
        private const string SmokeFlag = "-smoketest";
        private const string SmokeFolder = "smoketest";

        private static SaveData data;
        private static string slot = MainSlot;
        private static string rootOverride;

        /// <summary>The active slot's data (loaded on first use; a fresh SaveData if there is no file).</summary>
        public static SaveData Data => data ??= Load(slot);

        public static string Slot => slot;
        public static bool IsMainSlot => slot == MainSlot;

        public static string Folder => rootOverride ?? Application.persistentDataPath;
        public static string PathOf(string slotName) => Path.Combine(Folder, slotName + ".json");
        public static string FilePath => PathOf(slot);

        /// <summary>True if the slot has a file (Continue only shows when the real save exists).</summary>
        public static bool Exists(string slotName = MainSlot) => File.Exists(PathOf(slotName));

        /// <summary>Switches the active slot (and loads it). Everything after this reads and writes that file.</summary>
        public static void UseSlot(string slotName)
        {
            slot = string.IsNullOrEmpty(slotName) ? MainSlot : slotName;
            data = Load(slot);
        }

        /// <summary>Deletes the active slot's file and starts it fresh (new game / playtest).</summary>
        public static void Wipe()
        {
            try
            {
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Couldn't delete {FilePath}: {e.Message}");
            }
            data = new SaveData();
            Save();
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
                if (File.Exists(FilePath))
                    File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Couldn't write {FilePath}: {e.Message}");
            }
        }

        public static void AddCredits(int amount)
        {
            if (amount == 0)
                return;
            Data.credits = Mathf.Max(0, Data.credits + amount);
            Save();
            GameEvents.RaiseCreditsChanged(Data.credits, amount);
        }

        /// <summary>Spends credits if there are enough. False (and nothing changes) if not.</summary>
        public static bool TrySpend(int amount)
        {
            if (amount < 0 || Data.credits < amount)
                return false;
            AddCredits(-amount);
            return true;
        }

        private static SaveData Load(string slotName)
        {
            string path = PathOf(slotName);
            try
            {
                if (File.Exists(path))
                    return JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) ?? new SaveData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Couldn't read {path} ({e.Message}); starting a fresh save.");
            }
            return new SaveData();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            data = null;
            slot = MainSlot;
            rootOverride = Array.IndexOf(Environment.GetCommandLineArgs(), SmokeFlag) >= 0
                ? Path.Combine(Application.persistentDataPath, SmokeFolder)
                : null;
        }
    }
}
