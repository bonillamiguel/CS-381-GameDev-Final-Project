using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// The desk's notes (opened from the DeskMenu): Employee 4472's notes found so far (SaveData.notesFound), one entry per
    /// note of Notes (docs/story.md, `notes-4472`). Picking a found one shows it on the right; the others say not found.
    /// The DeskMenu opens and closes it (and Esc goes back to the menu).
    /// </summary>
    public class NotesScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private DialogueData notes;
        [SerializeField] private List<Button> entryButtons = new List<Button>();
        [SerializeField] private Text countText;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button backButton;

        [Header("Wording")]
        [SerializeField] private string foundFormat = "note_{0}.txt";
        [SerializeField] private string missingFormat = "<color=#6A9955>// note_{0}.txt: not found</color>";
        [SerializeField] private string countFormat = "// {0} of {1} found";
        [SerializeField] private string emptyText = "// pick a note";

        public bool IsOpen => root != null && root.activeSelf;
        /// <summary>The note shown now (0-based), -1 if none.</summary>
        public int Shown { get; private set; } = -1;
        public string ShownText => bodyText != null ? bodyText.text : "";
        public string CountShown => countText != null ? countText.text : "";
        public int NoteCount => notes != null ? notes.Lines.Count : 0;
        public Button BackButton => backButton;

        /// <summary>How many entries can be picked (found notes).</summary>
        public int Readable
        {
            get
            {
                int n = 0;
                foreach (Button b in entryButtons)
                    if (b != null && b.gameObject.activeSelf && b.interactable)
                        n++;
                return n;
            }
        }

        private void Awake()
        {
            for (int i = 0; i < entryButtons.Count; i++)
            {
                int index = i;
                if (entryButtons[i] != null)
                    entryButtons[i].onClick.AddListener(() => Show(index));
            }
            if (root != null)
                root.SetActive(false);
        }

        public void Open()
        {
            if (root == null)
                return;
            Refresh();
            Shown = -1;
            if (speakerText != null) speakerText.text = "";
            if (bodyText != null) bodyText.text = emptyText;
            root.SetActive(true);
            Button first = entryButtons.Find(b => b != null && b.gameObject.activeSelf && b.interactable) ?? backButton;
            if (EventSystem.current != null && first != null)
                EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        public void Close()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void Refresh()
        {
            SaveData save = SaveSystem.Data;
            for (int i = 0; i < entryButtons.Count; i++)
            {
                Button b = entryButtons[i];
                if (b == null)
                    continue;
                bool exists = i < NoteCount;
                b.gameObject.SetActive(exists);
                bool found = exists && save.HasNote(i);
                b.interactable = found;
                Text label = b.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = string.Format(found ? foundFormat : missingFormat, i + 1);
            }
            if (countText != null)
                countText.text = string.Format(countFormat, save.NotesFoundCount, NoteCount);
        }

        /// <summary>Shows a found note on the right. False if it isn't found (or doesn't exist).</summary>
        public bool Show(int index)
        {
            if (index < 0 || index >= NoteCount || !SaveSystem.Data.HasNote(index))
                return false;
            Shown = index;
            DialogueLine line = notes.Lines[index];
            if (speakerText != null) speakerText.text = line.speaker;
            if (bodyText != null) bodyText.text = line.text;
            return true;
        }
    }
}
