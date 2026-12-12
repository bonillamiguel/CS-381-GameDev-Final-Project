using Serializable = System.SerializableAttribute;
using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Elden Necklace (Level 2): messages old players left each other on the ground. When the floor is generated, puts
    /// Per Floor of them in its rooms (the start room, and a spawn point of some combat rooms), each showing a different
    /// line of Messages (docs/story.md, `elden-messages`: speaker = the player who wrote it). Read with E (Readable).
    /// No message repeats within a run (S5 playtest): lines placed on earlier floors of the run (RunStats.Current) are
    /// left out; when they run out, a floor gets fewer.
    /// Fixed messages (script v2) are always placed on their floor, never at random: in the landing room, a room of
    /// the main path, or by the boss door. Reading one can play his line (optionally only once a note of 4472's has
    /// been found), and/or his line once the next combat room on the path is cleared ("...It was right.").
    /// The first message read in a run plays First Read ("They left notes. For each other.").
    /// </summary>
    public class GroundMessages : MonoBehaviour
    {
        public enum Spot
        {
            /// <summary>The landing room (the start room's message spot).</summary>
            StartRoom,
            /// <summary>A room on the main path (Path Index; 0 = the landing room), at a spawn point.</summary>
            PathRoom,
            /// <summary>The landing room, by the door to the boss room (boss floors).</summary>
            BossDoor,
        }

        [Serializable]
        public class FixedMessage
        {
            [Tooltip("The floor of this level it lies on.")]
            [Min(1)] public int floor = 1;
            public Spot spot;
            [Min(0)] public int pathIndex = 1;
            [Tooltip("Its line in Fixed Lines.")]
            [Min(0)] public int line;
            [Tooltip("His line after reading it (optional).")]
            public DialogueData onRead;
            [Tooltip("On Read only plays once this note (0-based) has been found; -1 = always.")]
            public int onReadNeedsNote = -1;
            [Tooltip("His line once the next combat room on the path after it is cleared, if he read it (optional).")]
            public DialogueData afterNextRoom;
        }

        [SerializeField] private FloorGenerator generator;
        [Tooltip("The message prop (a Readable), Prefabs/Story/GroundMessage.")]
        [SerializeField] private Readable prefab;
        [Tooltip("One message per line (speaker = who left it).")]
        [SerializeField] private DialogueData messages;
        [SerializeField, Min(0)] private int perFloor = 4;
        [Tooltip("Where the start room's message lies (local to the room's centre).")]
        [SerializeField] private Vector2 startRoomSpot = new Vector2(3.5f, 2.5f);
        [SerializeField] private string promptText = "[E] read the message";
        [Tooltip("Keeps a message this far from any other readable (e.g. Employee 4472's note).")]
        [SerializeField, Min(0f)] private float spacing = 2f;

        [Header("Fixed messages and his lines (docs/story.md)")]
        [SerializeField] private DialogueRunner runner;
        [Tooltip("The fixed messages' lines (speaker = who left it).")]
        [SerializeField] private DialogueData fixedLines;
        [SerializeField] private List<FixedMessage> fixedMessages = new List<FixedMessage>();
        [Tooltip("The first message read in a run.")]
        [SerializeField] private DialogueData firstRead;
        [Tooltip("How far from the boss door the boss-door message lies (world units, into the room).")]
        [SerializeField, Min(0.5f)] private float bossDoorInset = 2.5f;

        private readonly List<Readable> placed = new List<Readable>();
        private readonly List<(Readable readable, FixedMessage message)> placedFixed = new List<(Readable, FixedMessage)>();
        private readonly List<(Room room, FixedMessage message)> waitingForClear = new List<(Room, FixedMessage)>();
        private static RunStats firstReadRun;

        /// <summary>The random messages on this floor.</summary>
        public IReadOnlyList<Readable> Placed => placed;
        /// <summary>The fixed messages on this floor.</summary>
        public IEnumerable<Readable> FixedPlaced
        {
            get
            {
                foreach (var (r, _) in placedFixed)
                    yield return r;
            }
        }
        public DialogueData FixedLines => fixedLines;
        /// <summary>His lines played here (smoke test).</summary>
        public List<DialogueData> Played { get; } = new List<DialogueData>();

        // The lines placed this run, on every floor so far (the scene reloads between floors, so this is static).
        private static RunStats seenRun;
        private static readonly HashSet<int> seenThisRun = new HashSet<int>();
        private readonly List<int> mine = new List<int>();
        private readonly HashSet<int> earlier = new HashSet<int>();

        /// <summary>The lines this floor shows.</summary>
        public IReadOnlyList<int> PlacedLines => mine;
        /// <summary>The lines earlier floors of this run showed (none of them is on this floor).</summary>
        public IReadOnlyCollection<int> EarlierThisRun => earlier;
        /// <summary>S18: combat rooms of this floor with no spawn point free of other readables (no message there).</summary>
        public IReadOnlyList<string> RoomsWithoutSpot => roomsWithoutSpot;
        private readonly List<string> roomsWithoutSpot = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            seenRun = null;
            seenThisRun.Clear();
            firstReadRun = null;
        }

        private void OnEnable()
        {
            if (generator != null)
                generator.Generated += HandleGenerated;
            GameEvents.RoomCleared += HandleRoomCleared;
        }

        private void OnDisable()
        {
            if (generator != null)
                generator.Generated -= HandleGenerated;
            GameEvents.RoomCleared -= HandleRoomCleared;
        }

        private void Start()
        {
            if (placed.Count == 0 && generator != null && generator.AllRooms.Count > 0)
                Place(); // the floor was built in Awake, before this listened
        }

        private void HandleGenerated(FloorGenerator _) => Place();

        public void Place()
        {
            foreach (Readable r in placed)
                if (r != null)
                    Destroy(r.gameObject);
            placed.Clear();
            foreach (var (r, _) in placedFixed)
                if (r != null)
                    Destroy(r.gameObject);
            placedFixed.Clear();
            waitingForClear.Clear();
            if (seenRun != RunStats.Current)
            {
                seenRun = RunStats.Current;
                seenThisRun.Clear();
            }
            foreach (int line in mine)
                seenThisRun.Remove(line); // this floor placed again: its own lines are free
            mine.Clear();
            roomsWithoutSpot.Clear();
            earlier.Clear();
            earlier.UnionWith(seenThisRun);
            if (generator == null || prefab == null || messages == null || messages.Lines.Count == 0)
                return;

            bool startTaken = PlaceFixed();
            var spots = new List<(Room room, Vector2 at)>();
            Room start = generator.StartRoom;
            if (start != null && !startTaken)
                spots.Add((start, (Vector2)start.transform.position + startRoomSpot));
            var others = new List<(Room, Vector2)>();
            foreach (Room room in generator.Rooms)
            {
                if (room == null || room.Type != RoomType.Combat || room.EnemySpawnPoints.Count == 0)
                    continue;
                // S18: the room's spawn points in a random order, the first one clear of other readables. One random point
                // used to be all it tried: next to 4472's note, the room got no message (S17: 2 on a floor with room for 3).
                var points = new List<Transform>(room.EnemySpawnPoints);
                Shuffle(points);
                Transform point = points.Find(p => p != null && !Readable.AnyWithin(room.transform, p.position, spacing));
                if (point != null)
                    others.Add((room, point.position));
                else
                    roomsWithoutSpot.Add(room.name);
            }
            Shuffle(others);
            spots.AddRange(others);

            var lines = new List<int>();
            for (int i = 0; i < messages.Lines.Count; i++)
                if (!seenThisRun.Contains(i))
                    lines.Add(i);
            Shuffle(lines);

            for (int i = 0; i < spots.Count && i < perFloor && i < lines.Count; i++)
            {
                Readable r = Instantiate(prefab, spots[i].at, Quaternion.identity, spots[i].room.transform);
                r.name = $"GroundMessage {lines[i]}";
                r.Show(messages, lines[i], 1, promptText);
                r.Read += HandleRead;
                placed.Add(r);
                mine.Add(lines[i]);
                seenThisRun.Add(lines[i]);
            }
        }

        private int FloorNumber => generator.Floor != null ? generator.Floor.FloorNumber : 1;

        /// <summary>Puts this floor's fixed messages down. True if one took the landing room's message spot.</summary>
        private bool PlaceFixed()
        {
            bool startTaken = false;
            if (fixedLines == null)
                return false;
            foreach (FixedMessage m in fixedMessages)
            {
                if (m == null || m.floor != FloorNumber || m.line < 0 || m.line >= fixedLines.Lines.Count)
                    continue;
                if (!TryFixedSpot(m, out Room room, out Vector2 at))
                    continue;
                at = Apart(room, at);
                startTaken |= m.spot == Spot.StartRoom;
                Readable r = Instantiate(prefab, at, Quaternion.identity, room.transform);
                r.name = $"FixedMessage {m.line}";
                r.Show(fixedLines, m.line, 1, promptText);
                r.Read += HandleRead;
                placedFixed.Add((r, m));
            }
            return startTaken;
        }

        /// <summary>The spot, or one close by that keeps Spacing from the other readables in the room (e.g. 4472's note).</summary>
        private Vector2 Apart(Room room, Vector2 at)
        {
            Vector2[] nudges = { Vector2.zero, Vector2.left, Vector2.right, Vector2.down, Vector2.up };
            foreach (Vector2 n in nudges)
            {
                Vector2 tryAt = at + n * spacing * 1.1f;
                if (!Readable.AnyWithin(room.transform, tryAt, spacing) && room.WorldBounds.Contains(tryAt))
                    return tryAt;
            }
            return at;
        }

        private bool TryFixedSpot(FixedMessage m, out Room room, out Vector2 at)
        {
            room = null;
            at = Vector2.zero;
            IReadOnlyList<Room> path = generator.Rooms;
            switch (m.spot)
            {
                case Spot.StartRoom:
                    room = generator.StartRoom;
                    if (room != null)
                        at = (Vector2)room.transform.position + startRoomSpot;
                    break;
                case Spot.PathRoom:
                    // That room of the path, or the next combat room after it.
                    for (int i = m.pathIndex; i < path.Count && room == null; i++)
                        if (path[i] != null && path[i].Type == RoomType.Combat && path[i].EnemySpawnPoints.Count > 0)
                            room = path[i];
                    if (room != null)
                    {
                        Transform point = room.EnemySpawnPoints[Random.Range(0, room.EnemySpawnPoints.Count)];
                        at = point != null ? (Vector2)point.position : (Vector2)room.transform.position;
                    }
                    break;
                case Spot.BossDoor:
                    room = generator.StartRoom;
                    Room boss = generator.BossRoom != null ? generator.BossRoom : generator.LastRoom;
                    if (room != null)
                    {
                        Vector2 from = room.transform.position;
                        Vector2 dir = boss != null ? ((Vector2)boss.transform.position - from).normalized : Vector2.up;
                        float reach = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? room.Size.x / 2f : room.Size.y / 2f;
                        at = from + dir * Mathf.Max(0f, reach - bossDoorInset) + new Vector2(-dir.y, dir.x) * 1.2f; // beside the doorway
                    }
                    break;
            }
            return room != null;
        }

        private void HandleRead(Readable read)
        {
            FixedMessage m = null;
            foreach (var (r, fixedOne) in placedFixed)
                if (r == read)
                    m = fixedOne;
            if (firstRead != null && firstReadRun != RunStats.Current)
            {
                firstReadRun = RunStats.Current;
                StartCoroutine(PlayWhenFree(firstRead));
            }
            if (m == null)
                return;
            if (m.onRead != null && (m.onReadNeedsNote < 0 || SaveSystem.Data.HasNote(m.onReadNeedsNote)) && read.TimesRead == 1)
                StartCoroutine(PlayWhenFree(m.onRead));
            if (m.afterNextRoom != null && read.TimesRead == 1)
            {
                Room next = NextCombatRoomAfter(read.GetComponentInParent<Room>());
                if (next != null && !next.IsCleared)
                    waitingForClear.Add((next, m));
            }
        }

        private Room NextCombatRoomAfter(Room room)
        {
            IReadOnlyList<Room> path = generator.Rooms;
            int index = -1;
            for (int i = 0; i < path.Count; i++)
                if (path[i] == room)
                    index = i;
            for (int i = index + 1; index >= 0 && i < path.Count; i++)
                if (path[i] != null && path[i].Type == RoomType.Combat)
                    return path[i];
            return null;
        }

        private void HandleRoomCleared(GameObject cleared)
        {
            for (int i = waitingForClear.Count - 1; i >= 0; i--)
            {
                if (waitingForClear[i].room == null || waitingForClear[i].room.gameObject != cleared)
                    continue;
                StartCoroutine(PlayWhenFree(waitingForClear[i].message.afterNextRoom));
                waitingForClear.RemoveAt(i);
            }
        }

        /// <summary>Plays his line once nothing else is on screen (the message itself is still open when it's read).</summary>
        private IEnumerator PlayWhenFree(DialogueData line)
        {
            float giveUp = Time.realtimeSinceStartup + 30f;
            yield return null;
            while (Time.realtimeSinceStartup < giveUp && (runner == null || runner.IsPlaying || GamePause.IsPaused))
                yield return null;
            if (runner != null && runner.Play(line))
                Played.Add(line);
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
