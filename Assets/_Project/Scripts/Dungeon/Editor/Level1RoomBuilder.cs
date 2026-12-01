using System.Collections.Generic;
using System.Linq;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Tools > Dungeon > Generate Level 1 Rooms. Builds the Level 1 room prefabs from the test tiles
    /// (Art/Tiles/Floor and Wall) into Prefabs/Dungeon/Level1/, following docs/rooms.md:
    /// a start room, six combat rooms with different obstacles and door combinations, and a boss room.
    /// Safe to run again: prefabs are overwritten in place (GUIDs kept), so FloorData references survive.
    /// To add a room, add a RoomSpec to Specs() and run it again.
    /// </summary>
    public static class Level1RoomBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Dungeon/Level1";
        private const string FloorTilePath = "Assets/_Project/Art/Tiles/Floor.asset";
        private const string WallTilePath = "Assets/_Project/Art/Tiles/Wall.asset";

        private const float EntryInset = 2.5f;      // how far inside the room a player arrives
        private const float TriggerMargin = 2f;     // entry trigger stays this far from the outer edge
        private static readonly Color LockedColor = new Color(1f, 0.15f, 0.15f, 0.9f);
        private static readonly Color SealedColor = new Color(0.118f, 0.118f, 0.18f); // same as the Wall tile

        public const string StartName = "Room_L1_Start";
        public const string BossName = "Room_L1_Boss";

        [System.Flags]
        private enum Doors
        {
            N = 1, S = 2, E = 4, W = 8,
            All = N | S | E | W
        }

        private class RoomSpec
        {
            public string Name;
            public RoomType Type;
            public int Width, Height;              // in tiles, even numbers
            public Doors Doors;
            public RectInt[] Obstacles = new RectInt[0]; // wall blocks, in cells (x, y = bottom-left)
            public Vector2[] Spawns = new Vector2[0];    // local positions
        }

        /// <summary>The rooms. Cells run from -Width/2 to Width/2-1 (same for Y); world (0,0) is the centre.</summary>
        private static IEnumerable<RoomSpec> Specs()
        {
            yield return new RoomSpec { Name = StartName, Type = RoomType.Start, Width = 14, Height = 10, Doors = Doors.All };

            yield return new RoomSpec
            {
                Name = "Room_L1_Pillars", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.All,
                Obstacles = new[] { new RectInt(-6, 2, 2, 2), new RectInt(4, 2, 2, 2), new RectInt(-6, -4, 2, 2), new RectInt(4, -4, 2, 2) },
                Spawns = new[] { new Vector2(-8, 4), new Vector2(8, 4), new Vector2(-8, -4), new Vector2(8, -4), new Vector2(0, 4), new Vector2(0, -4) },
            };
            yield return new RoomSpec
            {
                Name = "Room_L1_HallEW", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.E | Doors.W,
                Obstacles = new[] { new RectInt(-6, 2, 12, 1), new RectInt(-6, -3, 12, 1) },
                Spawns = new[] { new Vector2(-4, 4.5f), new Vector2(4, 4.5f), new Vector2(-4, -4.5f), new Vector2(4, -4.5f), new Vector2(0, 0) },
            };
            yield return new RoomSpec
            {
                Name = "Room_L1_HallNS", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.N | Doors.S,
                Obstacles = new[] { new RectInt(-5, -3, 1, 6), new RectInt(4, -3, 1, 6) },
                Spawns = new[] { new Vector2(-8, 3), new Vector2(8, 3), new Vector2(-8, -3), new Vector2(8, -3), new Vector2(0, 0) },
            };
            yield return new RoomSpec
            {
                Name = "Room_L1_TNorth", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.N | Doors.E | Doors.W,
                Obstacles = new[] { new RectInt(-2, -2, 4, 3) },
                Spawns = new[] { new Vector2(-6, 3), new Vector2(6, 3), new Vector2(-6, -4), new Vector2(6, -4), new Vector2(0, -4.5f) },
            };
            yield return new RoomSpec
            {
                Name = "Room_L1_TSouth", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.S | Doors.E | Doors.W,
                Obstacles = new[] { new RectInt(-7, 2, 3, 1), new RectInt(4, 2, 3, 1), new RectInt(-7, -3, 3, 1), new RectInt(4, -3, 3, 1) },
                Spawns = new[] { new Vector2(-5.5f, 4.5f), new Vector2(5.5f, 4.5f), new Vector2(0, 4), new Vector2(-3, 0), new Vector2(3, 0) },
            };
            yield return new RoomSpec
            {
                Name = "Room_L1_Cross", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.All,
                Obstacles = new[] { new RectInt(-4, -1, 8, 1), new RectInt(-1, -3, 2, 5) },
                Spawns = new[] { new Vector2(-6, 4), new Vector2(6, 4), new Vector2(-6, -4), new Vector2(6, -4), new Vector2(-6, 0) },
            };
            yield return new RoomSpec
            {
                Name = BossName, Type = RoomType.Boss, Width = 28, Height = 18, Doors = Doors.All,
                Obstacles = new[] { new RectInt(-8, 3, 2, 2), new RectInt(6, 3, 2, 2), new RectInt(-8, -5, 2, 2), new RectInt(6, -5, 2, 2) },
                Spawns = new[] { new Vector2(0, 0), new Vector2(-10, 0), new Vector2(10, 0) },
            };
        }

        [MenuItem("Tools/Dungeon/Generate Level 1 Rooms")]
        public static void BuildMenu()
        {
            List<GameObject> rooms = BuildAll();
            Debug.Log($"[Level1RoomBuilder] Built {rooms.Count} rooms in {PrefabFolder}:\n- " +
                      string.Join("\n- ", rooms.Select(r => r.name)));
        }

        [MenuItem("Tools/Dungeon/Generate Level 1 Rooms", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Builds every room and returns the saved prefabs (start first, boss last).</summary>
        public static List<GameObject> BuildAll()
        {
            var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>(FloorTilePath);
            var wallTile = AssetDatabase.LoadAssetAtPath<TileBase>(WallTilePath);
            if (floorTile == null || wallTile == null)
                throw new System.InvalidOperationException($"Missing {FloorTilePath} or {WallTilePath}.");

            var result = new List<GameObject>();
            foreach (RoomSpec spec in Specs())
                result.Add(Build(spec, floorTile, wallTile));
            AssetDatabase.SaveAssets();
            return result;
        }

        public static GameObject Load(string roomName) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{roomName}.prefab");

        public static List<GameObject> LoadCombatRooms() =>
            EditorAssetUtil.LoadAllInFolder<GameObject>(PrefabFolder)
                .Where(g => g.TryGetComponent(out Room r) && r.Type == RoomType.Combat)
                .ToList();

        // ---------- One room ----------

        private static GameObject Build(RoomSpec spec, TileBase floorTile, TileBase wallTile)
        {
            var root = new GameObject(spec.Name);
            try
            {
                Sprite square = PlaceholderSprites.Get(PlaceholderShape.Square);
                PaintTiles(root.transform, spec, floorTile, wallTile);

                GameObject triggerGo = EditorAssetUtil.Child(root.transform, "EntryTrigger");
                var box = triggerGo.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(spec.Width - TriggerMargin * 2f, spec.Height - TriggerMargin * 2f);
                var trigger = triggerGo.AddComponent<RoomEntryTrigger>();

                var doors = new List<Door>();
                Transform doorsParent = EditorAssetUtil.Child(root.transform, "Doors").transform;
                foreach (DoorDirection dir in new[] { DoorDirection.North, DoorDirection.South, DoorDirection.East, DoorDirection.West })
                    if (Has(spec.Doors, dir))
                        doors.Add(BuildDoor(doorsParent, spec, dir, square));

                var spawns = new List<Transform>();
                Transform spawnParent = EditorAssetUtil.Child(root.transform, "SpawnPoints").transform;
                for (int i = 0; i < spec.Spawns.Length; i++)
                {
                    if (IsWallCell(spec, Mathf.FloorToInt(spec.Spawns[i].x), Mathf.FloorToInt(spec.Spawns[i].y)))
                        Debug.LogWarning($"[Level1RoomBuilder] {spec.Name}: spawn {i + 1} at {spec.Spawns[i]} is inside a wall.");
                    spawns.Add(EditorAssetUtil.Child(spawnParent, $"Spawn_{i + 1}", spec.Spawns[i]).transform);
                }

                var room = root.AddComponent<Room>();
                EditorAssetUtil.Set(room,
                    ("type", spec.Type),
                    ("size", new Vector2(spec.Width, spec.Height)),
                    ("entryTrigger", trigger),
                    ("doors", doors),
                    ("enemySpawnPoints", spawns));
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }
            return EditorAssetUtil.SavePrefab(root, $"{PrefabFolder}/{spec.Name}.prefab");
        }

        private static void PaintTiles(Transform root, RoomSpec spec, TileBase floorTile, TileBase wallTile)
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
                    floor.SetTile(cell, floorTile);
                    if (IsWallCell(spec, x, y))
                        walls.SetTile(cell, wallTile);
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

        private static bool IsWallCell(RoomSpec spec, int x, int y)
        {
            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;
            foreach (RectInt r in spec.Obstacles)
                if (x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax)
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

        private static Door BuildDoor(Transform parent, RoomSpec spec, DoorDirection dir, Sprite square)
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
            GameObject sealedGo = DoorSprite(doorGo.transform, "Sealed", size, square, SealedColor);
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

        private static bool Has(Doors doors, DoorDirection dir)
        {
            switch (dir)
            {
                case DoorDirection.North: return (doors & Doors.N) != 0;
                case DoorDirection.South: return (doors & Doors.S) != 0;
                case DoorDirection.East: return (doors & Doors.E) != 0;
                default: return (doors & Doors.W) != 0;
            }
        }
    }
}
