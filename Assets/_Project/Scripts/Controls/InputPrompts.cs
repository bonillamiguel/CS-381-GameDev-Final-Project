using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Controls
{
    /// <summary>
    /// Keeps every key label on screen in step with the controls in use (stretch #10): "[E] desk.open();" reads
    /// "[Y] desk.open();" while the gamepad is in use. On the EventSystem of every scene (UiFactory). Every Scan
    /// Interval, and at once when the controls change, it converts each active UI Text through the InputPromptData pairs.
    /// The code editor's text (anything inside an InputField) is never touched. Also hands its thresholds to
    /// ControlScheme. UI text is always written with keyboard labels; this keeps the original of each label and shows
    /// it converted. Labels already seen are rechecked every frame (so one set from code every frame never flickers);
    /// new ones are found by the scan.
    /// </summary>
    public class InputPrompts : MonoBehaviour
    {
        [SerializeField] private InputPromptData data;
        [Tooltip("Seconds between scans of the labels on screen (unscaled).")]
        [SerializeField, Min(0.02f)] private float scanInterval = 0.1f;
        [Tooltip("How far a stick or trigger has to move to switch the prompts to the gamepad (0..1).")]
        [SerializeField, Range(0.05f, 1f)] private float stickThreshold = 0.35f;
        [Tooltip("How far the mouse has to move (pixels per event) to switch the prompts back to the keyboard.")]
        [SerializeField, Min(0f)] private float mouseMoveThreshold = 4f;

        private static InputPrompts instance;
        private readonly Dictionary<Text, (string original, string shown)> labels = new Dictionary<Text, (string, string)>();
        private readonly HashSet<Text> skipped = new HashSet<Text>();
        private float nextScan;

        public InputPromptData Data => data;


        /// <summary>Converts every label on screen now (the smoke test calls it before reading labels).</summary>
        public static void RefreshNow()
        {
            if (instance != null)
                instance.Scan();
        }

        private void Awake()
        {
            instance = this;
            ControlScheme.StickThreshold = stickThreshold;
            ControlScheme.MouseMoveThreshold = mouseMoveThreshold;
        }

        private void OnEnable() => ControlScheme.Changed += HandleChanged;

        private void OnDisable()
        {
            ControlScheme.Changed -= HandleChanged;
            if (instance == this)
                instance = null;
        }

        private void HandleChanged(bool _) => Scan();

        private readonly List<Text> recheck = new List<Text>();

        private void LateUpdate()
        {
            if (Time.unscaledTime >= nextScan)
            {
                Scan();
                return;
            }
            if (data == null)
                return;
            recheck.Clear();
            recheck.AddRange(labels.Keys);
            foreach (Text text in recheck)
            {
                if (text == null)
                    labels.Remove(text);
                else if (text.isActiveAndEnabled && text.text != labels[text].shown)
                    Show(text, text.text);
            }
        }

        private void Show(Text text, string original)
        {
            string shown = data.Convert(original, ControlScheme.UsingGamepad);
            if (shown != text.text)
                text.text = shown;
            labels[text] = (original, shown);
        }

        private void Scan()
        {
            nextScan = Time.unscaledTime + scanInterval;
            if (data == null)
                return;
            foreach (Text text in FindObjectsByType<Text>(FindObjectsInactive.Exclude))
            {
                if (skipped.Contains(text))
                    continue;
                bool known = labels.TryGetValue(text, out var label);
                if (!known && text.GetComponentInParent<InputField>(true) != null)
                {
                    skipped.Add(text); // the player's code and the editor's placeholder
                    continue;
                }
                string current = text.text;
                // Changed since it was last shown here: set from code, so that's the new original (keyboard labels).
                Show(text, known && current == label.shown ? label.original : current);
            }
        }
    }
}
