using System.Collections;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// One per level scene (#48): ASSIST's lines at key moments of a level, all DialogueData (docs/story.md).
    ///   Level Intro  when the floor starts (e.g. "Fantasy is inefficient." before Elden Necklace), after Intro Delay;
    ///   Boss Intro   the first time the player enters the boss room.
    /// Either can be empty.
    /// </summary>
    public class StoryTriggers : MonoBehaviour
    {
        [SerializeField] private DialogueRunner runner;
        [SerializeField] private DialogueData levelIntro;
        [SerializeField] private DialogueData bossIntro;
        [Tooltip("Real seconds after the floor starts before the level intro plays.")]
        [SerializeField, Min(0f)] private float introDelay = 0.8f;

        private bool bossIntroPlayed;

        private void OnEnable()
        {
            GameEvents.FloorStarted += HandleFloorStarted;
            GameEvents.RoomEntered += HandleRoomEntered;
        }

        private void OnDisable()
        {
            GameEvents.FloorStarted -= HandleFloorStarted;
            GameEvents.RoomEntered -= HandleRoomEntered;
        }

        private void HandleFloorStarted(FloorData floor)
        {
            if (levelIntro != null)
                StartCoroutine(PlayAfter(levelIntro, introDelay));
        }

        private void HandleRoomEntered(GameObject room)
        {
            if (bossIntroPlayed || bossIntro == null || room == null || !room.TryGetComponent(out Room r) || r.Type != RoomType.Boss)
                return;
            bossIntroPlayed = true;
            StartCoroutine(PlayAfter(bossIntro, 0f));
        }

        private IEnumerator PlayAfter(DialogueData dialogue, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);
            // Wait for anything else that has the game paused (upgrade screen, another line).
            float giveUp = Time.realtimeSinceStartup + 30f;
            while (runner != null && runner.IsPlaying && Time.realtimeSinceStartup < giveUp)
                yield return null;
            if (runner != null)
                runner.Play(dialogue);
        }
    }
}
