using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// Elden Necklace (Level 2): messages old players left each other on the ground. When the floor is generated, puts
    /// Per Floor of them in its rooms (the start room, and a spawn point of some combat rooms), each showing a different
    /// line of Messages (docs/story.md, `elden-messages`: speaker = the player who wrote it). Read with E (Readable).
    /// </summary>
    public class GroundMessages : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [Tooltip("The message prop (a Readable), Prefabs/Story/GroundMessage.")]
        [SerializeField] private Readable prefab;
        [Tooltip("One message per line (speaker = who left it).")]
        [SerializeField] private DialogueData messages;
        [SerializeField, Min(0)] private int perFloor = 4;
        [Tooltip("Where the start room's message lies (local to the room's centre).")]
        [SerializeField] private Vector2 startRoomSpot = new Vector2(3.5f, 2.5f);
        [SerializeField] private string promptText = "[E] read the message";

        private readonly List<Readable> placed = new List<Readable>();

        public IReadOnlyList<Readable> Placed => placed;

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
            if (generator == null || prefab == null || messages == null || messages.Lines.Count == 0)
                return;

            var spots = new List<(Room room, Vector2 at)>();
            Room start = generator.StartRoom;
            if (start != null)
                spots.Add((start, (Vector2)start.transform.position + startRoomSpot));
            var others = new List<(Room, Vector2)>();
            foreach (Room room in generator.Rooms)
            {
                if (room == null || room.Type != RoomType.Combat || room.EnemySpawnPoints.Count == 0)
                    continue;
                Transform point = room.EnemySpawnPoints[Random.Range(0, room.EnemySpawnPoints.Count)];
                if (point != null)
                    others.Add((room, point.position));
            }
            Shuffle(others);
            spots.AddRange(others);

            var lines = new List<int>();
            for (int i = 0; i < messages.Lines.Count; i++)
                lines.Add(i);
            Shuffle(lines);

            for (int i = 0; i < spots.Count && i < perFloor && i < lines.Count; i++)
            {
                Readable r = Instantiate(prefab, spots[i].at, Quaternion.identity, spots[i].room.transform);
                r.name = $"GroundMessage {lines[i]}";
                r.Show(messages, lines[i], 1, promptText);
                placed.Add(r);
            }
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
