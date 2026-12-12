using System.Collections.Generic;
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
        [SerializeField] private string winSubtitle = "// connection to ASSIST lost.";
        [Tooltip("ASSIST's line on dying, one per level (docs/story.md, `death-lines`); the vitals timer running out is a " +
                 "death in the Core. Without it, Death / Vitals Subtitle.")]
        [SerializeField] private DialogueData deathLines;
        [SerializeField] private string deathLineFormat = "// {0}: \"{1}\"";
        [SerializeField] private Color deathColor = new Color(1f, 0.3f, 0.3f);
        [SerializeField] private Color winColor = new Color(0.45f, 0.9f, 0.5f);
        [SerializeField] private Color keyColor = new Color(0.34f, 0.61f, 0.84f);
        [SerializeField] private Color commentColor = new Color(0.42f, 0.6f, 0.33f);
        [Tooltip("After the final boss the restart button becomes continue() and loads this scene (the ending). Empty = no ending.")]
        [SerializeField] private string endingScene = "";
        [SerializeField] private string continueLabel = "> continue();";
        [SerializeField] private string killedByUnknown = "unknown";
        [SerializeField] private string killedByVitals = "ASSIST (vitals timer)";
        [Tooltip("Longest stats line (characters) that fits the window on one line. The upgrades line keeps to it: whole " +
                 "names, then \"+N more\".")]
        [SerializeField, Min(30)] private int maxStatsLineChars = 70;
        [SerializeField] private string moreFormat = " +{0} more";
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
            subtitleText.text = won ? winSubtitle : DeathLine(timedOut);
            statsText.text = StatsText(RunStats.Current);
            root.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }

        public string ShownSubtitle => subtitleText != null ? subtitleText.text : "";

        /// <summary>ASSIST's line for where he died (the level reached; the vitals timer only runs in the Core).</summary>
        private string DeathLine(bool timedOut)
        {
            if (deathLines == null || deathLines.Lines.Count == 0)
                return timedOut ? vitalsSubtitle : deathSubtitle;
            int index = timedOut ? deathLines.Lines.Count - 1 : Mathf.Clamp(RunStats.Current.LevelReached - 1, 0, deathLines.Lines.Count - 1);
            DialogueLine line = deathLines.Lines[index];
            return string.Format(deathLineFormat, line.speaker, line.text);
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

            Line(sb, "upgrades", UpgradesText(stats));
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

        public int MaxStatsLineChars => maxStatsLineChars;

        /// <summary>
        /// "51  // Cold Pizza at 3 A.M., Gorilla Grip Arms x3 +23 more": the count, then whole names (stacks as xN) as long as
        /// the line fits Max Stats Line Chars, then how many more there are. Never cuts a name.
        /// </summary>
        private string UpgradesText(RunStats stats)
        {
            if (stats.Upgrades.Count == 0)
                return "0";
            var order = new List<UpgradeData>();
            foreach (UpgradeData u in stats.Upgrades)
                if (u != null && !order.Contains(u))
                    order.Add(u);
            string head = $"{stats.Upgrades.Count}  ";
            // key column (15) + "= " + head + "// " + ";" and room for " +NN more".
            int budget = maxStatsLineChars - 17 - head.Length - 3 - 1 - string.Format(moreFormat, 99).Length;
            var names = new StringBuilder();
            int shown = 0;
            foreach (UpgradeData u in order)
            {
                int copies = stats.CountOf(u);
                string name = copies > 1 ? $"{u.DisplayName} x{copies}" : u.DisplayName;
                int extra = (names.Length > 0 ? 2 : 0) + name.Length;
                if (shown > 0 && names.Length + extra > budget)
                    break;
                if (names.Length > 0)
                    names.Append(", ");
                names.Append(name);
                shown++;
            }
            if (shown < order.Count)
                names.Append(string.Format(moreFormat, order.Count - shown));
            return head + Comment(names.ToString());
        }

        private void Line(StringBuilder sb, string key, string value) =>
            sb.Append($"<color=#{ColorUtility.ToHtmlStringRGB(keyColor)}>{key,-15}</color>= {value};\n");

        private string Comment(string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(commentColor)}>// {text}</color>";
    }
}
