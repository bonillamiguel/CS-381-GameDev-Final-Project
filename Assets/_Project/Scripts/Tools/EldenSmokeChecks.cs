using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using Game.Story;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// S8 item 4 (docs/story.md, Elden Necklace): Melinda's meeting and choice, her floor lines and Godrick's outro with
    /// her, the first message read, the fixed messages (Stormfail Castle's warning, 4472's "keep going.", the one by
    /// Godrick's door) and the bosses' phase-2 lines.
    /// </summary>
    public class EldenSmokeChecks
    {
        private readonly Action<bool, string> check;
        private readonly Action<string> log;
        private readonly List<string> dialogues;

        public EldenSmokeChecks(Action<bool, string> check, Action<string> log, List<string> dialogues)
        {
            this.check = check;
            this.log = log;
            this.dialogues = dialogues;
        }

        private static DialogueRunner Runner => UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
        private static MelindaGuide Guide => UnityEngine.Object.FindAnyObjectByType<MelindaGuide>();
        private static GroundMessages Messages => UnityEngine.Object.FindAnyObjectByType<GroundMessages>();

        private static IEnumerator Idle(float seconds = 10f) =>
            MetaSmokeFlow.WaitFor(() => Runner is DialogueRunner r && !r.IsPlaying && !GamePause.IsPaused, seconds);

        /// <summary>L2-1, after a message was read: his first-message line.</summary>
        public IEnumerator FirstMessage(string tag)
        {
            yield return MetaSmokeFlow.WaitFor(() => dialogues.Contains("elden-first-message"), 5f);
            check(dialogues.Contains("elden-first-message"), $"{tag} the first message read: \"They left notes. For each other.\"");
            yield return Idle();
        }

        /// <summary>L2-1: Melinda waits at the Site of Lace in the landing room; coming near plays the meeting and its choice.</summary>
        public IEnumerator Melinda(string tag, FloorGenerator generator)
        {
            MelindaGuide guide = Guide;
            bool inStart = guide != null && guide.SiteShown && generator.StartRoom != null &&
                           generator.StartRoom.WorldBounds.Contains(guide.Site.transform.position);
            check(inStart, $"{tag} Melinda waits at the Site of Lace in the landing room");
            if (!inStart || PlayerLocator.Player == null)
                yield break;
            yield return Idle();
            Vector2 back = PlayerLocator.Player.transform.position;
            StorySmokeChecks.Teleport(PlayerLocator.Player, guide.Site.transform.position + Vector3.down);
            DialogueRunner runner = Runner;
            yield return MetaSmokeFlow.WaitFor(() => runner != null && runner.Choosing, 10f);
            check(runner != null && runner.Choosing && runner.Current != null && runner.Current.Id == "melinda-meet" &&
                  runner.Options.Count == 2 && runner.Options[0] == "Allow." && runner.Options[1] == "Not yet.",
                $"{tag} Melinda asks; the choice shows \"Allow.\" / \"Not yet.\" ({(runner != null ? string.Join(" / ", runner.Options) : "")})");
            yield return PlaytestSmokeTest.Screenshot("level2_melinda_choice");
            // The smoke test's auto-advance picks the selected option (the first: Allow).
            yield return Idle();
            check(guide.Met && guide.Allowed && runner.LastChoice == 0 && dialogues.Contains("melinda-meet"),
                $"{tag} he allowed her: it lasts for the run (met {guide.Met}, allowed {guide.Allowed}, choice {runner.LastChoice})");
            StorySmokeChecks.Teleport(PlayerLocator.Player, back);
            yield return null;
        }

        /// <summary>L2-2 and L2-3: her line at the start of the floor (he allowed her).</summary>
        public IEnumerator MelindaFloorLine(string tag, int floor)
        {
            string id = $"melinda-2-{floor}";
            yield return MetaSmokeFlow.WaitFor(() => dialogues.Contains(id), 8f);
            check(dialogues.Contains(id), $"{tag} Melinda's line at the start of the floor (`{id}`)");
            yield return Idle();
        }

        /// <summary>
        /// L2-2: the warning in the landing room and 4472's "keep going." in a combat room after it, both fixed; reading
        /// 4472's plays "...4472." (note 4 was read on L2-1).
        /// </summary>
        public IEnumerator FixedMessagesCastle(string tag, FloorGenerator generator)
        {
            GroundMessages messages = Messages;
            Readable warning = null, keepGoing = null;
            if (messages != null)
                foreach (Readable r in messages.FixedPlaced)
                {
                    if (r.Text.Contains("shield up before the door")) warning = r;
                    if (r.Text.Contains("keep going.")) keepGoing = r;
                }
            Room keepRoom = keepGoing != null ? keepGoing.GetComponentInParent<Room>() : null;
            check(warning != null && warning.transform.parent == generator.StartRoom.transform &&
                  keepRoom != null && keepRoom.Type == RoomType.Combat && keepGoing.Text.Contains("4472"),
                $"{tag} fixed messages: the warning in the landing room, 4472's \"keep going.\" in {keepRoom?.name}");
            var reader = UnityEngine.Object.FindAnyObjectByType<ReadableReader>();
            if (warning == null || keepGoing == null || reader == null)
                yield break;
            yield return Idle();
            check(reader.TryRead(warning), $"{tag} reading the warning");
            yield return Idle();
            bool note4 = SaveSystem.Data.HasNote(3);
            check(reader.TryRead(keepGoing), $"{tag} reading 4472's message");
            yield return MetaSmokeFlow.WaitFor(() => dialogues.Contains("elden-4472-message"), 4f);
            check(dialogues.Contains("elden-4472-message") == note4,
                $"{tag} \"...4472.\" plays only once note 4 is found (found: {note4})");
            yield return Idle();
        }

        /// <summary>L2-2 after the floor: the room the warning warned about was cleared, so "...It was right." played.</summary>
        public void ItWasRight(string tag, FloorGenerator generator)
        {
            Room warned = null;
            for (int i = 1; generator != null && i < generator.Rooms.Count && warned == null; i++)
                if (generator.Rooms[i] != null && generator.Rooms[i].Type == RoomType.Combat)
                    warned = generator.Rooms[i];
            if (warned == null || !warned.IsCleared)
            {
                log($"{tag} the warned room wasn't cleared this floor: \"...It was right.\" not checked");
                return;
            }
            check(dialogues.Contains("elden-it-was-right"), $"{tag} after the room the warning was about: \"...It was right.\"");
        }

        /// <summary>L2-3: "you can do this. we all did." lies in the antechamber, by the boss door.</summary>
        public void BossDoorMessage(string tag, FloorGenerator generator)
        {
            GroundMessages messages = Messages;
            Readable byDoor = null;
            if (messages != null)
                foreach (Readable r in messages.FixedPlaced)
                    if (r.Text.Contains("we all did"))
                        byDoor = r;
            Room boss = generator.BossRoom;
            Room start = generator.StartRoom;
            bool closer = byDoor != null && boss != null && start != null &&
                          Vector2.Distance(byDoor.transform.position, boss.transform.position) <
                          Vector2.Distance(start.transform.position, boss.transform.position);
            check(byDoor != null && byDoor.transform.parent == start?.transform && closer,
                $"{tag} \"you can do this. we all did.\" by the boss door");
        }
    }
}
