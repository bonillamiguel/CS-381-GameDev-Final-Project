using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Elden Necklace (Level 2, docs/story.md): Melinda waits at the Site of Lace in the first floor's landing room. When
    /// he comes near, `melinda-meet` plays with its "Allow." / "Not yet." choice. If he allowed her this run, she says one
    /// short line at the start of each later floor of the level, and Godrick's outro is swapped for the version with
    /// her line (IBeatSwap, on the StoryTriggers' GameObject). The choice lasts for the run.
    /// </summary>
    public class MelindaGuide : MonoBehaviour, IBeatSwap
    {
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private StoryTriggers triggers;
        [SerializeField] private FloorGenerator generator;
        [Tooltip("Her figure and the Site of Lace (children of one object): moved into the landing room on floor 1, hidden on others.")]
        [SerializeField] private GameObject site;
        [Tooltip("Where the site stands in the landing room (local to the room's centre).")]
        [SerializeField] private Vector2 startRoomSpot = new Vector2(-3.5f, 2f);
        [Tooltip("The meeting starts when he comes this close (world units).")]
        [SerializeField, Min(0.5f)] private float meetRadius = 3f;

        [Header("Lines (docs/story.md)")]
        [Tooltip("The meeting, with its choice (option 0 = allow).")]
        [SerializeField] private DialogueData meet;
        [Tooltip("Her line at the start of each floor of the level, by floor number - 1 (null = none).")]
        [SerializeField] private List<DialogueData> floorLines = new List<DialogueData>();
        [Tooltip("The floor beat that has a version with her in it, and that version.")]
        [SerializeField] private DialogueData beatWithoutHer;
        [SerializeField] private DialogueData beatWithHer;
        [Tooltip("Real seconds after the floor's own intro before her line.")]
        [SerializeField, Min(0f)] private float floorLineDelay = 0.4f;

        // The choice lasts for the run (the scene reloads between floors).
        private static RunStats run;
        private static bool met;
        private static bool allowed;

        public bool Met => SameRun && met;
        public bool Allowed => SameRun && allowed;
        public bool SiteShown => site != null && site.activeSelf;
        public GameObject Site => site;
        /// <summary>Her line played at the start of this floor (null if none).</summary>
        public DialogueData PlayedFloorLine { get; private set; }

        private static bool SameRun => run == RunStats.Current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            run = null;
            met = allowed = false;
        }

        private void OnEnable()
        {
            if (generator != null)
                generator.Generated += HandleGenerated;
            GameEvents.DialogueEnded += HandleDialogueEnded;
        }

        private void OnDisable()
        {
            if (generator != null)
                generator.Generated -= HandleGenerated;
            GameEvents.DialogueEnded -= HandleDialogueEnded;
        }

        private void Start()
        {
            if (!SameRun)
            {
                run = RunStats.Current;
                met = allowed = false;
            }
            if (generator != null && generator.AllRooms.Count > 0)
                HandleGenerated(generator); // the floor was built in Awake, before this listened
        }

        private int FloorNumber => generator != null && generator.Floor != null ? generator.Floor.FloorNumber : 1;

        private void HandleGenerated(FloorGenerator _)
        {
            Room start = generator != null ? generator.StartRoom : null;
            bool here = FloorNumber == 1 && start != null;
            if (site != null)
            {
                site.SetActive(here);
                if (here) // not parented to the room: a regenerated floor destroys its rooms
                    site.transform.position = (Vector2)start.transform.position + startRoomSpot;
            }
            int index = FloorNumber - 1;
            if (FloorNumber > 1 && index < floorLines.Count && floorLines[index] != null)
                StartCoroutine(PlayFloorLine(floorLines[index]));
        }

        private IEnumerator PlayFloorLine(DialogueData line)
        {
            yield return null; // the StoryTriggers queue the floor's own intro first
            yield return null;
            if (!Allowed)
                yield break;
            float giveUp = Time.realtimeSinceStartup + 30f;
            while (Time.realtimeSinceStartup < giveUp && (Busy || (triggers != null && triggers.Pending != null)))
                yield return null;
            yield return new WaitForSecondsRealtime(floorLineDelay);
            while (Time.realtimeSinceStartup < giveUp && Busy)
                yield return null;
            if (runner != null && runner.Play(line))
                PlayedFloorLine = line;
        }

        private bool Busy => runner == null || runner.IsPlaying || GamePause.IsPaused;

        private void Update()
        {
            if (Met || meet == null || !SiteShown || Busy || (triggers != null && triggers.Pending != null))
                return;
            GameObject player = PlayerLocator.Player;
            if (player == null || Vector2.Distance(player.transform.position, site.transform.position) > meetRadius)
                return;
            if (runner.Play(meet))
            {
                run = RunStats.Current;
                met = true;
            }
        }

        private void HandleDialogueEnded(DialogueData ended)
        {
            if (ended == null || ended != meet || runner == null)
                return;
            allowed = runner.LastChoiceDialogue == meet && runner.LastChoice == 0;
        }

        public DialogueData Swap(DialogueData beat) =>
            beat != null && beat == beatWithoutHer && Allowed && beatWithHer != null ? beatWithHer : beat;
    }
}
