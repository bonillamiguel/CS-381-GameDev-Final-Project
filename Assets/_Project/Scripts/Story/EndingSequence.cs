using System.Collections;
using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Story
{
    /// <summary>
    /// The ending (#49), after ASSIST is defeated: system notifications fill the screen (`ending-notifications`), he walks
    /// out under a skyline of data centers and says `ending-line`, the final card (`ending-card`: his name, then
    /// "Former Employee 4471"), the credits (`credits`: role, name), then the Title. Sets the save's gameBeaten flag.
    /// Every text is a DialogueData (docs/story.md). Esc skips to the Title.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        public enum Phase { None, Notifications, WalkOut, Card, Credits, Done }

        [SerializeField] private ProgressionData progression;
        [SerializeField] private DialogueRunner runner;

        [Header("Lines (docs/story.md)")]
        [SerializeField] private DialogueData notifications;
        [SerializeField] private DialogueData line;
        [SerializeField] private DialogueData card;
        [SerializeField] private DialogueData credits;
        [Tooltip("Employee 4472's notes: when the save has found every one, he says All Notes Line after his line.")]
        [SerializeField] private DialogueData notes;
        [SerializeField] private DialogueData allNotesLine;

        [Header("Notifications")]
        [Tooltip("A hidden notification panel (with a Text child) that gets copied for each notification.")]
        [SerializeField] private RectTransform notificationTemplate;
        [SerializeField] private RectTransform notificationArea;
        [Tooltip("How many notifications it takes to fill the screen.")]
        [SerializeField, Min(1)] private int notificationCount = 30;
        [SerializeField, Min(0.01f)] private float firstInterval = 0.9f;
        [SerializeField, Min(0.01f)] private float lastInterval = 0.06f;
        [SerializeField, Min(0f)] private float holdFull = 1.5f;

        [Header("Walk out")]
        [SerializeField] private Transform him;
        [SerializeField] private Vector2 walkFrom = new Vector2(-6f, -2.5f);
        [SerializeField] private Vector2 walkTo = new Vector2(7f, -2.5f);
        [SerializeField, Min(0.1f)] private float walkSeconds = 6f;

        [Header("Card and credits")]
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private Text cardName;
        [SerializeField] private Text cardTitle;
        [SerializeField, Min(0f)] private float cardLineSeconds = 2f;
        [SerializeField, Min(0f)] private float cardHoldSeconds = 3f;
        [SerializeField] private GameObject creditsRoot;
        [SerializeField] private RectTransform creditsScroll;
        [SerializeField] private Text creditsText;
        [SerializeField, Min(1f)] private float creditsSpeed = 120f;
        [SerializeField] private string creditsRoleColor = "#6A9955";

        public Phase Current { get; private set; }
        public int NotificationsShown { get; private set; }
        public string CardText => (cardName != null ? cardName.text : "") + "\n" + (cardTitle != null ? cardTitle.text : "");
        public string CreditsText => creditsText != null ? creditsText.text : "";
        /// <summary>Every one of Employee 4472's notes is found, so his extra line plays.</summary>
        public bool AllNotesFound => notes != null && notes.Lines.Count > 0 && SaveSystem.Data.NotesFoundCount >= notes.Lines.Count;
        /// <summary>Smoke test: plays everything this many times faster.</summary>
        public float Speed { get; set; } = 1f;

        private void Start()
        {
            GamePause.ResetAll();
            SaveSystem.Data.gameBeaten = true;
            SaveSystem.Save();
            if (notificationTemplate != null)
                notificationTemplate.gameObject.SetActive(false);
            if (cardRoot != null)
                cardRoot.SetActive(false);
            if (creditsRoot != null)
                creditsRoot.SetActive(false);
            if (him != null)
                him.position = walkFrom;
            StartCoroutine(Flow());
        }

        private float Wait(float seconds) => seconds / Mathf.Max(0.01f, Speed);

        private IEnumerator Flow()
        {
            yield return Notifications();
            yield return WalkOut();
            yield return Card();
            yield return Credits();
            Current = Phase.Done;
            SceneFlow.Load(progression != null ? progression.TitleScene : "Title");
        }

        private IEnumerator Notifications()
        {
            Current = Phase.Notifications;
            var spawned = new List<GameObject>();
            if (notifications != null && notifications.Lines.Count > 0 && notificationTemplate != null && notificationArea != null)
            {
                Rect area = notificationArea.rect;
                for (int i = 0; i < notificationCount; i++)
                {
                    RectTransform n = Instantiate(notificationTemplate, notificationArea);
                    n.gameObject.SetActive(true);
                    // The lines in order first, centred and stacked; then everywhere.
                    Vector2 pos = i < notifications.Lines.Count
                        ? new Vector2(0f, area.height * 0.25f - i * (n.rect.height + 16f))
                        : new Vector2(Random.Range(area.xMin + n.rect.width / 2f, area.xMax - n.rect.width / 2f),
                                      Random.Range(area.yMin + n.rect.height / 2f, area.yMax - n.rect.height / 2f));
                    n.anchoredPosition = pos;
                    Text text = n.GetComponentInChildren<Text>();
                    if (text != null)
                        text.text = notifications.Lines[i % notifications.Lines.Count].text;
                    spawned.Add(n.gameObject);
                    NotificationsShown++;
                    float t = notificationCount > 1 ? (float)i / (notificationCount - 1) : 1f;
                    yield return new WaitForSecondsRealtime(Wait(Mathf.Lerp(firstInterval, lastInterval, Mathf.Sqrt(t))));
                }
            }
            yield return new WaitForSecondsRealtime(Wait(holdFull));
            foreach (GameObject go in spawned)
                Destroy(go);
        }

        private IEnumerator WalkOut()
        {
            Current = Phase.WalkOut;
            bool said = false;
            float duration = Wait(walkSeconds);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                if (him != null)
                    him.position = Vector2.Lerp(walkFrom, walkTo, t / duration);
                if (!said && t >= duration * 0.35f && runner != null && line != null)
                {
                    said = true;
                    runner.Play(line);
                    while (runner.IsPlaying)
                        yield return null;
                    if (AllNotesFound && allNotesLine != null)
                        runner.Play(allNotesLine);
                }
                while (runner != null && runner.IsPlaying)
                    yield return null; // he stops while he talks
                yield return null;
            }
        }

        private IEnumerator Card()
        {
            Current = Phase.Card;
            if (cardRoot == null || card == null)
                yield break;
            cardRoot.SetActive(true);
            if (cardName != null)
                cardName.text = card.Lines.Count > 0 ? card.Lines[0].text : "";
            if (cardTitle != null)
                cardTitle.text = "";
            yield return new WaitForSecondsRealtime(Wait(cardLineSeconds));
            if (cardTitle != null && card.Lines.Count > 1)
                cardTitle.text = card.Lines[1].text;
            yield return new WaitForSecondsRealtime(Wait(cardHoldSeconds));
            cardRoot.SetActive(false);
        }

        private IEnumerator Credits()
        {
            Current = Phase.Credits;
            if (creditsRoot == null || creditsText == null || credits == null)
                yield break;
            var sb = new StringBuilder();
            foreach (DialogueLine l in credits.Lines)
            {
                if (!string.IsNullOrEmpty(l.speaker))
                    sb.Append($"<color={creditsRoleColor}>// {l.speaker}</color>\n");
                sb.Append(l.text).Append("\n\n");
            }
            creditsText.text = sb.ToString();
            creditsRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
            float travel = creditsText.preferredHeight + ((RectTransform)creditsRoot.transform).rect.height;
            Vector2 start = creditsScroll.anchoredPosition;
            for (float y = 0f; y < travel; y += creditsSpeed * Speed * Time.unscaledDeltaTime)
            {
                creditsScroll.anchoredPosition = start + new Vector2(0f, y);
                yield return null;
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (Current != Phase.Done && kb != null && kb.escapeKey.wasPressedThisFrame && (runner == null || !runner.IsPlaying))
            {
                StopAllCoroutines();
                Current = Phase.Done;
                SceneFlow.Load(progression != null ? progression.TitleScene : "Title");
            }
        }
    }
}
