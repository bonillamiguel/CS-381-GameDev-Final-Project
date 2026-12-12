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

            var names = new List<string>();
            for (FloorData f = firstFloor; f != null && f.LevelNumber == firstFloor.LevelNumber; f = f.NextFloor)
                names.Add(f.FloorName);
            string floorNames = string.Join(", ", names);
            bool oldNames = false;
            foreach (string old in RetiredNames)
                oldNames |= all.Contains(old) || floorNames.Contains(old) || speakers.Contains(old);
            check(!oldNames, $"{tag} no retired name in the level's floors or beats (script v2)");

            switch (firstFloor.LevelNumber)
            {
                case 1:
                    check(speakers.Contains("JACKIE BELLS") && speakers.Contains("JOHNNY SILVERWARE") && all.Contains("Arasnacka") &&
                          all.Contains("Konbini"),
                        $"{tag} storyline: Jackie Bells, Johnny Silverware, the Konbini job against Arasnacka");
                    check(floorNames == "the streets, Konbini Plaza, Arasnacka Tower", $"{tag} floor names ({floorNames})");
                    break;
                case 2:
                    check(speakers.Contains("NARRATOR") && speakers.Contains("CASTLE GUARD") && speakers.Contains("GODRICK") &&
                          all.Contains("Smudged") && all.Contains("Great Beads"),
                        $"{tag} storyline: the narrator, the castle guard and Godrick (the Smudged, the Great Beads)");
                    check(floorNames == "Limpgrave, Stormfail Castle, Godrick", $"{tag} floor names ({floorNames})");
                    break;
                case 3:
                    FloorData second = firstFloor.NextFloor;
                    string reveal = second != null && second.IntroDialogue != null ? Join(second.IntroDialogue) : "";
                    check(second != null && reveal.Contains("Cyberjunk") && reveal.Contains("learn from"),
                        $"{tag} storyline: the Training Set floor reveals ASSIST learned from the archive");
                    check(floorNames == "Data Lake, the Training Set, ASSIST", $"{tag} floor names ({floorNames})");
                    break;
            }
            log($"{tag} area story: {beats.Count} beats, speakers {string.Join(", ", speakers)}, floors {floorNames}");
        }

        /// <summary>Names the game no longer uses (script v2): old floor names and archived speakers.</summary>
        private static readonly string[] RetiredNames =
        {
            "(archived)", "GOLDENPARACHUTE", "Goldenparachute", "corpo plaza", "the field", "KAY",
        };

        /// <summary>Names of the real games and their characters, which the game never shows (only the parodies).</summary>
        private static readonly string[] RealNames =
        {
            "Cyberpunk", "2077", "Elden Ring", "Night City", "Arasaka", "Konpeki", "Silverhand", "Jackie Welles", "Smasher",
            "Limgrave", "Stormveil", "Tarnished", "Melina ", "Melina.", "Melina,", "Grafted", "Great Rune",
        };

        public static bool HasRealName(string text)
        {
            foreach (string name in RealNames)
                if (!string.IsNullOrEmpty(text) && text.Contains(name))
                    return true;
            return false;
        }

        /// <summary>No line shown so far names a real game or character (parody names only, script v2).</summary>
        public void NoRealNames(string tag)
        {
            List<ShownLine> real = Shown.FindAll(l => HasRealName(l.Text) || HasRealName(l.Speaker));
            check(real.Count == 0, $"{tag} no line or card shown names a real game ({Shown.Count} shown" +
                (real.Count > 0 ? "; " + string.Join(" | ", real.ConvertAll(l => l.Text)) : "") + ")");
        }

        // ---------- Cards and system text (script v2) ----------

        /// <summary>One line as it came on screen.</summary>
        public struct ShownLine
        {
            public string Id, Speaker, Text, ShownSpeaker, CardText;
            public bool Card, System;
            public Color Box; // S8 item 12: the box colour per speaker
        }

        /// <summary>Every line shown since the smoke test started (DialogueRunner.LineShown).</summary>
        public static readonly List<ShownLine> Shown = new List<ShownLine>();
        private static bool recording;

        public static void StartRecording()
        {
            if (recording)
                return;
            recording = true;
            DialogueRunner.LineShown += r => Shown.Add(new ShownLine
            {
                Id = r.Current != null ? r.Current.Id : "",
                Speaker = r.CurrentLine?.speaker ?? "",
                Text = r.CurrentLine?.text ?? "",
                ShownSpeaker = r.ShownSpeaker,
                CardText = r.ShownCard,
                Card = r.ShowingCard,
                System = r.ShowingSystem,
                Box = r.BoxColor,
            });
        }

        /// <summary>
        /// Level 1's first floor: the save-file card and the game's title card show full screen, in order, before the
        /// first spoken line; a special speaker is never shown as a name.
        /// </summary>
        public void Cards(string tag)
        {
            int save = Shown.FindIndex(l => l.Id == "floor-1-1-intro" && l.Card && l.CardText.Contains("212 hours played"));
            int title = Shown.FindIndex(l => l.Id == "floor-1-1-intro" && l.Card && l.CardText.StartsWith("CYBERJUNK 2177\n") &&
                                             l.CardText.Contains("One dead man who won't shut up."));
            int spoken = Shown.FindIndex(l => l.Id == "floor-1-1-intro" && !l.Card);
            check(save >= 0 && title > save && spoken > title,
                $"{tag} floor 1-1: the save-file card, then the title card with its tagline, then the first line ({save}, {title}, {spoken})");
            bool named = Shown.Exists(l => DialogueRunner.IsSpecialSpeaker(l.ShownSpeaker));
            check(!named, $"{tag} card / title / system is never shown as a speaker name");
            int cards = Shown.FindAll(l => l.Card).Count;
            log($"{tag} {cards} cards shown so far");
        }

        /// <summary>After Level 1: the save file's "Ending reached" line shows in the box as system text, with no name.</summary>
        public void SystemText(string tag)
        {
            bool shown = Shown.Exists(l => l.Id == "floor-1-3-outro" && l.System && l.ShownSpeaker == "" && l.Text.StartsWith("Ending reached."));
            check(shown, $"{tag} the save file's text after Adam Smashed shows as system text (no speaker name)");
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
            // S18: says which part failed. 3+ (fewer only when the floor has fewer than 2 combat rooms), all different, one in
            // the start room; the combat rooms that had no free spot are named (GroundMessages.RoomsWithoutSpot).
            int combatRooms = 0;
            foreach (Room room in generator.Rooms)
                if (room != null && room.Type == RoomType.Combat && room.EnemySpawnPoints.Count > 0)
                    combatRooms++;
            int wanted = Mathf.Min(3, 1 + combatRooms);
            check(messages.Placed.Count >= wanted && lines.Count == messages.Placed.Count && inStart,
                $"{tag} {messages.Placed.Count} messages on the floor (want {wanted}+: the start room and {combatRooms} combat rooms), " +
                $"{lines.Count} different lines (want all different), {(inStart ? "one" : "none")} in the start room; combat rooms " +
                $"with no free spot: {(messages.RoomsWithoutSpot.Count > 0 ? string.Join(", ", messages.RoomsWithoutSpot) : "none")}");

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
            string closest = "none";
            float closestDistance = float.MaxValue;
            if (apart)
                foreach (Readable other in room.GetComponentsInChildren<Readable>())
                {
                    if (other == note)
                        continue;
                    float d = Vector2.Distance(other.transform.position, note.transform.position);
                    apart &= d >= 2f;
                    if (d < closestDistance)
                    {
                        closestDistance = d;
                        closest = $"{other.name} {d:0.0} away";
                    }
                }
            check(note != null && spawner.PlacedIndex == expected && whereItShould && apart,
                $"{tag} note {expected + 1} of {spawner.Notes?.Lines.Count} lies in {room?.name} ({(floor.IsBossFloor ? "the antechamber" : "a combat room")}, " +
                $"apart from the messages; closest readable: {closest})");
            // S8 build 2: every note must be findable (the ending's empty chair needs all 9): the player can walk to it.
            Physics2D.SyncTransforms();
            float radius = PlayerRadius();
            check(note != null && RoomReachability.Reaches(room, note.transform.position, radius),
                $"{tag} note {expected + 1} can be walked to from the room's door (radius {radius:0.00}, at {(note != null && room != null ? (Vector2)note.transform.position - (Vector2)room.transform.position : Vector2.zero)} from the room's centre)");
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

        /// <summary>The player's solid collider radius (as CheckRoomsWalkable measures it), 0.45 if there's none.</summary>
        private static float PlayerRadius()
        {
            GameObject player = PlayerLocator.Player;
            if (player != null)
                foreach (Collider2D col in player.GetComponentsInChildren<Collider2D>())
                    if (!col.isTrigger)
                        return Mathf.Min(col.bounds.extents.x, col.bounds.extents.y);
            return 0.45f;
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

        public static void Teleport(GameObject player, Vector2 position)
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
