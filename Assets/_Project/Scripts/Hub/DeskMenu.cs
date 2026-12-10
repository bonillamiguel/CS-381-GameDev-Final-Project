using System;
using Game.Meta;
using Game.Story;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Hub
{
    /// <summary>
    /// What the Hub desk opens (E at the desk): start_run() (a run at Level 1, or the level select), and Employee 4472's
    /// notes found so far (NotesScreen), and archive.index (the bestiary, BestiaryScreen). Pauses while open; Esc or
    /// close() closes it (Esc on the notes or the archive goes back here).
    /// The HubDirector listens to StartRunChosen.
    /// </summary>
    public class DeskMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button startRunButton;
        [SerializeField] private Button notesButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private NotesScreen notesScreen;
        [SerializeField] private Button archiveButton;
        [SerializeField] private Game.UI.BestiaryScreen bestiary;
        [SerializeField] private DialogueRunner runner;

        [Header("Wording")]
        [SerializeField] private string notesFormat = "> notes_4472/  <color=#6A9955>// {0} of {1} found</color>";

        private int closedFrame = -1;
        private bool archiveOpen;

        /// <summary>start_run() was picked (the menu has closed).</summary>
        public event Action StartRunChosen;

        public bool IsOpen => root != null && root.activeSelf;
        public bool NotesOpen => notesScreen != null && notesScreen.IsOpen;
        public NotesScreen Notes => notesScreen;
        public bool ArchiveOpen => archiveOpen && bestiary != null && bestiary.IsOpen;
        public Game.UI.BestiaryScreen Bestiary => bestiary;
        public string NotesLabel => notesButton != null && notesButton.GetComponentInChildren<Text>() != null
            ? notesButton.GetComponentInChildren<Text>().text : "";

        private void Awake()
        {
            if (startRunButton != null) startRunButton.onClick.AddListener(StartRun);
            if (notesButton != null) notesButton.onClick.AddListener(OpenNotes);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (notesScreen != null && notesScreen.BackButton != null)
                notesScreen.BackButton.onClick.AddListener(CloseNotes);
            if (archiveButton != null) archiveButton.onClick.AddListener(OpenArchive);
            if (bestiary != null && bestiary.BackButton != null)
                bestiary.BackButton.onClick.AddListener(CloseArchive);
            if (root != null)
                root.SetActive(false);
        }

        public bool Open()
        {
            if (root == null || IsOpen || GamePause.IsPaused || closedFrame == Time.frameCount)
                return false;
            Refresh();
            root.SetActive(true);
            GamePause.Pause(this);
            Select(startRunButton);
            return true;
        }

        public void Close()
        {
            if (!IsOpen && !NotesOpen && !ArchiveOpen)
                return;
            notesScreen?.Close();
            if (archiveOpen)
            {
                archiveOpen = false;
                bestiary.Close();
            }
            if (root != null)
                root.SetActive(false);
            closedFrame = Time.frameCount;
            GamePause.Resume(this);
        }

        public void StartRun()
        {
            Close();
            StartRunChosen?.Invoke();
        }

        public void OpenNotes()
        {
            // Nothing found yet: notes_4472/ stays shut (its button is greyed out too).
            if (notesScreen == null || !IsOpen || SaveSystem.Data.NotesFoundCount == 0)
                return;
            root.SetActive(false);
            notesScreen.Open();
        }

        public void CloseNotes()
        {
            if (!NotesOpen)
                return;
            notesScreen.Close();
            Refresh();
            root.SetActive(true);
            Select(notesButton);
        }

        public void OpenArchive()
        {
            if (bestiary == null || !IsOpen)
                return;
            root.SetActive(false);
            archiveOpen = true;
            bestiary.Open();
        }

        public void CloseArchive()
        {
            if (!archiveOpen)
                return;
            archiveOpen = false;
            bestiary.Close();
            root.SetActive(true);
            Select(archiveButton);
        }

        private void Refresh()
        {
            Text label = notesButton != null ? notesButton.GetComponentInChildren<Text>() : null;
            int total = notesScreen != null ? notesScreen.NoteCount : 0;
            if (label != null)
                label.text = string.Format(notesFormat, SaveSystem.Data.NotesFoundCount, total);
            if (notesButton != null)
                notesButton.interactable = SaveSystem.Data.NotesFoundCount > 0;
        }

        private static void Select(Button b)
        {
            if (EventSystem.current != null && b != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }

        private void Update()
        {
            if (!IsOpen && !NotesOpen && !ArchiveOpen)
                return;
            if (runner != null && runner.IsPlaying)
                return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (NotesOpen)
                    CloseNotes();
                else if (ArchiveOpen)
                    CloseArchive();
                else
                    Close();
            }
        }
    }
}
