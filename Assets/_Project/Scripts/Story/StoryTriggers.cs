using System.Collections;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// One per level scene (#48): the story beats of each floor, all DialogueData (docs/story.md). The beats come from
    /// the floor being played (FloorData's Story fields), so the three floors that share a level's scene each have their
    /// own:
    ///   Intro       when the floor starts, after Intro Delay (the level's opening beat on its first floor);
    ///   Boss Intro  the first time the player enters the boss room (boss floors);
    ///   Outro       when the floor is done (exit taken, or boss dead), before the next floor loads; the RunManager
    ///               waits for it.
    ///   Boss Phase 2  this level's boss line when its second phase starts (Boss Phase 2 below; once per boss fight).
    /// IBeatSwap components on this GameObject may swap a beat for another version of it before it plays.
    /// Level Intro / Boss Intro on this component are fallbacks for a floor that has none (Level Intro only on a
    /// level's first floor). Any of them can be empty.
    /// </summary>
    public class StoryTriggers : MonoBehaviour
    {
        [SerializeField] private DialogueRunner runner;
        [Tooltip("Fallback: plays on a level's first floor when the floor has no Intro Dialogue.")]
        [SerializeField] private DialogueData levelIntro;
        [Tooltip("Fallback: plays on entering the boss room when the floor has no Boss Intro Dialogue.")]
        [SerializeField] private DialogueData bossIntro;
        [Tooltip("This level's boss, when its second phase starts (the boss is found in the boss room: an IPhasedBoss).")]
        [SerializeField] private DialogueData bossPhase2;
        [Tooltip("Real seconds after the floor starts before the intro plays.")]
        [SerializeField, Min(0f)] private float introDelay = 0.8f;
        [Tooltip("Longest wait (real seconds) for something else that has the game paused before a beat plays.")]
        [SerializeField, Min(1f)] private float waitLimit = 30f;

        private bool bossIntroPlayed;
        private bool phase2Played;
        private FloorData floor;
        private Room bossRoom;
        private Game.Bosses.IPhasedBoss boss;

        /// <summary>The beat playing or waiting to play (null when none).</summary>
        public DialogueData Pending { get; private set; }
        public DialogueData BossPhase2 => bossPhase2;
        /// <summary>The boss's phase-2 line has played this fight.</summary>
        public bool Phase2Played => phase2Played;

        private void OnEnable()
        {
            GameEvents.FloorStarted += HandleFloorStarted;
            GameEvents.FloorCompleted += HandleFloorCompleted;
            GameEvents.RoomEntered += HandleRoomEntered;
        }

        private void OnDisable()
        {
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.FloorCompleted -= HandleFloorCompleted;
            GameEvents.RoomEntered -= HandleRoomEntered;
        }

        private void HandleFloorStarted(FloorData started)
        {
            floor = started;
            bossIntroPlayed = false;
            phase2Played = false;
            bossRoom = null;
            boss = null;
            DialogueData intro = started != null && started.IntroDialogue != null ? started.IntroDialogue
                : started == null || started.FloorNumber <= 1 ? levelIntro : null;
            if (intro != null)
                StartCoroutine(PlayAfter(intro, introDelay));
        }

        private void HandleFloorCompleted(FloorData completed)
        {
            if (completed != null && completed.OutroDialogue != null)
                StartCoroutine(PlayAfter(completed.OutroDialogue, 0f));
        }

        private void HandleRoomEntered(GameObject room)
        {
            if (bossIntroPlayed || room == null || !room.TryGetComponent(out Room r) || r.Type != RoomType.Boss)
                return;
            bossRoom = r;
            DialogueData line = floor != null && floor.BossIntroDialogue != null ? floor.BossIntroDialogue : bossIntro;
            if (line == null)
                return;
            bossIntroPlayed = true;
            StartCoroutine(PlayAfter(line, 0f));
        }

        private void Update()
        {
            if (phase2Played || bossPhase2 == null || bossRoom == null)
                return;
            if (boss == null || (boss is Object o && o == null))
                boss = bossRoom.GetComponentInChildren<Game.Bosses.IPhasedBoss>();
            if (boss == null || !boss.InPhase2)
                return;
            phase2Played = true;
            StartCoroutine(PlayAfter(bossPhase2, 0f));
        }

        private IEnumerator PlayAfter(DialogueData dialogue, float delay)
        {
            foreach (IBeatSwap swap in GetComponents<IBeatSwap>())
                dialogue = swap.Swap(dialogue);
            if (dialogue == null)
                yield break;
            Pending = dialogue;
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);
            // Wait for anything else that has the game paused (upgrade screen, another line).
            float giveUp = Time.realtimeSinceStartup + waitLimit;
            while (runner != null && runner.IsPlaying && Time.realtimeSinceStartup < giveUp)
                yield return null;
            if (runner != null)
                runner.Play(dialogue);
            if (Pending == dialogue)
                Pending = null;
        }
    }
}
