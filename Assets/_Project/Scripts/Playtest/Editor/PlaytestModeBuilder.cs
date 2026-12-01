using Game.Meta;
using Game.Meta.EditorTools;
using Game.Story;
using Game.Story.EditorTools;
using Game.Tools.EditorTools;
using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Playtest.EditorTools
{
    /// <summary>
    /// PLAYTEST ONLY. Adds the PlaytestMode component to the scenes the scene builders make, with only that scene's
    /// references, and creates Data/Meta/PlaytestConfig.asset (create-only). Delete with Scripts/Playtest.
    /// </summary>
    public static class PlaytestModeBuilder
    {
        public const string ConfigPath = MetaAssetBuilder.Folder + "/PlaytestConfig.asset";

        public static PlaytestConfig Config()
        {
            var config = EditorAssetUtil.LoadOrCreate<PlaytestConfig>(ConfigPath);
            EditorAssetUtil.Set(config, ("thanksCard", StoryImporter.Get("playtest-thanks")));
            return config;
        }

        private static PlaytestMode Add(string name)
        {
            var mode = new GameObject(name).AddComponent<PlaytestMode>();
            EditorAssetUtil.Set(mode, ("config", Config()), ("progression", MetaAssetBuilder.Load()));
            return mode;
        }

        public static void AddToTitle(Button playtestButton) =>
            EditorAssetUtil.Set(Add("PlaytestMode"), ("playtestButton", playtestButton));

        public static void AddToOpening(OpeningSequence opening, Button skipButton) =>
            EditorAssetUtil.Set(Add("PlaytestMode"), ("opening", opening), ("skipButton", skipButton));

        public static void AddToHub(Game.Hub.HubDirector hub) =>
            EditorAssetUtil.Set(Add("PlaytestMode"), ("hub", hub));

        public static void AddToLevel(RunManager run, RunEndScreen endScreen) =>
            EditorAssetUtil.Set(Add("PlaytestMode"), ("run", run), ("endScreen", endScreen));
    }
}
