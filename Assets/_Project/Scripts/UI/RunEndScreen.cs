using System.Text;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Death screen and win screen. Shows on GameEvents.RunEnded (the RunManager raises it after the player
    /// dies, or after the final boss), with the level reached and the run's stats from RunStats.Current.
    /// Restart starts a fresh run from Restart Scene (the first level; empty = reload this scene);
    /// Main Menu loads the title scene. Texts are serialized.
    /// </summary>
    public class RunEndScreen : MonoBehaviour
    {
        [Tooltip("The whole screen; switched on when the run ends. Must be a child, not this object.")]
        [SerializeField] private GameObject root;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text statsText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private string titleScene = "Title";
        [Tooltip("Scene Restart loads: the first level, so a death in Level 2 or 3 starts a new run. Empty = reload this scene.")]
        [SerializeField] private string restartScene = "";

        [Header("Wording")]
        [SerializeField] private string deathTitle = "Unhandled exception: PlayerDied";
        [SerializeField] private string deathSubtitle = "// ASSIST: \"That's okay. I can just do it for you.\"";
        [SerializeField] private string vitalsTitle = "Unhandled exception: VitalsExpired";
        [SerializeField] private string vitalsSubtitle = "// ASSIST: \"You were away from your desk for too long. I finished it for you.\"";
        [SerializeField] private string winTitle = "Build succeeded.";
        [SerializeField] private string winSubtitle = "// ASSIST defeated. The archive is quiet. For now.";
        [SerializeField] private Color deathColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private Color winColor = new Color(0.45f, 0.9f, 0.5f);
        [SerializeField] private Color keyColor = new Color(0.34f, 0.61f, 0.84f);
        [SerializeField] private Color commentColor = new Color(0.42f, 0.6f, 0.33f);
        [Tooltip("After the final boss the restart button becomes continue() and loads this scene (the ending). Empty = no ending.")]
        [SerializeField] private string endingScene = "";
        [SerializeField] private string continueLabel = "> continue();";
        [SerializeField] private string killedByUnknown = "unknown";
        [SerializeField] private string killedByVitals = "ASSIST (vitals timer)";
        [SerializeField, Min(20)] private int maxUpgradeNamesChars = 90;
        [Tooltip("Suspicion tiers for the stats (optional).")]
        [SerializeField] private Game.Meta.SuspicionData suspicion;

        private void Awake()
        {
            restartButton.onClick.AddListener(Restart);
            mainMenuButton.onClick.AddListener(() => SceneFlow.Load(titleScene));
            root.SetActive(false);
        }

        /// <summary>The restart button: loads Restart Scene (the Hub), or reloads this scene if empty.</summary>
        public void Restart()
        {
            if (finalWin)
            {
                SceneFlow.Load(endingScene);
                return;
            }
            if (string.IsNullOrEmpty(restartScene))
                SceneFlow.ReloadCurrent();
            else
                SceneFlow.Load(restartScene);
        }

        /// <summary>Replaces the win title and subtitle (e.g. the playtest's thanks card after Level 1).</summary>
        public void OverrideWinText(string title, string subtitle)
        {
            winTitle = title ?? winTitle;
            winSubtitle = subtitle ?? "";
        }

        public bool IsShown => root != null && root.activeSelf;
        public string ShownTitle => titleText != null ? titleText.text : "";
        public string ShownStats => statsText != null ? statsText.text : "";

        private bool vitalsExpired;
        private bool finalWin;

        /// <summary>This is the victory after ASSIST: the button continues to the ending.</summary>
        public bool ContinuesToEnding => finalWin;

        private void OnEnable()
        {
            GameEvents.RunEnded += HandleRunEnded;
            GameEvents.VitalsExpired += HandleVitalsExpired;
        }

        private void OnDisable()
        {
            GameEvents.RunEnded -= HandleRunEnded;
            GameEvents.VitalsExpired -= HandleVitalsExpired;
        }

        private void HandleVitalsExpired() => vitalsExpired = true;

        private void HandleRunEnded(RunResult result)
        {
            bool won = result == RunResult.Won;
            finalWin = won && RunStats.Current.FinalBossDefeated && !string.IsNullOrEmpty(endingScene);
            Text restartLabel = restartButton.GetComponentInChildren<Text>();
            if (finalWin && restartLabel != null)
                restartLabel.text = continueLabel;
            bool timedOut = !won && vitalsExpired;
            titleText.text = won ? winTitle : timedOut ? vitalsTitle : deathTitle;
            titleText.color = won ? winColor : deathColor;
            subtitleText.text = won ? winSubtitle : timedOut ? vitalsSubtitle : deathSubtitle;
            statsText.text = StatsText(RunStats.Current);
            root.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        private string StatsText(RunStats stats)
        {
            var sb = new StringBuilder();
            string level = string.IsNullOrEmpty(stats.LevelName) ? $"{stats.LevelReached}" : $"{stats.LevelReached}  {Comment(stats.LevelName)}";
            Line(sb, "level_reached", level);
            Line(sb, "time", stats.TimeText);
            Line(sb, "rooms_cleared", stats.RoomsCleared.ToString());
            Line(sb, "kills", stats.EnemiesKilled.ToString());
            Line(sb, "damage_dealt", Mathf.RoundToInt(stats.DamageDealt).ToString());
            Line(sb, "damage_taken", Mathf.RoundToInt(stats.DamageTaken).ToString());

            var names = new StringBuilder();
            foreach (UpgradeData upgrade in stats.Upgrades)
            {
                if (names.Length > 0)
                    names.Append(", ");
                names.Append(upgrade.DisplayName);
            }
            Line(sb, "upgrades", names.Length > 0 ? $"{stats.Upgrades.Count}  {Comment(Shorten(names.ToString()))}" : "0");
            Line(sb, "fragments", stats.FragmentsCollected.ToString());
            Line(sb, "suspicion", SuspicionText(stats));
            Line(sb, "credits_earned", $"+{stats.CreditsEarned}");
            if (stats.Result == RunResult.Died)
            {
                string by = vitalsExpired ? killedByVitals : string.IsNullOrEmpty(stats.KilledBy) ? killedByUnknown : stats.KilledBy;
                Line(sb, "killed_by", $"\"{by}\"");
            }
            return sb.ToString();
        }

        /// <summary>"3  // tier 2" (the tier from Suspicion, if set).</summary>
        private string SuspicionText(RunStats stats)
        {
            int tier = suspicion != null ? suspicion.TierOf(stats.Suspicion) : 0;
            return tier > 0 ? $"{stats.Suspicion}  {Comment($"tier {tier}")}" : stats.Suspicion.ToString();
        }

        private string Shorten(string text) => text.Length <= maxUpgradeNamesChars ? text : text.Substring(0, maxUpgradeNamesChars) + "...";

        private void Line(StringBuilder sb, string key, string value) =>
            sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(keyColor)}>{key,-15}</color>= {value};\n");

        private string Comment(string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(commentColor)}>// {text}</color>";
    }
}
