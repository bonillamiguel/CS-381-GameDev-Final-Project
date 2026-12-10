using System;
using System.Collections;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using Game.Player;
using Game.Story;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's area-story checks (used by PlaytestSmokeTest): each level's storyline is in its floor beats (Kay
    /// and the construct in Cyberjunk 2177, the players' messages in Elden Necklace, the Training Set in the Core), ASSIST
    /// never calls him anything but "Employee 4471", and Level 2's messages on the ground are placed and read with E.
    /// </summary>
    public class StorySmokeChecks
    {
        public const string MessagesId = "elden-messages";
        private const int MinMessages = 12;

        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public StorySmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        /// <summary>The level's beats (every floor's intro, outro and boss intro) tell its storyline.</summary>
        public void AreaStory(string tag, FloorData firstFloor)
        {
            var beats = new List<DialogueData>();
            for (FloorData f = firstFloor; f != null && f.LevelNumber == firstFloor.LevelNumber; f = f.NextFloor)
                foreach (DialogueData d in new[] { f.IntroDialogue, f.OutroDialogue, f.BossIntroDialogue })
                    if (d != null && !beats.Contains(d))
                        beats.Add(d);

            var speakers = new HashSet<string>();
            string all = "";
            bool assistPolite = true;
            foreach (DialogueData d in beats)
                foreach (DialogueLine line in d.Lines)
                {
                    speakers.Add(line.speaker ?? "");
                    all += " " + line.text;
                    if (line.speaker == "ASSIST" && line.text != null && line.text.Contains("Daniel"))
                        assistPolite = false;
                }
            check(assistPolite, $"{tag} ASSIST only ever says \"Employee 4471\" in the level's beats");

            switch (firstFloor.LevelNumber)
            {
                case 1:
                    check(speakers.Contains("KAY (archived)") && speakers.Contains("JOHNNY GOLDENPARACHUTE (archived)") &&
                          all.Contains("implant"),
                        $"{tag} storyline: Kay, the construct in his head, and 4471 noticing his implant");
                    break;
                case 2:
                    check(all.Contains("messages"), $"{tag} storyline: the players' messages on the ground");
                    break;
                case 3:
                    FloorData second = firstFloor.NextFloor;
                    string reveal = second != null && second.IntroDialogue != null ? Join(second.IntroDialogue) : "";
                    check(second != null && second.FloorName.Contains("Training") && reveal.Contains("Copied") && reveal.Contains("Training data"),
                        $"{tag} storyline: the Training Set floor reveals the archive was copied into ASSIST");
                    break;
            }
            log($"{tag} area story: {beats.Count} beats, speakers {string.Join(", ", speakers)}");
        }

        /// <summary>Level 2 only: the messages on the ground are placed, each a different one, and E reads them.</summary>
        public IEnumerator GroundMessagesOnFloor(string tag, FloorGenerator generator)
        {
            var messages = UnityEngine.Object.FindAnyObjectByType<GroundMessages>();
            bool level2 = generator.Floor != null && generator.Floor.LevelNumber == 2;
            if (!level2)
            {
                check(messages == null || messages.Placed.Count == 0, $"{tag} no players' messages outside Elden Necklace");
                yield break;
            }
            check(messages != null, $"{tag} the level has its messages on the ground");
            if (messages == null || PlayerLocator.Player == null)
                yield break;

            DialogueData data = messages.Placed.Count > 0 ? messages.Placed[0].Source : null;
            bool signed = data != null && data.Lines.Count >= MinMessages;
            if (data != null)
                foreach (DialogueLine line in data.Lines)
                    signed &= !string.IsNullOrEmpty(line.speaker) && line.speaker.StartsWith("left by ") && !string.IsNullOrEmpty(line.text);
            check(data != null && data.Id == MessagesId && signed,
                $"{tag} `{MessagesId}`: at least {MinMessages} messages, each signed by the player who left it ({data?.Lines.Count})");

            var lines = new HashSet<int>();
            bool inStart = false;
            foreach (Readable r in messages.Placed)
            {
                lines.Add(r.FirstLine);
                inStart |= r.transform.parent == generator.StartRoom.transform;
            }
            check(messages.Placed.Count >= 3 && lines.Count == messages.Placed.Count && inStart,
                $"{tag} {messages.Placed.Count} messages on the floor, each a different one, one in the start room");

            Readable message = null;
            foreach (Readable r in messages.Placed)
                if (r.transform.parent == generator.StartRoom.transform)
                    message = r;
            var reader = UnityEngine.Object.FindAnyObjectByType<ReadableReader>();
            var runner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            check(reader != null && runner != null, $"{tag} the level has a reader for messages and notes");
            if (message == null || reader == null || runner == null)
                yield break;
            yield return MetaSmokeFlow.WaitFor(() => !runner.IsPlaying && !GamePause.IsPaused, 10f);

            Vector2 back = PlayerLocator.Player.transform.position;
            Teleport(PlayerLocator.Player, message.transform.position);
            yield return MetaSmokeFlow.WaitFor(() => Readable.Current == message && reader.PromptShown.Length > 0, 2f);
            check(Readable.Current == message && InteractFocus.Taken && reader.PromptShown.Contains("[E]"),
                $"{tag} standing on a message: '{reader.PromptShown}', E reads instead of drinking (focus {InteractFocus.Taken})");

            var flask = PlayerLocator.Player.GetComponent<PlayerFlask>();
            int charges = flask != null ? flask.Charges : -1;
            bool opened = reader.TryRead(message);
            check(opened && runner.IsPlaying && runner.Current == data && runner.LineIndex == message.FirstLine && message.TimesRead == 1,
                $"{tag} E opens the message in the dialogue box (line {runner.LineIndex}: {message.Text})");
            float end = Time.realtimeSinceStartup + 5f;
            int advances = 0;
            while (runner.IsPlaying && Time.realtimeSinceStartup < end)
            {
                runner.Advance(); // finish the typing, then close
                advances++;
                yield return new WaitForSecondsRealtime(0.1f);
            }
            check(!runner.IsPlaying && advances <= 3, $"{tag} a message is one line: it closes after it ({advances} presses)");
            check(flask == null || flask.Charges == charges, $"{tag} reading didn't drink the flask ({charges} -> {flask?.Charges})");

            Teleport(PlayerLocator.Player, back);
            yield return MetaSmokeFlow.WaitFor(() => Readable.Current == null, 2f);
            yield return null;
            check(Readable.Current == null && !InteractFocus.Taken && reader.PromptShown.Length == 0,
                $"{tag} stepping off the message hides the prompt and gives E back to the flask");
        }

        private static string Join(DialogueData data)
        {
            var parts = new List<string>();
            foreach (DialogueLine line in data.Lines)
                parts.Add(line.text);
            return string.Join(" ", parts);
        }

        private static void Teleport(GameObject player, Vector2 position)
        {
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = position;
            Physics2D.SyncTransforms();
        }
    }
}
