using System.Collections;
using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Story
{
    /// <summary>
    /// The ending (#49, script v2), after ASSIST is defeated. He won the fight and lost everything else:
    ///   Dawn           the 6:00 AM card (`ending-dawn`);
    ///   Notifications  on a black screen, one at a time, stacking up (`ending-notifications`);
    ///   Lobby          the lobby card (`ending-lobby`); the badge reader beeps red (ACCESS DENIED); through the glass
    ///                  someone is clearing his desk into a box; only with all nine of 4472's notes found, the empty
    ///                  chair two desks down, and `ending-4472`;
    ///   WalkOut        he walks back out under the skyline and says `ending-line`;
    ///   Card           `ending-card`: his name, then "Former Employee 4471";
    ///   Credits        `credits` (role, name), then the epilogue scene.
    /// Sets the save's gameBeaten flag. Every text is a DialogueData (docs/story.md). Esc skips to the epilogue.
    /// </summary>
    public class EndingSequence : MonoBehaviour
    {
        public enum Phase { None, Dawn, Notifications, Lobby, WalkOut, Card, Credits, Done }

        [SerializeField] private ProgressionData progression;
        [SerializeField] private DialogueRunner runner;

        [Header("Lines (docs/story.md)")]
        [SerializeField] private DialogueData dawn;
        [SerializeField] private DialogueData notifications;
        [SerializeField] private DialogueData lobbyCard;
        [SerializeField] private DialogueData line;
        [SerializeField] private DialogueData card;
        [SerializeField] private DialogueData credits;
        [Tooltip("Employee 4472's notes: when the save has found every one, the empty chair shows and he says All Notes Line.")]
        [SerializeField] private DialogueData notes;
        [SerializeField] private DialogueData allNotesLine;

        [Header("Camera")]
        [SerializeField] private Transform cameraRig;
        [SerializeField] private Vector2 lobbyView = new Vector2(0f, 30f);
        [SerializeField] private Vector2 streetView = new Vector2(0f, -1.3f);

        [Header("Notifications")]
        [Tooltip("Black, full screen: the notifications stack on it.")]
        [SerializeField] private GameObject blackout;
        [Tooltip("A hidden notification panel (with a Text child) that gets copied for each notification.")]
        [SerializeField] private RectTransform notificationTemplate;
        [SerializeField] private RectTransform notificationArea;
        [SerializeField, Min(0.01f)] private float notificationInterval = 1.3f;
        [SerializeField, Min(0f)] private float notificationGap = 18f;
        [SerializeField, Min(0f)] private float holdFull = 2f;

        [Header("Lobby")]
        [Tooltip("ACCESS DENIED, over the badge reader.")]
        [SerializeField] private GameObject accessDenied;
        [SerializeField] private SpriteRenderer readerLight;
        [SerializeField] private Color deniedColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField, Min(0f)] private float deniedSeconds = 2.2f;
        [Tooltip("Through the glass: the one clearing his desk (bobs while working).")]
        [SerializeField] private Transform clearer;
        [SerializeField, Min(0f)] private float lookThroughGlassSeconds = 2.5f;
        [Tooltip("Two desks down from his: shown only when every one of 4472's notes is found.")]
        [SerializeField] private GameObject emptyChair;
        [SerializeField, Min(0f)] private float lookAtChairSeconds = 2f;

        [Header("Walk out")]
        [SerializeField] private Transform him;
        [SerializeField] private Vector2 walkFrom = new Vector2(-6f, -2.5f);
        [SerializeField] private Vector2 walkTo = new Vector2(7f, -2.5f);
        [SerializeField, Min(0.1f)] private float walkSeconds = 7f;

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

        private Phase current;
        private readonly List<Phase> visited = new List<Phase>();

        public Phase Current
        {
            get => current;
            private set
            {
                current = value;
                if (!visited.Contains(value))
                    visited.Add(value);
            }
        }
        /// <summary>Every phase played so far, in order (smoke: a short phase can pass between two looks).</summary>
        public IReadOnlyList<Phase> Visited => visited;
        public int NotificationsShown { get; private set; }
        public bool AccessDeniedShown { get; private set; }
        public bool EmptyChairShown => emptyChair != null && emptyChair.activeSelf;
        public string CardText => (cardName != null ? cardName.text : "") + "\n" + (cardTitle != null ? cardTitle.text : "");
        public string CreditsText => creditsText != null ? creditsText.text : "";
        /// <summary>Every one of Employee 4472's notes is found, so the empty chair shows and his extra lines play.</summary>
        public bool AllNotesFound => notes != null && notes.Lines.Count > 0 && SaveSystem.Data.NotesFoundCount >= notes.Lines.Count;
        /// <summary>Smoke test: plays everything this many times faster.</summary>
        public float Speed { get; set; } = 1f;

        private string NextScene => progression != null ? progression.EpilogueScene : "Epilogue";

        private void Start()
        {
            GamePause.ResetAll();
            SaveSystem.Data.gameBeaten = true;
            SaveSystem.Save();
            if (notificationTemplate != null)
                notificationTemplate.gameObject.SetActive(false);
            Show(cardRoot, false);
            Show(creditsRoot, false);
            Show(accessDenied, false);
            Show(emptyChair, false);
            Show(blackout, true);
            if (him != null)
                him.position = walkFrom;
            StartCoroutine(Flow());
        }

        private static void Show(GameObject go, bool on)
        {
            if (go != null)
                go.SetActive(on);
        }

        private float Wait(float seconds) => seconds / Mathf.Max(0.01f, Speed);

        private IEnumerator Say(DialogueData data)
        {
            if (runner == null || data == null || !runner.Play(data))
                yield break;
            while (runner.IsPlaying)
                yield return null;
        }

        private void View(Vector2 at)
        {
            if (cameraRig != null)
                cameraRig.position = new Vector3(at.x, at.y, cameraRig.position.z);
        }

        private IEnumerator Flow()
        {
            Current = Phase.Dawn;
            yield return Say(dawn);
            yield return Notifications();
            yield return Lobby();
            yield return WalkOut();
            yield return Card();
            yield return Credits();
            Current = Phase.Done;
            SceneFlow.Load(NextScene);
        }

        private IEnumerator Notifications()
        {
            Current = Phase.Notifications;
            Show(blackout, true);
            var spawned = new List<GameObject>();
            if (notifications != null && notificationTemplate != null && notificationArea != null)
            {
                Rect area = notificationArea.rect;
                for (int i = 0; i < notifications.Lines.Count; i++)
                {
                    RectTransform n = Instantiate(notificationTemplate, notificationArea);
                    n.gameObject.SetActive(true);
                    // One at a time, stacking down from the top third.
                    n.anchoredPosition = new Vector2(0f, area.height * 0.3f - i * (n.rect.height + notificationGap));
                    Text text = n.GetComponentInChildren<Text>();
                    if (text != null)
                        text.text = notifications.Lines[i].text;
                    spawned.Add(n.gameObject);
                    NotificationsShown++;
                    yield return new WaitForSecondsRealtime(Wait(notificationInterval));
                }
            }
            yield return new WaitForSecondsRealtime(Wait(holdFull));
            foreach (GameObject go in spawned)
                Destroy(go);
        }

        private IEnumerator Lobby()
        {
            Current = Phase.Lobby;
            View(lobbyView);
            Show(blackout, false);
            yield return Say(lobbyCard);
            // The badge reader beeps red.
            Show(accessDenied, true);
            AccessDeniedShown = true;
            Color before = readerLight != null ? readerLight.color : Color.white;
            if (readerLight != null)
                readerLight.color = deniedColor;
            yield return new WaitForSecondsRealtime(Wait(deniedSeconds));
            Show(accessDenied, false);
            if (readerLight != null)
                readerLight.color = before;
            // Through the glass, someone is clearing his desk into a box.
            yield return Bob(clearer, Wait(lookThroughGlassSeconds));
            if (AllNotesFound)
            {
                Show(emptyChair, true);
                yield return new WaitForSecondsRealtime(Wait(lookAtChairSeconds)); // he looks at it for a while
                yield return Say(allNotesLine);
            }
        }

        private IEnumerator Bob(Transform t, float seconds)
        {
            Vector3 start = t != null ? t.localPosition : Vector3.zero;
            for (float s = 0f; s < seconds; s += Time.unscaledDeltaTime)
            {
                if (t != null)
                    t.localPosition = start + new Vector3(0f, Mathf.Abs(Mathf.Sin(s * 5f)) * 0.12f, 0f);
                yield return null;
            }
            if (t != null)
                t.localPosition = start;
        }

        private IEnumerator WalkOut()
        {
            Current = Phase.WalkOut;
            View(streetView);
            bool said = false;
            float duration = Wait(walkSeconds);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                if (him != null)
                    him.position = Vector2.Lerp(walkFrom, walkTo, t / duration);
                if (!said && t >= duration * 0.35f)
                {
                    said = true;
                    yield return Say(line); // he stops while he talks
                }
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
            if (Current != Phase.Done && Game.Controls.MenuInput.BackPressed && (runner == null || !runner.IsPlaying))
            {
                StopAllCoroutines();
                Current = Phase.Done;
                SceneFlow.Load(NextScene);
            }
        }
    }
}
