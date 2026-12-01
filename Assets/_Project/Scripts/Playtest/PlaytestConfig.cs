using Game.Core;
using UnityEngine;

namespace Game.Playtest
{
    /// <summary>
    /// PLAYTEST ONLY (Dec 1 class playtest; remove with PlaytestMode). The one toggle for the playtest() option and its
    /// numbers (Data/Meta/PlaytestConfig.asset). Enabled off = no playtest() button anywhere.
    /// </summary>
    [CreateAssetMenu(fileName = "PlaytestConfig", menuName = "Unprompted/Playtest Config")]
    public class PlaytestConfig : ScriptableObject
    {
        [Tooltip("The single switch: show playtest() on the title screen.")]
        [SerializeField] private bool enabled = true;
        [Tooltip("Save slot (file name) used by playtest runs. Never the real save.")]
        [SerializeField] private string slotName = "playtest";
        [Tooltip("A playtest run is won after this level's boss.")]
        [SerializeField, Min(1)] private int endAfterLevel = 1;
        [Tooltip("The card after that boss: line 1 = title, line 2 = subtitle (docs/story.md `playtest-thanks`).")]
        [SerializeField] private DialogueData thanksCard;
        [Tooltip("Shown on the desk's later levels during a playtest (they can't be started).")]
        [SerializeField] private string lockedLevelNote = "full game only";

        public bool Enabled => enabled;
        public string SlotName => slotName;
        public int EndAfterLevel => endAfterLevel;
        public DialogueData ThanksCard => thanksCard;
        public string LockedLevelNote => lockedLevelNote;
    }
}
