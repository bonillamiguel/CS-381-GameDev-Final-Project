using Game.Core;
using Game.Meta;
using UnityEngine;

namespace Game.Hub
{
    /// <summary>
    /// A thing in his apartment (docs/script-v2.md, "Things in the apartment"): it shows once its condition is met, and
    /// the interact key (through its HubInteractable) plays his line about it once; after that it's only scenery.
    /// Optionally ASSIST comments the first time it's there (at most one ASSIST line an evening; the HubDirector decides).
    /// </summary>
    public class ApartmentObject : MonoBehaviour
    {
        public enum Appears
        {
            Always,
            /// <summary>After a fragment (an archive.index entry id, e.g. "fridge-drawing") has been picked in a run.</summary>
            AfterFragment,
            /// <summary>After a run has first reached a level (the save's furthest level).</summary>
            AfterReachingLevel,
        }

        [Tooltip("Saved once his line has played (SaveData.apartmentSeen).")]
        [SerializeField] private string id = "window";
        [SerializeField] private Appears appears = Appears.Always;
        [Tooltip("AfterFragment: the archive.index entry id the fragment unlocks.")]
        [SerializeField] private string fragmentEntryId = "";
        [Tooltip("AfterReachingLevel: the level.")]
        [SerializeField, Min(1)] private int level = 2;
        [Tooltip("Hidden once this one shows (e.g. the closed laptop once it has been opened again).")]
        [SerializeField] private ApartmentObject replacedBy;
        [SerializeField] private HubInteractable interactable;
        [SerializeField] private DialogueData line;
        [Tooltip("Optional: ASSIST's comment, once, on an evening it's there.")]
        [SerializeField] private DialogueData assistLine;

        public string Id => id;
        public HubInteractable Interactable => interactable;
        public DialogueData Line => line;
        public DialogueData AssistLine => assistLine;
        public bool Seen => SaveSystem.Data.HasApartmentSeen(id);

        /// <summary>Its condition is met (and nothing replaces it).</summary>
        public bool Available
        {
            get
            {
                if (replacedBy != null && replacedBy != this && replacedBy.ConditionMet)
                    return false;
                return ConditionMet;
            }
        }

        public bool ConditionMet
        {
            get
            {
                SaveData save = SaveSystem.Data;
                switch (appears)
                {
                    case Appears.AfterFragment:
                        return save.HasBestiary(fragmentEntryId);
                    case Appears.AfterReachingLevel:
                        return save.furthestLevel >= level;
                    default:
                        return true;
                }
            }
        }

        /// <summary>Showing, and E still plays his line.</summary>
        public bool Usable => gameObject.activeSelf && interactable != null && interactable.gameObject.activeSelf;

        /// <summary>Shows or hides it; its use zone goes once the line has played.</summary>
        public void Refresh()
        {
            bool show = Available;
            if (gameObject.activeSelf != show)
                gameObject.SetActive(show);
            if (interactable != null)
                interactable.gameObject.SetActive(show && !Seen && line != null);
        }

        /// <summary>His line has played: remembered in the save, and the use zone goes.</summary>
        public void MarkSeen()
        {
            if (SaveSystem.Data.AddApartmentSeen(id))
                SaveSystem.Save();
            Refresh();
        }
    }
}
