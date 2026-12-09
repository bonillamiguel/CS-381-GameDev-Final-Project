using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Game.Meta;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.LeetGrind
{
    /// <summary>
    /// The in-game Java editor, a terminal-style UGUI screen: the problem on the left, a code box (monospace TMP input,
    /// line numbers, Tab types 4 spaces) and an output panel on the right, and the buttons run() (example tests),
    /// submit() (every test), reset() (starter code) and exit() (also Esc).
    ///
    /// Open(problem) pauses the game (GamePause: time stops, the player's controls are off), so typing never moves the
    /// player and Tab can't open the build screen. Run and Submit go through CodeJudge off the main thread; while it
    /// works the status reads "Running..." and the screen stays responsive (closing it stops the run).
    /// The code typed so far is kept per problem for the current run (RunStats.Current), never in the problem asset;
    /// a new game (or a new Play session) starts from the starter code again, and reset() brings it back any time.
    ///
    /// For the code that opens it (terminals, #46): Open(problem), then listen to Submitted (every Submit result) and
    /// Closed (problem, solved). Editor only: F8 opens it with Debug Problem (Three Sum).
    ///
    /// Languages (stretch #8): the tab bar's language = "java"; button switches between the languages the problem has
    /// starter code for (Java, Python, C++ from stretch #11). Each language keeps its own draft; the last one picked is remembered in the save
    /// (SaveData.codeLanguage) and used the next time the editor opens.
    /// </summary>
    public class JavaEditorScreen : MonoBehaviour
    {
        [Tooltip("The whole screen; switched on while open. Must be a child, not this object.")]
        [SerializeField] private GameObject root;
        [SerializeField] private CodeInputField codeInput;
        [SerializeField] private TMP_Text lineNumbers;
        [SerializeField] private Text titleText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text outputText;
        [SerializeField] private ScrollRect outputScroll;
        [SerializeField] private Text statusText;
        [SerializeField] private Button runButton;
        [SerializeField] private Button submitButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button closeButton;
        [Tooltip("Switches the language (Java, Python, C++). Its label shows the current one.")]
        [SerializeField] private Button languageButton;
        [Tooltip("The file tab's label (shows the language's file name).")]
        [SerializeField] private Text tabLabel;
        [SerializeField] private UiTheme theme;
        [Tooltip("TMP's mobile SDF shader, for the runtime monospace font (also keeps it in the build).")]
        [SerializeField] private Shader fontShader;

        [Header("Java")]
        [SerializeField] private JavaRunnerSettings java = new JavaRunnerSettings();

        [Header("Python")]
        [SerializeField] private PythonRunnerSettings python = new PythonRunnerSettings();

        [Header("C++")]
        [SerializeField] private CppRunnerSettings cpp = new CppRunnerSettings();

        [Header("Text")]
        [SerializeField] private string runningText = "Running...";
        [SerializeField] private string readyText = "// run() tries the examples, submit() runs every test";
        [SerializeField] private string emptyOutputText = "// output appears here";
        [Tooltip("The language button's label; {0} = java / python / cpp.")]
        [SerializeField] private string languageFormat = "language = \"{0}\";";
        [Tooltip("The file tab's label; {0} = icon colour, {1} = icon letters, {2} = file name. Ends in a times sign, written " +
                 "as its code so the source stays ASCII (S5 playtest: a mis-encoded copy showed as two wrong characters).")]
        [SerializeField] private string tabFormat = "<color={0}>{1}</color>  {2}   " + TimesSign;
        private const char TimesSign = (char)0x00D7; // the multiplication sign, a tab's close mark
        [Tooltip("Characters of an answer shown in the output before it's cut.")]
        [SerializeField, Min(20)] private int maxAnswerChars = 300;

        [Header("Debug (Editor only)")]
        [SerializeField] private CodingProblem debugProblem;
        [SerializeField] private Key debugOpenKey = Key.F8;

        private CodeJudge judge;
        private CodingProblem problem;
        private bool open;
        private bool running;
        private CancellationTokenSource cancel;
        private Coroutine waiting;
        private int shownLineCount = -1;
        private bool solved;
        private CodeLanguage language = CodeLanguage.Java;

        public bool IsOpen => open;
        /// <summary>The language the code box holds and Run / Submit use.</summary>
        public CodeLanguage Language => language;
        public string LanguageLabel => languageButton != null && languageButton.GetComponentInChildren<Text>() != null
            ? languageButton.GetComponentInChildren<Text>().text : "";
        public string TabText => tabLabel != null ? tabLabel.text : "";
        public bool IsRunning => running;
        public CodingProblem Problem => problem;
        public CodeInputField CodeInput => codeInput;
        public JudgeResult LastResult { get; private set; }
        public string Status => statusText != null ? statusText.text : "";
        public string Output => outputText != null ? outputText.text : "";

        public string Code
        {
            get => codeInput != null ? codeInput.text : "";
            set
            {
                if (codeInput != null)
                    codeInput.text = value ?? "";
            }
        }

        /// <summary>Every Submit's result.</summary>
        public event Action<JudgeResult> Submitted;
        /// <summary>The editor closed: the problem, and whether a Submit passed every test while it was open.</summary>
        public event Action<CodingProblem, bool> Closed;

        private void Awake()
        {
            if (runButton != null) runButton.onClick.AddListener(() => Run());
            if (submitButton != null) submitButton.onClick.AddListener(() => Submit());
            if (resetButton != null) resetButton.onClick.AddListener(ResetCode);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (languageButton != null) languageButton.onClick.AddListener(() => NextLanguage());
            if (root != null)
                root.SetActive(false);
        }

        private void OnDisable()
        {
            if (open)
                Close();
        }

        // ---------- Open / close ----------

        /// <summary>Opens the editor on a problem (pauses the game). False if it's already open or there's no problem.</summary>
        public bool Open(CodingProblem newProblem)
        {
            if (open || newProblem == null || root == null)
                return false;
            if (judge == null)
                judge = new CodeJudge(java, python, cpp);
            ApplyFont();

            problem = newProblem;
            open = true;
            solved = false;
            LastResult = null;
            GamePause.Pause(this);
            root.SetActive(true);

            if (titleText != null)
                titleText.text = problem.Title;
            if (descriptionText != null)
                descriptionText.text = problem.Description;
            CodeLanguages.TryParse(SaveSystem.Data.codeLanguage, out CodeLanguage preferred);
            language = problem.Supports(preferred) ? preferred : CodeLanguage.Java;
            ShowLanguage();
            Code = RunStats.Current.CodeDraft(SaveKey(problem, language)) ?? problem.StarterCodeFor(language);
            SetOutput(emptyOutputText);
            SetStatus(readyText);
            SetButtons(true);
            Focus();
            return true;
        }

        public void Close()
        {
            if (!open)
                return;
            cancel?.Cancel();
            if (waiting != null)
                StopCoroutine(waiting); // a stale result must never show up in a later session
            waiting = null;
            RunStats.Current.SetCodeDraft(SaveKey(problem, language), Code);
            open = false;
            running = false;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            if (codeInput != null)
                codeInput.DeactivateInputField();
            root.SetActive(false);
            GamePause.Resume(this);
            Closed?.Invoke(problem, solved);
        }

        // ---------- Actions ----------

        /// <summary>Runs the example tests. False if closed or already running.</summary>
        public bool Run() => StartJudge(includeHidden: false);

        /// <summary>Runs every test (examples + hidden). False if closed or already running.</summary>
        public bool Submit() => StartJudge(includeHidden: true);

        /// <summary>Puts the starter code back.</summary>
        public void ResetCode()
        {
            if (open && !running && problem != null)
                Code = problem.StarterCodeFor(language);
        }

        /// <summary>
        /// Switches the code box to another language: keeps this language's draft, shows the other's draft (or its starter
        /// code) and remembers the choice in the save. False if closed, running, or the problem has no code for it.
        /// </summary>
        public bool SetLanguage(CodeLanguage next)
        {
            if (!open || running || problem == null || !problem.Supports(next))
                return false;
            if (next == language)
                return true;
            RunStats.Current.SetCodeDraft(SaveKey(problem, language), Code);
            language = next;
            ShowLanguage();
            Code = RunStats.Current.CodeDraft(SaveKey(problem, language)) ?? problem.StarterCodeFor(language);
            SetOutput(emptyOutputText);
            SetStatus(readyText);
            SaveSystem.Data.codeLanguage = CodeLanguages.Id(language);
            SaveSystem.Save();
            return true;
        }

        /// <summary>The language button: the next language the problem supports.</summary>
        public bool NextLanguage()
        {
            CodeLanguage next = language;
            for (int i = 0; i < CodeLanguages.All.Count; i++)
            {
                next = CodeLanguages.Next(next);
                if (problem != null && problem.Supports(next))
                    return SetLanguage(next);
            }
            return false;
        }

        private void ShowLanguage()
        {
            Text label = languageButton != null ? languageButton.GetComponentInChildren<Text>() : null;
            if (label != null)
                label.text = string.Format(languageFormat, CodeLanguages.Id(language));
            if (languageButton != null)
                languageButton.interactable = !running && SupportedCount() > 1;
            if (tabLabel != null && theme != null)
                tabLabel.text = string.Format(tabFormat, UiTheme.Hex(theme.stringColor), CodeLanguages.Icon(language),
                    CodeLanguages.FileName(language));
        }

        private bool StartJudge(bool includeHidden)
        {
            if (!open || running || problem == null)
                return false;
            running = true;
            SetButtons(false);
            SetStatus(runningText);
            SetOutput($"<color={UiTheme.Hex(theme.dimText)}>// {(includeHidden ? "submit(): every test" : "run(): the example tests")}...</color>");
            cancel = new CancellationTokenSource();
            waiting = StartCoroutine(Wait(judge.JudgeAsync(problem, language, Code, includeHidden, cancel.Token), includeHidden));
            return true;
        }

        /// <summary>Polls the judge each frame (works while paused), then shows the result.</summary>
        private IEnumerator Wait(Task<JudgeResult> task, bool submit)
        {
            while (!task.IsCompleted)
                yield return null;
            waiting = null;
            running = false;
            JudgeResult result = task.IsFaulted ? new JudgeResult { Verdict = JudgeVerdict.CouldNotRun, Message = task.Exception?.GetBaseException().Message } : task.Result;
            LastResult = result;
            SetButtons(true);
            SetStatus(StatusLine(result));
            SetOutput(Format(result));
            if (submit)
            {
                solved |= result.Verdict == JudgeVerdict.Passed;
                Submitted?.Invoke(result);
            }
        }

        // ---------- Every frame ----------

        private void Update()
        {
            if (open)
            {
                if (Game.Controls.MenuInput.BackPressed)
                    Close();
                return;
            }
#if UNITY_EDITOR
            Keyboard keyboard = Keyboard.current;
            if (debugProblem != null && keyboard != null && keyboard[debugOpenKey].wasPressedThisFrame && !GamePause.IsPaused)
                Open(debugProblem);
#endif
        }

        private void LateUpdate()
        {
            if (!open || codeInput == null || lineNumbers == null)
                return;
            int lines = CountLines(Code);
            if (lines != shownLineCount)
            {
                var sb = new StringBuilder();
                for (int i = 1; i <= lines; i++)
                    sb.Append(i).Append('\n');
                lineNumbers.text = sb.ToString();
                shownLineCount = lines;
            }
            // Follow the code box's vertical scroll.
            RectTransform text = codeInput.textComponent != null ? codeInput.textComponent.rectTransform : null;
            if (text != null)
            {
                Vector2 p = lineNumbers.rectTransform.anchoredPosition;
                lineNumbers.rectTransform.anchoredPosition = new Vector2(p.x, text.anchoredPosition.y);
            }
        }

        // ---------- Display ----------

        private string StatusLine(JudgeResult r)
        {
            string color = r.Verdict == JudgeVerdict.Passed ? UiTheme.Hex(theme.win) : UiTheme.Hex(theme.danger);
            return $"<color={color}>{VerdictName(r.Verdict)}</color>  {r.PassedCount}/{r.TotalCount}  {r.ElapsedSeconds:0.00}s";
        }

        private static string VerdictName(JudgeVerdict v)
        {
            switch (v)
            {
                case JudgeVerdict.Passed: return "Accepted";
                case JudgeVerdict.Failed: return "Wrong Answer";
                case JudgeVerdict.CompileError: return "Compile Error";
                case JudgeVerdict.TimedOut: return "Time Limit Exceeded";
                default: return "Couldn't Run";
            }
        }

        private string Format(JudgeResult r)
        {
            string win = UiTheme.Hex(theme.win), bad = UiTheme.Hex(theme.danger), dim = UiTheme.Hex(theme.dimText);
            string key = UiTheme.Hex(theme.keyword), text = UiTheme.Hex(theme.text), comment = UiTheme.Hex(theme.comment);
            var sb = new StringBuilder();
            sb.Append($"<color={(r.Verdict == JudgeVerdict.Passed ? win : bad)}>{VerdictName(r.Verdict)}</color>");
            sb.Append($"<color={dim}>  // {r.Message}</color>\n");

            if (r.Verdict == JudgeVerdict.CompileError)
            {
                sb.Append('\n').Append($"<color={bad}>{r.CompileErrors}</color>\n");
                return sb.ToString();
            }
            if (r.Verdict == JudgeVerdict.CouldNotRun)
                return sb.ToString();

            foreach (TestOutcome t in r.Tests)
            {
                string mark = t.Passed ? $"<color={win}>[pass]</color>" : $"<color={bad}>[fail]</color>";
                if (t.Hidden)
                {
                    sb.Append($"{mark} <color={dim}>hidden test {t.Number}</color>");
                    if (!t.Ran)
                        sb.Append($"<color={dim}>  // didn't finish</color>");
                    else if (t.Error != null)
                        sb.Append($"<color={bad}>  {t.Error}</color>");
                    sb.Append('\n');
                    continue;
                }
                sb.Append($"{mark} <color={text}>test {t.Number}</color>");
                if (!string.IsNullOrEmpty(t.Name))
                    sb.Append($"<color={comment}>  // {t.Name}</color>");
                sb.Append('\n');
                sb.Append($"    <color={key}>input</color>     {t.Input}\n");
                sb.Append($"    <color={key}>expected</color>  {t.Expected}\n");
                if (t.Error != null)
                    sb.Append($"    <color={key}>threw</color>     <color={bad}>{t.Error}</color>\n");
                else if (!t.Ran)
                    sb.Append($"    <color={key}>actual</color>    <color={dim}>// didn't finish</color>\n");
                else
                    sb.Append($"    <color={key}>actual</color>    {Cut(t.Actual)}\n");
                if (!string.IsNullOrEmpty(t.Printed))
                    sb.Append($"    <color={key}>stdout</color>    <color={dim}>{Cut(t.Printed.Replace("\n", " / "))}</color>\n");
            }
            if (!string.IsNullOrEmpty(r.Stderr))
                sb.Append($"\n<color={bad}>{Cut(r.Stderr)}</color>\n");
            return sb.ToString();
        }

        private string Cut(string s) => s == null ? "" : s.Length <= maxAnswerChars ? s : s.Substring(0, maxAnswerChars) + "...";

        private void SetOutput(string value)
        {
            if (outputText != null)
                outputText.text = value;
            if (outputScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                outputScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void SetStatus(string value)
        {
            if (statusText != null)
                statusText.text = value;
        }

        private void SetButtons(bool on)
        {
            foreach (Button b in new[] { runButton, submitButton, resetButton })
                if (b != null)
                    b.interactable = on;
            if (languageButton != null)
                languageButton.interactable = on && SupportedCount() > 1;
        }

        private int SupportedCount()
        {
            int n = 0;
            foreach (CodeLanguage l in CodeLanguages.All)
                if (problem != null && problem.Supports(l))
                    n++;
            return n;
        }

        private void Focus()
        {
            if (codeInput == null)
                return;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(codeInput.gameObject);
            codeInput.ActivateInputField();
        }

        private void ApplyFont()
        {
            TMP_FontAsset mono = TmpMonoFont.Get(theme, fontShader);
            if (mono == null)
                return;
            if (codeInput != null)
                codeInput.fontAsset = mono;
            if (lineNumbers != null)
                lineNumbers.font = mono;
        }

        private static int CountLines(string s)
        {
            int n = 1;
            foreach (char c in s)
                if (c == '\n')
                    n++;
            return n;
        }

        /// <summary>The draft key: the problem id for Java (as before), "id:python" / "id:cpp" for the others.</summary>
        private static string SaveKey(CodingProblem p, CodeLanguage l)
        {
            string id = p != null ? (string.IsNullOrEmpty(p.Id) ? p.name : p.Id) : "";
            return l == CodeLanguage.Java ? id : id + ":" + CodeLanguages.Id(l);
        }
    }
}
