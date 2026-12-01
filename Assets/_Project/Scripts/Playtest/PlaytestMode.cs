using Game.Meta;
using Game.Story;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Playtest
{
    /// <summary>
    /// PLAYTEST ONLY (Dec 1 class playtest). Everything playtest-specific lives here, switched by PlaytestConfig.Enabled.
    /// Built into each scene with only the references that scene needs:
    ///   Title:    the playtest() button. It switches to the playtest save slot (wiped each time, the real save is never
    ///             touched) and plays the same flow as a new game.
    ///   Opening:  a skip_opening() button while a playtest is running.
    ///   Hub:      the desk only starts Level 1; later levels show as locked ("full game only").
    ///   Levels:   while a playtest is running the run is won after Level EndAfterLevel's boss, and the win screen shows
    ///             the thanks card (with the run's stats); its button goes back to the Hub.
    /// Remove: delete Scripts/Playtest, Data/Meta/PlaytestConfig.asset, the `playtest-thanks` section of docs/story.md, and
    /// the PlaytestModeBuilder calls in the scene builders (see the "Remove playtest option" issue).
    /// </summary>
    public class PlaytestMode : MonoBehaviour
    {
        [SerializeField] private PlaytestConfig config;
        [SerializeField] private ProgressionData progression;

        [Header("Title")]
        [SerializeField] private Button playtestButton;

        [Header("Opening")]
        [SerializeField] private OpeningSequence opening;
        [SerializeField] private Button skipButton;

        [Header("Hub")]
        [SerializeField] private Game.Hub.HubDirector hub;

        [Header("Levels")]
        [SerializeField] private RunManager run;
        [SerializeField] private RunEndScreen endScreen;

        /// <summary>A playtest run is going on (the playtest save slot is active).</summary>
        public static bool IsActive(PlaytestConfig config) =>
            config != null && config.Enabled && SaveSystem.Slot == config.SlotName;

        public bool Active => IsActive(config);
        public bool SkipVisible => skipButton != null && skipButton.gameObject.activeInHierarchy;

        private void Awake()
        {
            if (playtestButton != null)
            {
                playtestButton.gameObject.SetActive(config != null && config.Enabled);
                playtestButton.onClick.AddListener(StartPlaytest);
            }
            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(Active && opening != null);
                skipButton.onClick.AddListener(SkipOpening);
            }
            if (Active && hub != null)
                hub.LockLevelsAbove(config.EndAfterLevel, config.LockedLevelNote);
            if (Active && run != null)
                run.EndRunAfterLevel = config.EndAfterLevel;
            if (Active && endScreen != null && config.ThanksCard != null && config.ThanksCard.Lines.Count > 0)
            {
                var lines = config.ThanksCard.Lines;
                endScreen.OverrideWinText(lines[0].text, lines.Count > 1 ? lines[1].text : "");
            }
        }

        /// <summary>playtest(): a fresh playtest save (the real one is never opened for writing), then the Opening.</summary>
        public void StartPlaytest()
        {
            if (config == null || !config.Enabled || progression == null)
                return;
            SaveSystem.UseSlot(config.SlotName);
            SaveSystem.Wipe();
            RunStats.StartNew();
            SceneFlow.Load(progression.OpeningScene);
        }

        public void SkipOpening()
        {
            if (opening != null)
                opening.Skip();
        }
    }
}
