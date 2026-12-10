using System;
using System.Collections.Generic;
using Game.Meta;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.LeetGrind
{
    /// <summary>
    /// The Hub's LeetGrind terminal (docs/leetgrind.md): every problem in the scene's ProblemCatalog, in Terminal Order,
    /// each marked solved or with its reward. Picking one opens the code editor on it; a passing submit there solves it.
    /// The first solve of a problem pays its Credits Reward and saves it as solved (SaveData.solvedProblems); later
    /// solves pay nothing. Pauses while open; Esc or close() closes it (Esc in the editor goes back to the list).
    /// </summary>
    public class LeetGrindTerminalScreen : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private ProblemCatalog catalog;
        [SerializeField] private JavaEditorScreen editor;
        [Tooltip("One row per problem (extra rows are hidden).")]
        [SerializeField] private List<Button> rows = new List<Button>();
        [SerializeField] private Text countText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button closeButton;

        [Header("Wording")]
        [SerializeField] private string rowFormat = "{0}. {1}";
        [SerializeField] private string solvedSuffix = "   <color=#6A9955>// solved</color>";
        [SerializeField] private string rewardSuffix = "   <color=#B5CEA8>// +{0} credits</color>";
        [SerializeField] private string countFormat = "// {0} of {1} solved";
        [SerializeField] private string readyText = "// pick a problem";
        [SerializeField] private string paidFormat = "// accepted: {0}. +{1} credits";
        [SerializeField] private string resolvedFormat = "// accepted again: {0}. (already paid)";
        [SerializeField] private string notSolvedFormat = "// {0}: not solved yet";

        private readonly List<CodingProblem> shown = new List<CodingProblem>();
        private CodingProblem launched;
        private int editorClosedFrame = -1;

        public bool IsOpen => root != null && root.activeSelf;
        /// <summary>The list or the editor it opened is showing.</summary>
        public bool InUse => IsOpen || launched != null;
        public JavaEditorScreen Editor => editor;
        /// <summary>The problems in list order.</summary>
        public IReadOnlyList<CodingProblem> Problems => shown;
        public string CountShown => countText != null ? countText.text : "";
        public string Status => statusText != null ? statusText.text : "";
        /// <summary>Credits paid by the last editor session (0 if none).</summary>
        public int LastReward { get; private set; }

        /// <summary>A problem was solved at the terminal (problem, credits paid: 0 if it was already solved).</summary>
        public event Action<CodingProblem, int> Solved;

        private void Awake()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                int index = i;
                if (rows[i] != null)
                    rows[i].onClick.AddListener(() => OpenProblem(index));
            }
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (editor != null)
                editor.Closed += HandleEditorClosed;
        }

        private void OnDisable()
        {
            if (editor != null)
                editor.Closed -= HandleEditorClosed;
        }

        public bool Open()
        {
            if (root == null || InUse || GamePause.IsPaused)
                return false;
            Refresh();
            if (statusText != null)
                statusText.text = readyText;
            root.SetActive(true);
            GamePause.Pause(this);
            Select(0);
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            root.SetActive(false);
            GamePause.Resume(this);
        }

        /// <summary>The row's text (for the smoke test), "" if there is no such row.</summary>
        public string RowText(int index)
        {
            Text label = index >= 0 && index < rows.Count && rows[index] != null ? rows[index].GetComponentInChildren<Text>() : null;
            return label != null ? label.text : "";
        }

        /// <summary>Opens the editor on the problem in this row (the list hides until it closes).</summary>
        public bool OpenProblem(int index)
        {
            if (!IsOpen || editor == null || index < 0 || index >= shown.Count)
                return false;
            root.SetActive(false);
            launched = shown[index];
            LastReward = 0;
            if (editor.Open(launched))
                return true;
            launched = null;
            root.SetActive(true);
            return false;
        }

        /// <summary>
        /// Records a solve: the first one saves the problem as solved and pays its reward. Returns the credits paid.
        /// </summary>
        public static int RecordSolve(CodingProblem problem)
        {
            if (problem == null || string.IsNullOrEmpty(problem.Id) || !SaveSystem.Data.AddSolvedProblem(problem.Id))
                return 0;
            SaveSystem.Save();
            int reward = Mathf.Max(0, problem.CreditsReward);
            SaveSystem.AddCredits(reward);
            return reward;
        }

        private void HandleEditorClosed(CodingProblem problem, bool solved)
        {
            if (launched == null || problem != launched)
                return;
            launched = null;
            editorClosedFrame = Time.frameCount;
            if (solved)
            {
                LastReward = RecordSolve(problem);
                Solved?.Invoke(problem, LastReward);
            }
            Refresh();
            if (statusText != null)
                statusText.text = !solved ? string.Format(notSolvedFormat, problem.Title)
                    : LastReward > 0 ? string.Format(paidFormat, problem.Title, LastReward)
                    : string.Format(resolvedFormat, problem.Title);
            root.SetActive(true);
            Select(shown.IndexOf(problem));
        }

        private void Refresh()
        {
            shown.Clear();
            if (catalog != null)
                foreach (CodingProblem p in catalog.Problems)
                    if (p != null)
                        shown.Add(p);
            shown.Sort((a, b) => a.TerminalOrder != b.TerminalOrder ? a.TerminalOrder.CompareTo(b.TerminalOrder)
                : string.CompareOrdinal(a.Title, b.Title));

            SaveData save = SaveSystem.Data;
            int solvedCount = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                Button b = rows[i];
                if (b == null)
                    continue;
                bool exists = i < shown.Count;
                b.gameObject.SetActive(exists);
                if (!exists)
                    continue;
                CodingProblem p = shown[i];
                bool solved = save.HasSolvedProblem(p.Id);
                if (solved)
                    solvedCount++;
                Text label = b.GetComponentInChildren<Text>();
                if (label != null)
                    label.text = string.Format(rowFormat, i + 1, p.Title) +
                        (solved ? solvedSuffix : p.CreditsReward > 0 ? string.Format(rewardSuffix, p.CreditsReward) : "");
            }
            if (countText != null)
                countText.text = string.Format(countFormat, solvedCount, shown.Count);
        }

        private void Select(int index)
        {
            if (EventSystem.current == null)
                return;
            Button b = index >= 0 && index < rows.Count && rows[index] != null && rows[index].gameObject.activeSelf ? rows[index] : closeButton;
            if (b != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }

        private void Update()
        {
            // The editor's own Esc closes it; the same press must not close the list too.
            if (IsOpen && editorClosedFrame != Time.frameCount && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }
    }
}
