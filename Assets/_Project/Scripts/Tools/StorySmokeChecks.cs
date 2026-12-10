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
        /// <summary>How far (around the colour wheel, 0..0.5) a note's hue must be from the messages' (S5 playtest).</summary>
        private const float MinHueGap = 0.2f;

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

        /// <summary>Every floor: Employee 4472's note for it lies in a combat room (boss floor: the antechamber); reading it saves it.</summary>
        public IEnumerator ReadNote(string tag, FloorGenerator generator)
        {
            var spawner = UnityEngine.Object.FindAnyObjectByType<NoteSpawner>();
            FloorData floor = generator != null ? generator.Floor : null;
            check(spawner != null && floor != null, $"{tag} the level has Employee 4472's notes");
            if (spawner == null || floor == null)
                yield break;
            int expected = (floor.LevelNumber - 1) * 3 + floor.FloorNumber - 1;
            Readable note = spawner.Placed;
            Room room = note != null ? note.GetComponentInParent<Room>() : null;
            bool whereItShould = room != null && (floor.IsBossFloor ? room == generator.StartRoom : room.Type == RoomType.Combat);
            bool apart = note != null && room != null;
            if (apart)
                foreach (Readable other in room.GetComponentsInChildren<Readable>())
                    apart &= other == note || Vector2.Distance(other.transform.position, note.transform.position) >= 2f;
            check(note != null && spawner.PlacedIndex == expected && whereItShould && apart,
                $"{tag} note {expected + 1} of {spawner.Notes?.Lines.Count} lies in {room?.name} ({(floor.IsBossFloor ? "the antechamber" : "a combat room")}, apart from the messages)");
            NoteStandsOut(tag, note);
            var reader = UnityEngine.Object.FindAnyObjectByType<ReadableReader>();
            var runner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            if (note == null || reader == null || runner == null)
                yield break;

            yield return MetaSmokeFlow.WaitFor(() => !runner.IsPlaying && !GamePause.IsPaused, 10f);
            bool opened = reader.TryRead(note); // the E path itself is checked on a message in Level 2
            check(opened && runner.IsPlaying && runner.LineIndex == expected && runner.ShownSpeaker.Length > 0,
                $"{tag} reading note {expected + 1} shows it ('{note.Text}')");
            float end = Time.realtimeSinceStartup + 5f;
            while (runner.IsPlaying && Time.realtimeSinceStartup < end)
            {
                runner.Advance();
                yield return new WaitForSecondsRealtime(0.1f);
            }
            check(!runner.IsPlaying && SaveSystem.Data.HasNote(expected),
                $"{tag} note {expected + 1} saved for the desk ({SaveSystem.Data.NotesFoundCount} found)");
        }

        /// <summary>
        /// S5 playtest: the note doesn't pass for a players' message: a NoteBeacon with its tint and a soft glow showing;
        /// where there are messages (Elden Necklace), a different sprite and a hue at least MinHueGap away from theirs.
        /// </summary>
        private void NoteStandsOut(string tag, Readable note)
        {
            if (note == null)
                return;
            var beacon = note.GetComponent<NoteBeacon>();
            var sprite = note.GetComponent<SpriteRenderer>();
            var messages = UnityEngine.Object.FindAnyObjectByType<GroundMessages>();
            SpriteRenderer message = messages != null && messages.Placed.Count > 0 && messages.Placed[0] != null
                ? messages.Placed[0].GetComponent<SpriteRenderer>() : null;
            bool glowing = beacon != null && beacon.Glow != null && beacon.Glow.enabled && beacon.Glow.sprite != null &&
                           beacon.Glow.color.a > 0f && beacon.GlowDiameter > 0f;
            float gap = message != null && sprite != null ? HueGap(sprite.color, message.color) : 1f;
            bool apart = message == null || (sprite != null && sprite.sprite != message.sprite && gap >= MinHueGap);
            check(glowing && sprite != null && sprite.color == beacon.NoteTint && apart,
                $"{tag} the note stands out: its own colour and a soft glow ({beacon?.GlowDiameter:0.0} wide)" +
                (message != null ? $", hue {gap:0.00} from the messages' (min {MinHueGap}), its own sprite" : ""));
        }

        /// <summary>How far apart two colours' hues are (0..0.5, around the colour wheel).</summary>
        private static float HueGap(Color a, Color b)
        {
            Color.RGBToHSV(a, out float ha, out _, out _);
            Color.RGBToHSV(b, out float hb, out _, out _);
            float d = Mathf.Abs(ha - hb);
            return Mathf.Min(d, 1f - d);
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
