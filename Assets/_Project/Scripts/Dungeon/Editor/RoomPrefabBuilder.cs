using System.Collections.Generic;
using System.Linq;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Shared code of the per-level room builders (Level1RoomBuilder, Level2RoomBuilder, Level3RoomBuilder).
    /// Builds one room prefab from a RoomSpec and a Palette, following docs/rooms.md: Grid with Floor and Walls
    /// tilemaps (walls get a collider), an entry trigger, a Door per side with a 2-tile gap in the wall, spawn
    /// points, the Room component and, when the spec has one, a RoomWaves component (the room's wave config).
    /// BuildAll first runs RoomValidator on every spec (paths at least 2 tiles wide, everything reachable from
    /// each door) and throws instead of building if a room fails.
    /// Existing prefabs are kept (create-only); Reset Assets to Defaults overwrites them in place (GUIDs kept), so
    /// FloorData references survive.
    /// </summary>
    public static class RoomPrefabBuilder
    {
        private const float EntryInset = 2.5f;      // how far inside the room a player arrives
        private const float TriggerMargin = 2f;     // entry trigger stays this far from the outer edge
        private static readonly Color LockedColor = new Color(1f, 0.15f, 0.15f, 0.9f);

        [System.Flags]
        public enum Doors
        {
            N = 1, S = 2, E = 4, W = 8,
            All = N | S | E | W
        }

        /// <summary>Waves for one room (see RoomWaves). Null in a spec = the WaveSpawner's defaults.</summary>
        public class Waves
        {
            public int MinWaves = 1, MaxWaves = 2, MinEnemies = 2, MaxEnemies = 3, ExtraPerLaterWave = 1;
        }

        public class RoomSpec
        {
            public string Name;
            public RoomType Type;
            public int Width, Height;                    // in tiles, even numbers
            public Doors Doors;
            public RectInt[] Obstacles = new RectInt[0]; // wall blocks, in cells (x, y = bottom-left)
            public RectInt[] Accents = new RectInt[0];   // floor cells painted with the accent tile (decoration only)
            public Vector2[] Spawns = new Vector2[0];    // local positions
            public Waves Waves;                          // optional per-room wave config
            public System.Action<GameObject> Customize;  // optional: add things to the room (pickups, props) before it's saved
        }

        /// <summary>The tiles a level is painted with.</summary>
        public class Palette
        {
            public TileBase Floor, Wall, Accent;
            /// <summary>Colour of a sealed doorway (should match the wall tile).</summary>
            public Color SealedColor;
            /// <summary>Optional: extra accent cells by pattern, e.g. moss patches. (spec, x, y) -> paint accent.</summary>
            public System.Func<RoomSpec, int, int, bool> AccentPattern;
        }

        /// <summary>Builds every spec into the folder and returns the saved prefabs, in spec order.</summary>
        public static List<GameObject> BuildAll(IEnumerable<RoomSpec> specs, Palette palette, string folder)
        {
            if (palette.Floor == null || palette.Wall == null)
                throw new System.InvalidOperationException("The room palette needs a floor and a wall tile.");
            // Every path 2 tiles wide, every door / entry point / spawn reachable; else nothing is built.
            List<RoomSpec> list = specs.ToList();
            RoomValidator.ValidateOrThrow(list, folder);
            var result = new List<GameObject>();
            foreach (RoomSpec spec in list)
                result.Add(Build(spec, palette, folder));
            AssetDatabase.SaveAssets();
            return result;
        }

        // ---------- Rooms every level has (three floors per level) ----------

        /// <summary>Where a level's second floor starts (the plain arrival room, no pickups).</summary>
        public static RoomSpec LandingSpec(int level) => new RoomSpec
        {
            Name = $"Room_L{level}_Landing", Type = RoomType.Start, Width = 14, Height = 10, Doors = Doors.All,
        };

        /// <summary>Ends a room floor: a small room with the way down (FloorExit) in the middle.</summary>
        public static RoomSpec ExitSpec(int level) => new RoomSpec
        {
            Name = $"Room_L{level}_Exit", Type = RoomType.Exit, Width = 14, Height = 10, Doors = Doors.All, Customize = AddFloorExit,
        };

        /// <summary>
        /// Where a boss floor starts: a hall with four pillars, one door from the boss room. Every path stays 2 tiles wide
        /// (pillars 2 tiles from the walls and from the doorways).
        /// </summary>
        public static RoomSpec AntechamberSpec(int level) => new RoomSpec
        {
            Name = $"Room_L{level}_Antechamber", Type = RoomType.Start, Width = 16, Height = 12, Doors = Doors.All,
            Obstacles = new[] { new RectInt(-5, 1, 2, 2), new RectInt(3, 1, 2, 2), new RectInt(-5, -3, 2, 2), new RectInt(3, -3, 2, 2) },
        };

        /// <summary>The exit object in the middle of an exit room: a trigger with a FloorExit (ArtApplier gives it its look).</summary>
        public static void AddFloorExit(GameObject room)
        {
            GameObject exit = EditorAssetUtil.Child(room.transform, "Exit");
            var trigger = exit.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.8f;
            var sprite = exit.AddComponent<SpriteRenderer>();
            sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Diamond);
            sprite.color = new Color(0.45f, 1f, 0.75f);
            sprite.sortingOrder = SortingOrders.Enemies;
            exit.AddComponent<FloorExit>();
        }

        public static GameObject Load(string folder, string roomName) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/{roomName}.prefab");

        public static List<GameObject> LoadCombatRooms(string folder) =>
            EditorAssetUtil.LoadAllInFolder<GameObject>(folder)
                .Where(g => g.TryGetComponent(out Room r) && r.Type == RoomType.Combat)
                .ToList();

        // ---------- One room ----------

        public static GameObject Build(RoomSpec spec, Palette palette, string folder)
        {
            var root = new GameObject(spec.Name);
            try
            {
                Sprite square = PlaceholderSprites.Get(PlaceholderShape.Square);
                PaintTiles(root.transform, spec, palette);

                GameObject triggerGo = EditorAssetUtil.Child(root.transform, "EntryTrigger");
                var box = triggerGo.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(spec.Width - TriggerMargin * 2f, spec.Height - TriggerMargin * 2f);
                var trigger = triggerGo.AddComponent<RoomEntryTrigger>();

                var doors = new List<Door>();
                Transform doorsParent = EditorAssetUtil.Child(root.transform, "Doors").transform;
                foreach (DoorDirection dir in new[] { DoorDirection.North, DoorDirection.South, DoorDirection.East, DoorDirection.West })
                    if (Has(spec.Doors, dir))
                        doors.Add(BuildDoor(doorsParent, spec, dir, square, palette.SealedColor));

                var spawns = new List<Transform>();
                Transform spawnParent = EditorAssetUtil.Child(root.transform, "SpawnPoints").transform;
                for (int i = 0; i < spec.Spawns.Length; i++)
                {
                    if (IsWallCell(spec, Mathf.FloorToInt(spec.Spawns[i].x), Mathf.FloorToInt(spec.Spawns[i].y)))
                        Debug.LogWarning($"[RoomPrefabBuilder] {spec.Name}: spawn {i + 1} at {spec.Spawns[i]} is inside a wall.");
                    spawns.Add(EditorAssetUtil.Child(spawnParent, $"Spawn_{i + 1}", spec.Spawns[i]).transform);
                }

                var room = root.AddComponent<Room>();
                EditorAssetUtil.Set(room,
                    ("type", spec.Type),
                    ("size", new Vector2(spec.Width, spec.Height)),
                    ("entryTrigger", trigger),
                    ("doors", doors),
                    ("enemySpawnPoints", spawns));

                spec.Customize?.Invoke(root);

                if (spec.Waves != null)
                {
                    var waves = root.AddComponent<RoomWaves>();
                    EditorAssetUtil.Set(waves,
                        ("minWaves", spec.Waves.MinWaves),
                        ("maxWaves", spec.Waves.MaxWaves),
                        ("minEnemiesPerWave", spec.Waves.MinEnemies),
                        ("maxEnemiesPerWave", spec.Waves.MaxEnemies),
                        ("extraEnemiesPerLaterWave", spec.Waves.ExtraPerLaterWave));
                }
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }
            return EditorAssetUtil.SavePrefab(root, $"{folder}/{spec.Name}.prefab");
        }

        private static void PaintTiles(Transform root, RoomSpec spec, Palette palette)
        {
            GameObject gridGo = EditorAssetUtil.Child(root, "Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap floor = Tilemap(gridGo.transform, "Floor", SortingOrders.Floor);
            Tilemap walls = Tilemap(gridGo.transform, "Walls", SortingOrders.Walls);
            walls.gameObject.AddComponent<TilemapCollider2D>();

            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    bool accent = palette.Accent != null &&
                                  (InAny(spec.Accents, x, y) || (palette.AccentPattern != null && palette.AccentPattern(spec, x, y)));
                    floor.SetTile(cell, accent ? palette.Accent : palette.Floor);
                    if (IsWallCell(spec, x, y))
                        walls.SetTile(cell, palette.Wall);
                }
            }
            floor.CompressBounds();
            walls.CompressBounds();
        }

        private static Tilemap Tilemap(Transform grid, string name, int order)
        {
            GameObject go = EditorAssetUtil.Child(grid, name);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return tilemap;
        }

        private static bool InAny(RectInt[] rects, int x, int y)
        {
            foreach (RectInt r in rects)
                if (x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax)
                    return true;
            return false;
        }

        public static bool IsWallCell(RoomSpec spec, int x, int y)
        {
            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;
            if (InAny(spec.Obstacles, x, y))
                return true;

            bool edgeX = x == minX || x == maxX;
            bool edgeY = y == minY || y == maxY;
            if (!edgeX && !edgeY)
                return false;
            if (edgeX && edgeY)
                return true;
            bool inGapX = x == -1 || x == 0; // 2-tile doorway in the middle of each side
            bool inGapY = y == -1 || y == 0;
            if (y == maxY && inGapX && Has(spec.Doors, DoorDirection.North)) return false;
            if (y == minY && inGapX && Has(spec.Doors, DoorDirection.South)) return false;
            if (x == maxX && inGapY && Has(spec.Doors, DoorDirection.East)) return false;
            if (x == minX && inGapY && Has(spec.Doors, DoorDirection.West)) return false;
            return true;
        }

        private static Door BuildDoor(Transform parent, RoomSpec spec, DoorDirection dir, Sprite square, Color sealedColor)
        {
            float halfW = spec.Width * 0.5f, halfH = spec.Height * 0.5f;
            Vector3 position;
            Vector2 size;
            Vector3 inward;
            switch (dir)
            {
                case DoorDirection.North: position = new Vector3(0f, halfH - 0.5f); size = new Vector2(2f, 1f); inward = Vector3.down; break;
                case DoorDirection.South: position = new Vector3(0f, -halfH + 0.5f); size = new Vector2(2f, 1f); inward = Vector3.up; break;
                case DoorDirection.East: position = new Vector3(halfW - 0.5f, 0f); size = new Vector2(1f, 2f); inward = Vector3.left; break;
                default: position = new Vector3(-halfW + 0.5f, 0f); size = new Vector2(1f, 2f); inward = Vector3.right; break;
            }

            GameObject doorGo = EditorAssetUtil.Child(parent, $"Door_{dir.ToString()[0]}", position);

            // Trigger that fills the gap: walking into it while the door is open moves the player on.
            var threshold = doorGo.AddComponent<BoxCollider2D>();
            threshold.isTrigger = true;
            threshold.size = size;

            GameObject blockerGo = EditorAssetUtil.Child(doorGo.transform, "Blocker");
            var blocker = blockerGo.AddComponent<BoxCollider2D>();
            blocker.size = size;

            GameObject locked = DoorSprite(doorGo.transform, "Locked", size, square, LockedColor);
            GameObject sealedGo = DoorSprite(doorGo.transform, "Sealed", size, square, sealedColor);
            GameObject entry = EditorAssetUtil.Child(doorGo.transform, "EntryPoint", inward * EntryInset);

            var door = doorGo.AddComponent<Door>();
            EditorAssetUtil.Set(door,
                ("direction", dir),
                ("blocker", blocker),
                ("lockedVisual", locked),
                ("sealedVisual", sealedGo),
                ("entryPoint", entry.transform));
            doorGo.AddComponent<DoorTransition>();
            return door;
        }

        private static GameObject DoorSprite(Transform door, string name, Vector2 size, Sprite square, Color color)
        {
            GameObject go = EditorAssetUtil.Child(door, name);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = square;
            sprite.color = color;
            sprite.sortingOrder = SortingOrders.Doors;
            go.SetActive(false);
            return go;
        }

        public static bool Has(Doors doors, DoorDirection dir)
        {
            switch (dir)
            {
                case DoorDirection.North: return (doors & Doors.N) != 0;
                case DoorDirection.South: return (doors & Doors.S) != 0;
                case DoorDirection.East: return (doors & Doors.E) != 0;
                default: return (doors & Doors.W) != 0;
            }
        }

        /// <summary>Same position-based noise for every run, so re-running a builder paints the same pattern.</summary>
        public static float Noise(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)int.MaxValue;
            }
        }
    }
}
