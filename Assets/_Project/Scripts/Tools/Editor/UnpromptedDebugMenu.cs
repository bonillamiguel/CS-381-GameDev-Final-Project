using Game.Core;
using Game.Meta;
using Game.Meta.EditorTools;
using Game.Story;
using UnityEditor;
using UnityEngine;

namespace Game.Tools.EditorTools
{
    /// <summary>
    /// Tools > Unprompted Debug (Editor only, never in a build). Works on the active save slot (the real save outside
    /// Play mode). Play-mode items are greyed out otherwise.
    /// </summary>
    public static class UnpromptedDebugMenu
    {
        private const string Menu = "Tools/Unprompted Debug/";
        private const int CreditsToAdd = 500;

        [MenuItem(Menu + "Skip the Opening")]
        private static void SkipOpening()
        {
            SaveSystem.Data.openingSeen = true;
            SaveSystem.Save();
            if (Application.isPlaying)
                Object.FindAnyObjectByType<OpeningSequence>()?.Skip();
            Debug.Log("[Debug] Opening marked as seen" + (Application.isPlaying ? " and skipped." : "."));
        }

        [MenuItem(Menu + "Add 500 Credits")]
        private static void AddCredits()
        {
            SaveSystem.AddCredits(CreditsToAdd);
            Debug.Log($"[Debug] Credits: {SaveSystem.Data.credits} ({SaveSystem.FilePath}).");
        }

        [MenuItem(Menu + "Unlock All Levels")]
        private static void UnlockAll()
        {
            ProgressionData progression = MetaAssetBuilder.Load();
            SaveSystem.Data.highestUnlockedLevel = progression != null ? progression.LevelCount : 3;
            SaveSystem.Save();
            Debug.Log($"[Debug] Levels 1-{SaveSystem.Data.highestUnlockedLevel} unlocked at the desk.");
        }

        [MenuItem(Menu + "Set Suspicion Tier/0")] private static void Tier0() => SetTier(0);
        [MenuItem(Menu + "Set Suspicion Tier/1")] private static void Tier1() => SetTier(1);
        [MenuItem(Menu + "Set Suspicion Tier/2")] private static void Tier2() => SetTier(2);
        [MenuItem(Menu + "Set Suspicion Tier/3")] private static void Tier3() => SetTier(3);

        [MenuItem(Menu + "Set Suspicion Tier/0", true)]
        [MenuItem(Menu + "Set Suspicion Tier/1", true)]
        [MenuItem(Menu + "Set Suspicion Tier/2", true)]
        [MenuItem(Menu + "Set Suspicion Tier/3", true)]
        [MenuItem(Menu + "Jump to the Ending", true)]
        private static bool PlayModeOnly() => Application.isPlaying;

        private static void SetTier(int tier)
        {
            var data = AssetDatabase.LoadAssetAtPath<SuspicionData>(MetaAssetBuilder.SuspicionPath);
            RunStats.Current.Suspicion = data != null ? data.ThresholdOf(tier) : tier;
            GameEvents.RaiseSuspicionChanged(RunStats.Current.Suspicion);
            Debug.Log($"[Debug] Suspicion {RunStats.Current.Suspicion} (tier {tier}).");
        }

        [MenuItem(Menu + "Jump to the Ending")]
        private static void JumpToEnding()
        {
            ProgressionData progression = MetaAssetBuilder.Load();
            SceneFlow.Load(progression != null ? progression.EndingScene : "Ending");
        }
    }
}
