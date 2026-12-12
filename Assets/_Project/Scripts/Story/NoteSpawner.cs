using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Employee 4472's notes (docs/story.md, `notes-4472`: one line per note, level by level, floor by floor). When a floor
    /// is generated, puts that floor's note in a random combat room (on a boss floor: in the antechamber). Reading it (E)
    /// saves it in SaveData.notesFound, so it can be reread at the Hub desk; all of them add a line to the ending.
    /// Each note gets a NoteBeacon (its own colour, size and a soft glow) so it doesn't pass for a players' message.
    /// </summary>
    public class NoteSpawner : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [Tooltip("The note prop (a Readable), Prefabs/Story/Note4472.")]
        [SerializeField] private Readable prefab;
        [Tooltip("One note per line, in order: level 1 floor 1, level 1 floor 2, ... (speaker = who wrote it).")]
        [SerializeField] private DialogueData notes;
        [SerializeField, Min(1)] private int floorsPerLevel = 3;
        [Tooltip("Where the note lies on a floor with no combat rooms (local to the start room's centre).")]
        [SerializeField] private Vector2 noCombatSpot = new Vector2(0f, 3.5f);
        [Tooltip("Keeps the note this far from any other readable (a ground message).")]
        [SerializeField, Min(0f)] private float spacing = 2f;
        [Tooltip("No combat rooms: how many rings of spots (Spacing x 1.1 apart) around the usual one are tried when it's " +
                 "taken by a message or can't be walked to.")]
        [SerializeField, Min(0)] private int nudgeRings = 3;
        [Tooltip("The player's collider radius, for the walk-to check on that spot.")]
        [SerializeField, Min(0.05f)] private float reachRadius = 0.45f;
        [SerializeField] private string promptText = "[E] read the note";

        [Header("Look (S5 playtest: not like the players' messages)")]
        [Tooltip("The note's colour (the messages are warm orange).")]
        [SerializeField] private Color noteTint = new Color(0.35f, 0.95f, 1f, 1f);
        [SerializeField, Min(0.1f)] private float noteScale = 1.35f;
        [Tooltip("The soft glow under the note.")]
        [SerializeField] private Color glowColor = new Color(0.3f, 0.85f, 1f, 0.55f);
        [Tooltip("Width of the glow, in world units.")]
        [SerializeField, Min(0f)] private float glowDiameter = 3.2f;
        [Tooltip("How much the glow fades in and out (0 = steady).")]
        [SerializeField, Range(0f, 1f)] private float glowPulse = 0.5f;
        [SerializeField, Min(0f)] private float glowPulseSpeed = 2f;

        /// <summary>The note on this floor (null if none).</summary>
        public Readable Placed { get; private set; }
        /// <summary>Which note it is (0-based), -1 if none.</summary>
        public int PlacedIndex { get; private set; } = -1;
        public DialogueData Notes => notes;


        private void OnEnable()
        {
            if (generator != null)
                generator.Generated += HandleGenerated;
        }

        private void OnDisable()
        {
            if (generator != null)
                generator.Generated -= HandleGenerated;
        }

        private void Start()
        {
            if (Placed == null && generator != null && generator.AllRooms.Count > 0)
                Place(); // the floor was built in Awake, before this listened
        }

        private void HandleGenerated(FloorGenerator _) => Place();

        /// <summary>The note index for a floor: level by level, floor by floor (-1 if there's no such note).</summary>
        public int IndexOf(FloorData floor)
        {
            if (floor == null || notes == null)
                return -1;
            int index = (floor.LevelNumber - 1) * floorsPerLevel + Mathf.Max(1, floor.FloorNumber) - 1;
            return index >= 0 && index < notes.Lines.Count ? index : -1;
        }

        public void Place()
        {
            if (Placed != null)
            {
                Placed.Read -= HandleRead;
                Destroy(Placed.gameObject);
            }
            Placed = null;
            PlacedIndex = -1;
            int index = generator != null ? IndexOf(generator.Floor) : -1;
            if (index < 0 || prefab == null)
                return;

            var spots = new List<(Room room, Vector2 at)>();
            foreach (Room room in generator.Rooms)
            {
                if (room == null || room.Type != RoomType.Combat)
                    continue;
                foreach (Transform point in room.EnemySpawnPoints)
                    if (point != null && !Readable.AnyWithin(room.transform, point.position, spacing))
                        spots.Add((room, point.position));
            }
            if (spots.Count == 0 && generator.StartRoom != null)
                spots.Add((generator.StartRoom, NoCombatSpot(generator.StartRoom)));
            if (spots.Count == 0)
                return;

            // A random room first (so a room with many spawn points isn't likelier), then a random point in it.
            var rooms = new List<Room>();
            foreach (var s in spots)
                if (!rooms.Contains(s.room))
                    rooms.Add(s.room);
            Room chosen = rooms[UnityEngine.Random.Range(0, rooms.Count)];
            List<(Room room, Vector2 at)> inRoom = spots.FindAll(s => s.room == chosen);
            (Room room, Vector2 at) spot = inRoom[UnityEngine.Random.Range(0, inRoom.Count)];

            Placed = Instantiate(prefab, spot.at, Quaternion.identity, spot.room.transform);
            Placed.name = $"Note4472 {index + 1}";
            Placed.Show(notes, index, 1, promptText);
            if (Placed.TryGetComponent(out SpriteRenderer _))
                Placed.gameObject.AddComponent<NoteBeacon>()
                    .Configure(noteTint, noteScale, glowColor, glowDiameter, glowPulse, glowPulseSpeed);
            Placed.Read += HandleRead;
            PlacedIndex = index;
        }

        /// <summary>
        /// Where the note lies on a floor with no combat rooms (boss floors: the antechamber). The usual spot unless a
        /// ground message is already within Spacing there (S8: Godrick's "you can do this. we all did." by the boss door
        /// lay 1.2 units from it) or the player can't walk to it; then the closest spot around it that is clear of both.
        /// </summary>
        private Vector2 NoCombatSpot(Room room)
        {
            Vector2 centre = room.transform.position;
            Vector2 usual = centre + noCombatSpot;
            Physics2D.SyncTransforms(); // the rooms were placed this frame
            float step = spacing * 1.1f;
            for (int ring = 0; ring <= nudgeRings; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 8); k++)
                {
                    float angle = k * Mathf.PI / 4f;
                    Vector2 at = usual + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * step * ring;
                    if (!Readable.AnyWithin(room.transform, at, spacing) && RoomReachability.Reaches(room, at, reachRadius))
                        return at;
                }
            return usual;
        }

        private void HandleRead(Readable readable)
        {
            if (PlacedIndex >= 0 && SaveSystem.Data.AddNote(PlacedIndex))
                SaveSystem.Save();
        }
    }
}
