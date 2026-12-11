using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Dungeon
{
    /// <summary>
    /// Builds one floor from a FloorData when the scene starts: the start room, then
    /// FloorData.MinRooms..MaxRooms combat rooms in a random order, then the floor's end room (the exit room on a room
    /// floor, the boss room on a boss floor), as a chain on a grid.
    /// The floors of one level share its scene: the Floor field is the level's first floor, and when the run is already
    /// on a later floor of this scene (RunStats.Current.Floor, set by the RunManager before it loads the scene) that
    /// floor is built instead.
    /// Each room is joined to the next through matching doors (an East door to the next room's West door,
    /// and so on), linked with Door.Connect. Every door left without a neighbour is sealed into wall.
    /// Rooms don't touch: walking into a connected doorway moves the player to the other door's EntryPoint
    /// (DoorTransition). The player is put in the start room on GameEvents.PlayerSpawned.
    /// Raises GameEvents.FloorStarted(floor) in Start.
    /// </summary>
    public class FloorGenerator : MonoBehaviour
    {
        [SerializeField] private FloorData floor;
        [Tooltip("0 = a different floor every run. Any other value always gives the same floor (for testing).")]
        [SerializeField] private int seed = 0;
        [Tooltip("Empty space between neighbouring rooms, in world units.")]
        [SerializeField, Min(0f)] private float roomGap = 10f;
        [SerializeField] private bool generateOnAwake = true;
        [SerializeField] private bool raiseFloorStarted = true;
        [Header("Fragment side rooms (#40)")]
        [Tooltip("Fragment rooms each level gets, on its first room floor, off the main path (FloorData.FragmentRoom).")]
        [SerializeField, Min(0)] private int fragmentRooms = 1;
        [Tooltip("Chance of one more fragment room per level, on its last room floor (the one before the boss floor).")]
        [SerializeField, Range(0f, 1f)] private float extraFragmentRoomChance = 0.35f;

        [Header("Shop side rooms (stretch #9)")]
        [Tooltip("Shop rooms per room floor (a copy of the fragment room, off the main path; none on boss floors).")]
        [SerializeField, Min(0)] private int shopRooms = 1;
        [Tooltip("Shown in the middle of a shop room.")]
        [SerializeField] private Sprite shopSprite;
        [SerializeField] private Color shopTint = new Color(1f, 0.85f, 0.3f, 1f);
        [SerializeField, Min(0.1f)] private float shopSpriteScale = 1.6f;
        [Tooltip("A room floor always gets its shop rooms and its fragment rooms: if a seed's layout leaves no free door for " +
                 "one, the next seed is tried, up to this many layouts.")]
        [SerializeField, Min(1)] private int layoutAttempts = 25;

        [Header("Elite rooms (stretch #9)")]
        [Tooltip("Combat rooms per room floor that are elite (never the first combat room; needs 2+ combat rooms).")]
        [SerializeField, Min(0)] private int eliteRooms = 1;
        [SerializeField, Min(0)] private int eliteExtraWaves = 1;
        [Tooltip("Enemies per wave are multiplied by this (rounded up).")]
        [SerializeField, Min(1f)] private float eliteEnemyMultiplier = 1.5f;
        [Tooltip("Chance each enemy is swapped for its elite version (when the floor has one).")]
        [SerializeField, Range(0f, 1f)] private float eliteSwapChance = 0.4f;
        [Tooltip("S12: 50 (was 30), in place of the extra upgrade pick.")]
        [SerializeField, Min(0)] private int eliteBonusCredits = 50;
        [Tooltip("Extra upgrade picks after clearing it (on top of the usual one). S12: 0 (was 1; 6 extra picks a run).")]
        [SerializeField, Min(0)] private int eliteBonusPicks = 0;


        private readonly List<Room> rooms = new List<Room>();
        private readonly Dictionary<Room, Vector2Int> cells = new Dictionary<Room, Vector2Int>();
        private readonly List<Room> sideRooms = new List<Room>();
        private readonly List<Room> shops = new List<Room>();
        private readonly List<Room> elites = new List<Room>();
        private readonly List<Room> allRooms = new List<Room>();
        private GameObject player;

        public FloorData Floor => floor;
        public IReadOnlyList<Room> Rooms => rooms;
        /// <summary>Every room of the floor (the main path; side rooms too). The minimap and door icons use this.</summary>
        public IReadOnlyList<Room> AllRooms => allRooms;
        /// <summary>Fragment rooms off the main path (not in Rooms).</summary>
        public IReadOnlyList<Room> SideRooms => sideRooms;
        /// <summary>Shop rooms off the main path (not in Rooms or SideRooms; in AllRooms).</summary>
        public IReadOnlyList<Room> ShopRooms => shops;
        /// <summary>The elite combat rooms on the main path (they have an EliteRoom).</summary>
        public IReadOnlyList<Room> EliteRooms => elites;
        /// <summary>The room's cell on the floor grid (start room = 0,0).</summary>
        public Vector2Int CellOf(Room room) => room != null && cells.TryGetValue(room, out Vector2Int c) ? c : Vector2Int.zero;
        public Room StartRoom => rooms.Count > 0 ? rooms[0] : null;
        /// <summary>The room the main path ends in: the boss room or the exit room.</summary>
        public Room LastRoom => rooms.Count > 1 ? rooms[rooms.Count - 1] : null;
        /// <summary>The boss room, or null on a room floor (it ends in an exit room).</summary>
        public Room BossRoom => LastRoom != null && LastRoom.Type == RoomType.Boss ? LastRoom : null;
        /// <summary>The exit room, or null on a boss floor.</summary>
        public Room ExitRoom => LastRoom != null && LastRoom.Type == RoomType.Exit ? LastRoom : null;
        /// <summary>The seed the last floor was built with (log it to reproduce a layout).</summary>
        public int UsedSeed { get; private set; }
        /// <summary>Fragment rooms the last layout asked for (FragmentRoomsFor); SideRooms has the ones that fit.</summary>
        public int FragmentRoomsWanted { get; private set; }
        /// <summary>S12, the smoke test's balance sim: how many picks and fragment rooms a run gets.</summary>
        public int FragmentRooms => fragmentRooms;
        public float ExtraFragmentRoomChance => extraFragmentRoomChance;
        public int ShopRoomCount => shopRooms;
        public int EliteRoomCount => eliteRooms;
        public int EliteBonusPicks => eliteBonusPicks;


        public event Action<FloorGenerator> Generated;

        private struct Step
        {
            public Vector2Int Cell;
            public GameObject Template;
            public DoorDirection FromPrevious; // direction of travel from the previous room into this one
        }

        private void Awake()
        {
            FloorData current = Game.Meta.RunStats.Current.Floor;
            if (current != null && current != floor && current.SceneName == gameObject.scene.name)
                floor = current; // a later floor of this level (the scene is shared by the level's floors)
            if (generateOnAwake)
                Generate();
        }

        private void OnEnable() => GameEvents.PlayerSpawned += HandlePlayerSpawned;
        private void OnDisable() => GameEvents.PlayerSpawned -= HandlePlayerSpawned;

        private void Start()
        {
            if (raiseFloorStarted && floor != null)
                GameEvents.RaiseFloorStarted(floor);
        }

        private void HandlePlayerSpawned(GameObject spawned)
        {
            player = spawned;
            PlacePlayerInStartRoom();
        }

        /// <summary>Destroys the current floor (if any) and builds a new one.</summary>
        public void Generate()
        {
            foreach (Room old in allRooms)
                if (old != null)
                    Destroy(old.gameObject);
            rooms.Clear();
            sideRooms.Clear();
            shops.Clear();
            elites.Clear();
            allRooms.Clear();
            cells.Clear();

            if (floor == null || floor.StartRoom == null || floor.EndRoom == null || (floor.RoomTemplates.Count == 0 && floor.MaxRooms > 0))
            {
                Debug.LogError("[FloorGenerator] Needs a FloorData with a Start Room, a Boss or Exit Room, and Room Templates " +
                               "when it has combat rooms.", this);
                return;
            }

            UsedSeed = seed != 0 ? seed : Environment.TickCount;
            System.Random rng;
            int combatCount;
            for (int attempt = 1; ; attempt++)
            {
                if (!BuildLayout(out rng, out combatCount))
                    return;
                bool shopsShort = !floor.IsBossFloor && shops.Count < shopRooms;
                bool fragmentsShort = sideRooms.Count < FragmentRoomsWanted; // a level's only guaranteed one is on floor 1
                if (!shopsShort && !fragmentsShort)
                    break;
                if (attempt >= layoutAttempts)
                {
                    Debug.LogWarning($"[FloorGenerator] Only room for {shops.Count} of {shopRooms} shop rooms and {sideRooms.Count} of " +
                                     $"{FragmentRoomsWanted} fragment rooms after {attempt} layouts.", this);
                    break;
                }
                Debug.Log($"[FloorGenerator] Seed {UsedSeed} left no free door for a shop or fragment room; trying seed {UsedSeed + 1}.", this);
                DiscardLayout();
                UsedSeed++;
            }

            MarkEliteRooms(rng);
            allRooms.AddRange(rooms);
            allRooms.AddRange(sideRooms);
            allRooms.AddRange(shops);

            foreach (Room room in allRooms)
                foreach (Door door in room.Doors)
                    if (door != null && !door.IsConnected)
                        door.Seal();

            Debug.Log($"[FloorGenerator] {floor.DisplayName} floor {floor.FloorNumber} ({floor.FloorName}): start + {combatCount} combat + " +
                      $"{(floor.IsBossFloor ? "boss" : "exit")}, {elites.Count} elite, {shops.Count} shop (seed {UsedSeed}).", this);
            PlacePlayerInStartRoom();
            Generated?.Invoke(this);
        }

        /// <summary>One layout from UsedSeed: the main path, its doors, then the fragment and shop side rooms.</summary>
        private bool BuildLayout(out System.Random rng, out int combatCount)
        {
            rng = new System.Random(UsedSeed);
            combatCount = rng.Next(floor.MinRooms, floor.MaxRooms + 1);

            List<Step> path = Plan(rng, combatCount);
            if (path == null)
            {
                Debug.LogError($"[FloorGenerator] Couldn't fit {combatCount} rooms with the doors the templates have. " +
                               "Add templates with more door combinations.", this);
                return false;
            }

            Vector2 spacing = CellSize();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 position = transform.position + new Vector3(path[i].Cell.x * spacing.x, path[i].Cell.y * spacing.y, 0f);
                GameObject go = Instantiate(path[i].Template, position, Quaternion.identity, transform);
                go.name = $"{i:00} {path[i].Template.name}";
                rooms.Add(go.GetComponent<Room>());
                cells[rooms[i]] = path[i].Cell;
            }

            for (int i = 1; i < rooms.Count; i++)
            {
                DoorDirection dir = path[i].FromPrevious;
                Door exit = rooms[i - 1].GetDoor(dir);
                Door entry = rooms[i].GetDoor(Door.Opposite(dir));
                exit.Connect(entry);
            }

            PlaceFragmentRooms(rng, path, spacing);
            PlaceShopRooms(rng, path, spacing);
            return true;
        }

        /// <summary>Throws away a layout that didn't fit (hidden at once; destroyed at the end of the frame).</summary>
        private void DiscardLayout()
        {
            foreach (Room room in rooms.Concat(sideRooms).Concat(shops))
                if (room != null)
                {
                    room.gameObject.SetActive(false);
                    Destroy(room.gameObject);
                }
            rooms.Clear();
            sideRooms.Clear();
            shops.Clear();
            cells.Clear();
        }

        /// <summary>
        /// Side rooms (#40): the floor's share of the level's fragment rooms (FragmentRoomsFor), each attached to a free
        /// door of a combat room on the main path, in a free cell, so they're never on the way to the boss.
        /// </summary>
        private void PlaceFragmentRooms(System.Random rng, List<Step> path, Vector2 spacing)
        {
            FragmentRoomsWanted = floor.FragmentRoom != null ? FragmentRoomsFor(floor, rng) : 0;
            PlaceSideRooms(rng, path, spacing, FragmentRoomsWanted, sideRooms, "F");
        }

        /// <summary>
        /// Shop rooms (stretch #9): Shop Rooms per room floor, placed like the fragment rooms (a copy of the fragment room
        /// turned into a Shop: its fragment visual removed, the shop sprite in the middle).
        /// </summary>
        private void PlaceShopRooms(System.Random rng, List<Step> path, Vector2 spacing)
        {
            if (floor.IsBossFloor || shopRooms <= 0)
                return;
            PlaceSideRooms(rng, path, spacing, shopRooms, shops, "S");
            foreach (Room shop in shops)
            {
                shop.SetSideRoomType(RoomType.Shop);
                foreach (Game.Art.FragmentVisual fragment in shop.GetComponentsInChildren<Game.Art.FragmentVisual>(true))
                    Destroy(fragment.gameObject);
                var kiosk = new GameObject("ShopKiosk");
                kiosk.transform.SetParent(shop.transform, false);
                kiosk.AddComponent<ShopKiosk>(); // E / Y here opens the shop again (S5 playtest)
                if (shopSprite == null)
                    continue;
                kiosk.transform.localScale = Vector3.one * shopSpriteScale;
                var sr = kiosk.AddComponent<SpriteRenderer>();
                sr.sprite = shopSprite;
                sr.color = shopTint;
                sr.sortingOrder = 5;
            }
        }

        /// <summary>Elite rooms (stretch #9): Elite Rooms combat rooms of the main path, never the first one.</summary>
        private void MarkEliteRooms(System.Random rng)
        {
            var candidates = new List<Room>();
            for (int i = 2; i < rooms.Count - 1; i++) // rooms[1] is the first combat room
                if (rooms[i] != null && rooms[i].Type == RoomType.Combat)
                    candidates.Add(rooms[i]);
            foreach (Room room in Shuffled(candidates, rng))
            {
                if (elites.Count >= eliteRooms)
                    break;
                var elite = room.gameObject.AddComponent<EliteRoom>();
                elite.Configure(eliteExtraWaves, eliteEnemyMultiplier, eliteSwapChance, eliteBonusCredits, eliteBonusPicks);
                room.gameObject.name += " (elite)";
                elites.Add(room);
            }
        }

        /// <summary>Puts up to 'wanted' copies of the fragment room on free doors of main-path combat rooms.</summary>
        private void PlaceSideRooms(System.Random rng, List<Step> path, Vector2 spacing, int wanted, List<Room> into, string prefix)
        {
            if (wanted <= 0 || floor.FragmentRoom == null || !floor.FragmentRoom.TryGetComponent(out Room template))
                return;
            var used = new HashSet<Vector2Int>();
            foreach (Vector2Int c in cells.Values)
                used.Add(c);

            var options = new List<(Room from, DoorDirection dir, Vector2Int cell)>();
            for (int i = 1; i < rooms.Count - 1; i++) // combat rooms only (not start, not boss)
                foreach (DoorDirection dir in AllDirections)
                {
                    Door door = rooms[i].GetDoor(dir);
                    if (door != null && !door.IsConnected && template.GetDoor(Door.Opposite(dir)) != null)
                        options.Add((rooms[i], dir, path[i].Cell + Offset(dir)));
                }
            options = Shuffled(options, rng);

            int placed = 0;
            foreach (var option in options)
            {
                if (placed >= wanted)
                    break;
                if (used.Contains(option.cell) || option.from.GetDoor(option.dir).IsConnected)
                    continue;
                Vector3 position = transform.position + new Vector3(option.cell.x * spacing.x, option.cell.y * spacing.y, 0f);
                GameObject go = Instantiate(floor.FragmentRoom, position, Quaternion.identity, transform);
                var room = go.GetComponent<Room>();
                go.name = $"{prefix}{placed} {floor.FragmentRoom.name}";
                option.from.GetDoor(option.dir).Connect(room.GetDoor(Door.Opposite(option.dir)));
                used.Add(option.cell);
                cells[room] = option.cell;
                into.Add(room);
                placed++;
            }
            if (placed < wanted && prefix == "F")
                Debug.LogWarning($"[FloorGenerator] Only room for {placed} of {wanted} fragment rooms.", this);
        }

        /// <summary>
        /// Fragment rooms are counted per level, so a level has as many as before it became three floors (review edit 2):
        /// Fragment Rooms on the level's first room floor, one more at Extra Fragment Room Chance on its last room floor
        /// (the one before the boss floor), none on a boss floor. A level with one room floor gets both there. The chance
        /// is always rolled, so the rest of a seed's layout is the same on every floor.
        /// </summary>
        private int FragmentRoomsFor(FloorData f, System.Random rng)
        {
            bool extra = rng.NextDouble() < extraFragmentRoomChance;
            if (f.IsBossFloor)
                return 0;
            bool first = f.FloorNumber <= 1;
            bool last = f.NextIsNewLevel || f.NextFloor.IsBossFloor;
            return (first ? fragmentRooms : 0) + (last && extra ? 1 : 0);
        }

        // ---------- Planning ----------

        private List<Step> Plan(System.Random rng, int combatCount)
        {
            int total = combatCount + 2; // start + combat + boss or exit
            var path = new List<Step> { new Step { Cell = Vector2Int.zero, Template = floor.StartRoom } };
            var used = new HashSet<Vector2Int> { Vector2Int.zero };
            var uses = new Dictionary<GameObject, int>();
            return Extend(path, used, uses, total, rng) ? path : null;
        }

        /// <summary>Depth-first search with random order: place the next room next to the last one, or backtrack.</summary>
        private bool Extend(List<Step> path, HashSet<Vector2Int> used, Dictionary<GameObject, int> uses, int total, System.Random rng)
        {
            if (path.Count == total)
                return true;

            Step last = path[path.Count - 1];
            bool placingBoss = path.Count == total - 1;
            Room lastRoom = last.Template.GetComponent<Room>();

            foreach (DoorDirection dir in Shuffled(AllDirections, rng))
            {
                if (path.Count > 1 && dir == Door.Opposite(last.FromPrevious))
                    continue; // that door is where we came in
                if (lastRoom.GetDoor(dir) == null)
                    continue;
                Vector2Int cell = last.Cell + Offset(dir);
                if (used.Contains(cell))
                    continue;

                foreach (GameObject template in Candidates(placingBoss, dir, uses, rng))
                {
                    path.Add(new Step { Cell = cell, Template = template, FromPrevious = dir });
                    used.Add(cell);
                    uses[template] = uses.TryGetValue(template, out int n) ? n + 1 : 1;

                    if (Extend(path, used, uses, total, rng))
                        return true;

                    uses[template]--;
                    used.Remove(cell);
                    path.RemoveAt(path.Count - 1);
                }
            }
            return false;
        }

        /// <summary>Templates that have a door facing back the way we came; least-used first so rooms vary.</summary>
        private List<GameObject> Candidates(bool boss, DoorDirection travel, Dictionary<GameObject, int> uses, System.Random rng)
        {
            var list = new List<GameObject>();
            DoorDirection need = Door.Opposite(travel);
            if (boss)
            {
                GameObject endRoom = floor.EndRoom; // the boss room, or the exit room on a room floor
                if (endRoom != null && HasDoor(endRoom, need))
                    list.Add(endRoom);
                return list;
            }

            foreach (GameObject t in Shuffled(floor.RoomTemplates, rng))
                if (t != null && HasDoor(t, need) && DoorCount(t) >= 2) // a combat room must lead on
                    list.Add(t);
            list.Sort((a, b) => Uses(uses, a).CompareTo(Uses(uses, b))); // stable for equal counts
            return list;
        }

        private static int Uses(Dictionary<GameObject, int> uses, GameObject t) => uses.TryGetValue(t, out int n) ? n : 0;

        private static bool HasDoor(GameObject template, DoorDirection dir)
        {
            var room = template.GetComponent<Room>();
            return room != null && room.GetDoor(dir) != null;
        }

        private static int DoorCount(GameObject template)
        {
            var room = template.GetComponent<Room>();
            int count = 0;
            if (room != null)
                foreach (Door d in room.Doors)
                    if (d != null)
                        count++;
            return count;
        }

        private Vector2 CellSize()
        {
            Vector2 max = Vector2.zero;
            void Consider(GameObject t)
            {
                Room r = t != null ? t.GetComponent<Room>() : null;
                if (r != null)
                    max = Vector2.Max(max, r.Size);
            }
            Consider(floor.StartRoom);
            Consider(floor.EndRoom);
            Consider(floor.FragmentRoom);
            foreach (GameObject t in floor.RoomTemplates)
                Consider(t);
            return max + Vector2.one * roomGap;
        }

        private static readonly DoorDirection[] AllDirections =
            { DoorDirection.North, DoorDirection.South, DoorDirection.East, DoorDirection.West };

        private static Vector2Int Offset(DoorDirection dir)
        {
            switch (dir)
            {
                case DoorDirection.North: return Vector2Int.up;
                case DoorDirection.South: return Vector2Int.down;
                case DoorDirection.East: return Vector2Int.right;
                default: return Vector2Int.left;
            }
        }

        private static List<T> Shuffled<T>(IReadOnlyList<T> items, System.Random rng)
        {
            var list = new List<T>(items);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }

        // ---------- Player ----------

        private void PlacePlayerInStartRoom()
        {
            if (player == null || StartRoom == null)
                return;
            Vector2 position = StartRoom.transform.position;
            if (player.TryGetComponent(out Rigidbody2D body))
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }
            player.transform.position = position;
        }
    }
}
