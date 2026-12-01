using System.Collections.Generic;
using Game.Core;
using Game.Dungeon;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The minimap (#43): a small dark panel in a corner with one square per room, laid out on the floor's grid.
    /// Shows visited rooms, the current one (highlighted) and the known neighbours of visited rooms (doors you've seen);
    /// boss and fragment rooms are coloured once known. An upgrade with the RevealFloor effect (Hand-Drawn Map) shows
    /// every room.
    /// </summary>
    public class MinimapView : MonoBehaviour
    {
        [SerializeField] private FloorGenerator generator;
        [Tooltip("Cells are created under this rect, centred.")]
        [SerializeField] private RectTransform container;
        [SerializeField, Min(4f)] private float cellSize = 26f;
        [SerializeField, Min(0f)] private float gap = 6f;
        [SerializeField] private Color visitedColor = new Color(0.75f, 0.75f, 0.78f, 1f);
        [SerializeField] private Color currentColor = new Color(0.3f, 0.9f, 1f, 1f);
        [SerializeField] private Color knownColor = new Color(0.35f, 0.35f, 0.4f, 1f);
        [SerializeField] private Color bossColor = new Color(0.8f, 0.35f, 1f, 1f);
        [SerializeField] private Color fragmentColor = new Color(0.4f, 0.95f, 1f, 1f);

        private readonly Dictionary<Room, Image> cells = new Dictionary<Room, Image>();
        private readonly HashSet<Room> visited = new HashSet<Room>();
        private Room current;
        private bool revealAll;

        public int ShownCount { get; private set; }
        public int CellCount => cells.Count;
        public bool RevealAll => revealAll;
        public bool IsShown(Room room) => cells.TryGetValue(room, out Image img) && img.gameObject.activeSelf;

        private void OnEnable()
        {
            GameEvents.RoomEntered += HandleRoomEntered;
            GameEvents.UpgradePicked += HandleUpgradePicked;
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
        }

        private void OnDisable()
        {
            GameEvents.RoomEntered -= HandleRoomEntered;
            GameEvents.UpgradePicked -= HandleUpgradePicked;
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
        }

        private void Start()
        {
            Build();
            CheckReveal();
            if (current == null && generator != null && generator.StartRoom != null)
                Enter(generator.StartRoom);
            Refresh();
        }

        private void HandlePlayerSpawned(GameObject _) { CheckReveal(); Refresh(); } // upgrades carried over are applied
        private void HandleUpgradePicked(UpgradeData _) { CheckReveal(); Refresh(); }

        private void HandleRoomEntered(GameObject roomObject)
        {
            if (roomObject != null && roomObject.TryGetComponent(out Room room))
            {
                Enter(room);
                Refresh();
            }
        }

        private void Enter(Room room)
        {
            current = room;
            visited.Add(room);
        }

        private void CheckReveal()
        {
            foreach (UpgradeData u in RunStats.Current.Upgrades)
                if (u != null && u.Effect == UpgradeEffect.RevealFloor)
                    revealAll = true;
        }

        private void Build()
        {
            foreach (Image img in cells.Values)
                if (img != null)
                    Destroy(img.gameObject);
            cells.Clear();
            if (generator == null || container == null)
                return;

            var positions = new Dictionary<Room, Vector2Int>();
            Vector2Int min = new Vector2Int(int.MaxValue, int.MaxValue), max = new Vector2Int(int.MinValue, int.MinValue);
            foreach (Room room in generator.AllRooms)
            {
                if (room == null)
                    continue;
                Vector2Int cell = generator.CellOf(room);
                positions[room] = cell;
                min = Vector2Int.Min(min, cell);
                max = Vector2Int.Max(max, cell);
            }
            Vector2 middle = (Vector2)(min + max) * 0.5f;
            foreach (KeyValuePair<Room, Vector2Int> entry in positions)
            {
                var go = new GameObject($"Cell {entry.Key.name}", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(container, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cellSize, cellSize);
                rt.anchoredPosition = ((Vector2)entry.Value - middle) * (cellSize + gap);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                cells[entry.Key] = image;
            }
        }

        private void Refresh()
        {
            var known = new HashSet<Room>(visited);
            foreach (Room room in visited)
                foreach (Door door in room.Doors)
                    if (door != null && door.IsConnected && door.ConnectedRoom != null)
                        known.Add(door.ConnectedRoom);

            ShownCount = 0;
            foreach (KeyValuePair<Room, Image> entry in cells)
            {
                Room room = entry.Key;
                bool shown = revealAll || known.Contains(room);
                entry.Value.gameObject.SetActive(shown);
                if (!shown)
                    continue;
                ShownCount++;
                Color color = room == current ? currentColor : visited.Contains(room) ? visitedColor : knownColor;
                if (room != current && room.Type == RoomType.Boss)
                    color = bossColor;
                else if (room != current && room.Type == RoomType.Reward)
                    color = fragmentColor;
                entry.Value.color = color;
            }
        }
    }
}
