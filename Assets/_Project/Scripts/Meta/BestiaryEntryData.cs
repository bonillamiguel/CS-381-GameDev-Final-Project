using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    public enum BestiaryKind { Enemy, Elite, Boss, Fragment }

    /// <summary>
    /// One entry of archive.index (the bestiary): an enemy, elite, boss or imagination fragment. Its text is a
    /// DialogueData (docs/story.md, `bestiary-&lt;id&gt;`) with one line per field, by speaker:
    ///   "archived from" the parody game it was archived from, "inspired by" the real game it's inspired by (in words),
    ///   "ASSIST" ASSIST's note, "4471" his note.
    /// An elite shows its base entry's "archived from" / "inspired by" and the shared elite notes. Unlocked (and saved)
    /// the first time the run meets one whose name is Unlock Key (BestiaryTracker).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Bestiary Entry", fileName = "Bestiary_")]
    public class BestiaryEntryData : ScriptableObject
    {
        public const string ArchivedFromSpeaker = "archived from";
        public const string InspiredBySpeaker = "inspired by";
        public const string AssistSpeaker = "ASSIST";
        public const string PlayerSpeaker = "4471";

        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private BestiaryKind kind;
        [Tooltip("1-3 = the area it's met in; 0 = none (his own fragments).")]
        [SerializeField, Range(0, 3)] private int area;
        [Tooltip("EnemyData.DisplayName (enemies, elites, bosses) or UpgradeData.DisplayName (fragments).")]
        [SerializeField] private string unlockKey;
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color tint = Color.white;
        [SerializeField] private DialogueData notes;
        [Tooltip("Elites: the base enemy's entry (its archived from / inspired by are shown).")]
        [SerializeField] private BestiaryEntryData eliteOf;

        public string Id => id;
        public string DisplayName => displayName;
        public BestiaryKind Kind => kind;
        public int Area => area;
        public string UnlockKey => string.IsNullOrEmpty(unlockKey) ? displayName : unlockKey;
        public Sprite Sprite => sprite;
        public Color Tint => tint;
        public DialogueData Notes => notes;
        public BestiaryEntryData EliteOf => eliteOf;

        public string ArchivedFrom => eliteOf != null ? eliteOf.ArchivedFrom : Line(ArchivedFromSpeaker);
        public string InspiredBy => eliteOf != null ? eliteOf.InspiredBy : Line(InspiredBySpeaker);
        public string AssistNote => Line(AssistSpeaker);
        public string PlayerNote => Line(PlayerSpeaker);

        private string Line(string speaker)
        {
            if (notes == null)
                return "";
            foreach (DialogueLine line in notes.Lines)
                if (line.speaker == speaker)
                    return line.text;
            return "";
        }
    }
}
