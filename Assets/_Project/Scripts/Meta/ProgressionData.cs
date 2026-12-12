using System.Collections.Generic;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// Meta-progression tunables and scene names in one asset (Data/Meta/Progression.asset): credits earned,
    /// the permanent upgrades the Hub sells, the scenes the flow moves between, level select.
    /// </summary>
    [CreateAssetMenu(fileName = "Progression", menuName = "Unprompted/Progression")]
    public class ProgressionData : ScriptableObject
    {
        [Header("Credits")]
        [SerializeField, Min(0)] private int creditsPerRoomCleared = 10;
        [SerializeField, Min(0)] private int creditsPerBoss = 50;

        [Header("Permanent upgrades (Hub terminal)")]
        [SerializeField] private List<MetaUpgradeData> permanentUpgrades = new List<MetaUpgradeData>();

        [Header("Level select")]
        [Tooltip("Free upgrade picks for each level skipped when a run starts later than Level 1.")]
        [SerializeField, Min(0)] private int freePicksPerSkippedLevel = 4;

        [Header("Scenes (exact names in the build settings)")]
        [SerializeField] private string titleScene = "Title";
        [SerializeField] private string openingScene = "Opening";
        [SerializeField] private string hubScene = "Hub";
        [Tooltip("Archive Division, floor 31: the first morning, and the work day after every run.")]
        [SerializeField] private string workplaceScene = "Workplace";
        [SerializeField] private string endingScene = "Ending";
        [Tooltip("After the ending's credits (script v2): some years later, at his old desk.")]
        [SerializeField] private string epilogueScene = "Epilogue";
        [Tooltip("Level 1, 2, 3 in order.")]
        [SerializeField] private List<string> levelScenes = new List<string> { "Level1_Cyberjunk", "Level2_EldenNecklace", "Level3_Core" };

        public int CreditsPerRoomCleared => creditsPerRoomCleared;
        public int CreditsPerBoss => creditsPerBoss;
        public IReadOnlyList<MetaUpgradeData> PermanentUpgrades => permanentUpgrades;
        public int FreePicksPerSkippedLevel => freePicksPerSkippedLevel;
        public string TitleScene => titleScene;
        public string OpeningScene => openingScene;
        public string HubScene => hubScene;
        public string WorkplaceScene => workplaceScene;
        public string EndingScene => endingScene;
        public string EpilogueScene => epilogueScene;
        public int LevelCount => levelScenes.Count;

        /// <summary>Scene of level 1..LevelCount, or null.</summary>
        public string LevelScene(int level) => level >= 1 && level <= levelScenes.Count ? levelScenes[level - 1] : null;
    }
}
