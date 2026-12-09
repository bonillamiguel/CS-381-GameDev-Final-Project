using Game.Core;
using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Door reward icons (#43): every connected door gets a small placeholder shape just inside the room, showing what
    /// is on the other side: combat, elite combat (gold, bigger), fragment (reward), shop, boss, or the exit to the next
    /// floor. Added once the floor is
    /// generated. Shapes and colours
    /// are serialized (placeholder art).
    /// </summary>
    public class DoorIcons : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [SerializeField] private Sprite combatSprite;
        [SerializeField] private Sprite fragmentSprite;
        [SerializeField] private Sprite bossSprite;
        [Tooltip("The exit room of a room floor (empty = the boss sprite).")]
        [SerializeField] private Sprite exitSprite;
        [SerializeField] private Color combatColor = new Color(1f, 0.35f, 0.3f, 0.9f);
        [SerializeField] private Color fragmentColor = new Color(0.4f, 0.95f, 1f, 0.95f);
        [SerializeField] private Color bossColor = new Color(0.8f, 0.35f, 1f, 0.95f);
        [SerializeField] private Color exitColor = new Color(0.45f, 1f, 0.75f, 0.95f);
        [Header("Stretch #9")]
        [Tooltip("An elite combat room (empty = the combat sprite, in the elite colour).")]
        [SerializeField] private Sprite eliteSprite;
        [SerializeField] private Color eliteColor = new Color(1f, 0.8f, 0.2f, 1f);
        [SerializeField, Min(0.1f)] private float eliteSize = 0.95f;
        [Tooltip("A shop room (empty = the fragment sprite, in the shop colour).")]
        [SerializeField] private Sprite shopSprite;
        [SerializeField] private Color shopColor = new Color(1f, 0.85f, 0.3f, 0.95f);
        [SerializeField, Min(0.1f)] private float size = 0.7f;
        [SerializeField, Min(0.1f)] private float bossSize = 1.1f;
        [Tooltip("How far inside the room (from the door) the icon sits, in world units.")]
        [SerializeField, Min(0f)] private float inset = 1.6f;
        [SerializeField] private int sortingOrder = 25;

        public int IconCount { get; private set; }
        private readonly System.Collections.Generic.Dictionary<RoomType, int> counts = new System.Collections.Generic.Dictionary<RoomType, int>();
        /// <summary>How many icons point at rooms of this type.</summary>
        public int CountOf(RoomType type) => counts.TryGetValue(type, out int n) ? n : 0;
        /// <summary>How many icons point at elite rooms (also counted as Combat).</summary>
        public int EliteCount { get; private set; }
        /// <summary>The colour elite rooms are marked with (smoke test).</summary>
        public Color EliteColor => eliteColor;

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

        private void Start() => Build();

        private void HandleGenerated(FloorGenerator _) => Build();

        public void Build()
        {
            foreach (Transform child in transform)
                Destroy(child.gameObject);
            IconCount = 0;
            EliteCount = 0;
            counts.Clear();
            if (generator == null)
                return;
            foreach (Room room in generator.AllRooms)
            {
                if (room == null)
                    continue;
                foreach (Door door in room.Doors)
                {
                    if (door == null || !door.IsConnected || door.ConnectedRoom == null)
                        continue;
                    if (!Icon(door.ConnectedRoom.Type, out Sprite sprite, out Color color, out float s))
                        continue;
                    bool elite = EliteRoom.Is(door.ConnectedRoom.gameObject);
                    if (elite)
                    {
                        sprite = eliteSprite != null ? eliteSprite : sprite;
                        color = eliteColor;
                        s = eliteSize;
                        EliteCount++;
                    }
                    Vector2 doorPos = door.transform.position;
                    Vector2 inward = ((Vector2)room.transform.position - doorPos).normalized;
                    var go = new GameObject($"DoorIcon {room.name} -> {door.ConnectedRoom.name}");
                    go.transform.SetParent(transform, false);
                    go.transform.position = doorPos + inward * inset;
                    go.transform.localScale = new Vector3(s, s, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.color = color;
                    sr.sortingOrder = sortingOrder;
                    IconCount++;
                    counts[door.ConnectedRoom.Type] = CountOf(door.ConnectedRoom.Type) + 1;
                }
            }
        }

        private bool Icon(RoomType type, out Sprite sprite, out Color color, out float s)
        {
            s = size;
            switch (type)
            {
                case RoomType.Combat: sprite = combatSprite; color = combatColor; return sprite != null;
                case RoomType.Reward: sprite = fragmentSprite; color = fragmentColor; return sprite != null;
                case RoomType.Shop: sprite = shopSprite != null ? shopSprite : fragmentSprite; color = shopColor; return sprite != null;
                case RoomType.Boss: sprite = bossSprite; color = bossColor; s = bossSize; return sprite != null;
                case RoomType.Exit: sprite = exitSprite != null ? exitSprite : bossSprite; color = exitColor; s = bossSize; return sprite != null;
                default: sprite = null; color = Color.clear; return false;
            }
        }
    }
}
