using System.Collections.Generic;
using System.Linq;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using static Game.Dungeon.EditorTools.RoomPrefabBuilder;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Tools > Dungeon > Generate Level 3 Rooms (Core). Builds 8 room prefabs into Prefabs/Dungeon/Level3/:
    /// a start room, six combat rooms (server racks, data bus, cache, kernel, queue, sandbox) and an open boss
    /// arena (ASSIST builds its own walls), painted with placeholder tiles: pale gray floor, white walls and
    /// cold blue circuit lines (tiles in Art/Tiles/Level3/). Every combat room has spawn points and its own
    /// wave config. Safe to run again: only missing rooms are created. After changing a room in Specs(), run Reset Assets to Defaults (or delete that prefab) to rebuild it.
    /// </summary>
    public static class Level3RoomBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Dungeon/Level3";
        public const string TileFolder = "Assets/_Project/Art/Tiles/Level3";
        public const string StartName = "Room_L3_Start";
        public const string BossName = "Room_L3_Boss";
        public const string FragmentName = "Room_L3_Fragment"; // #40: side room, a door each way (unused ones are sealed)

        // Placeholder palette (see docs/art-placeholders.md)
        public static readonly Color FloorColor = new Color(0.80f, 0.82f, 0.86f);
        public static readonly Color WallColor = new Color(0.97f, 0.98f, 0.99f);
        public static readonly Color AccentColor = new Color(0.45f, 0.72f, 0.98f);
        private const int LineSpacing = 6;   // cells between circuit lines
        private const int LineInset = 2;     // the outline runs this many cells inside the walls

        private static Waves W(int minWaves, int maxWaves, int minEnemies, int maxEnemies) =>
            new Waves { MinWaves = minWaves, MaxWaves = maxWaves, MinEnemies = minEnemies, MaxEnemies = maxEnemies, ExtraPerLaterWave = 1 };

        /// <summary>The rooms. Cells run from -Width/2 to Width/2-1 (same for Y); world (0,0) is the centre.</summary>
        public static IEnumerable<RoomSpec> Specs()
        {
            yield return new RoomSpec { Name = StartName, Type = RoomType.Start, Width = 14, Height = 10, Doors = Doors.All };

            yield return new RoomSpec
            {
                Name = "Room_L3_ServerRacks", Type = RoomType.Combat, Width = 22, Height = 16, Doors = Doors.All,
                // Rows of server racks; the centre lanes stay open. 3 tiles tall, so there's a 2-tile path round both ends.
                Obstacles = new[] { new RectInt(-7, 2, 1, 3), new RectInt(-4, 2, 1, 3), new RectInt(3, 2, 1, 3), new RectInt(6, 2, 1, 3),
                                    new RectInt(-7, -4, 1, 3), new RectInt(-4, -4, 1, 3), new RectInt(3, -4, 1, 3), new RectInt(6, -4, 1, 3) },
                Spawns = new[] { new Vector2(-9, 5), new Vector2(8.5f, 5), new Vector2(-9, -5), new Vector2(8.5f, -5), new Vector2(-5.5f, 3.5f), new Vector2(4.5f, -3.5f) },
                Waves = W(2, 3, 3, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L3_DataBus", Type = RoomType.Combat, Width = 22, Height = 14, Doors = Doors.E | Doors.W,
                // Two long bus lines with gaps at both ends.
                Obstacles = new[] { new RectInt(-7, 3, 14, 1), new RectInt(-7, -4, 14, 1) },
                Spawns = new[] { new Vector2(-3, 5), new Vector2(3, 5), new Vector2(-3, -5.5f), new Vector2(3, -5.5f), new Vector2(0, 1.5f) },
                Waves = W(2, 2, 3, 4),
            };
            yield return new RoomSpec
            {
                Name = "Room_L3_Cache", Type = RoomType.Combat, Width = 22, Height = 16, Doors = Doors.N | Doors.S,
                // Four cache blocks.
                Obstacles = new[] { new RectInt(-8, 2, 3, 3), new RectInt(5, 2, 3, 3), new RectInt(-8, -5, 3, 3), new RectInt(5, -5, 3, 3) },
                Spawns = new[] { new Vector2(-4, 5), new Vector2(3.5f, 5), new Vector2(-9, 0), new Vector2(8.5f, 0), new Vector2(-4, -5), new Vector2(3.5f, -5) },
                Waves = W(2, 3, 2, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L3_Kernel", Type = RoomType.Combat, Width = 22, Height = 16, Doors = Doors.N | Doors.E | Doors.W,
                // The kernel: one big block in the middle.
                Obstacles = new[] { new RectInt(-2, -3, 4, 4) },
                Spawns = new[] { new Vector2(-8, 4.5f), new Vector2(7.5f, 4.5f), new Vector2(-8, -5), new Vector2(7.5f, -5), new Vector2(0, -6) },
                Waves = W(3, 3, 2, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L3_Queue", Type = RoomType.Combat, Width = 22, Height = 16, Doors = Doors.S | Doors.E | Doors.W,
                // Queue barriers, with a 2-tile gap to the side walls.
                Obstacles = new[] { new RectInt(-8, 3, 6, 1), new RectInt(2, 3, 6, 1), new RectInt(-6, -3, 12, 1) },
                Spawns = new[] { new Vector2(-6, 5), new Vector2(6, 5), new Vector2(0, 5), new Vector2(-8, -5.5f), new Vector2(7.5f, -5.5f) },
                Waves = W(2, 2, 3, 4),
            };
            yield return new RoomSpec
            {
                Name = "Room_L3_Sandbox", Type = RoomType.Combat, Width = 22, Height = 16, Doors = Doors.All,
                // A hollow box in the middle with a gap on every side.
                Obstacles = new[] { new RectInt(-4, 3, 3, 1), new RectInt(1, 3, 3, 1), new RectInt(-4, -3, 3, 1), new RectInt(1, -3, 3, 1),
                                    new RectInt(-4, -2, 1, 1), new RectInt(-4, 1, 1, 2), new RectInt(3, -2, 1, 1), new RectInt(3, 1, 1, 2) },
                Spawns = new[] { new Vector2(0, 1.5f), new Vector2(-8, 5), new Vector2(7.5f, 5), new Vector2(-8, -5.5f), new Vector2(7.5f, -5.5f) },
                Waves = W(2, 3, 3, 3),
            };
            yield return new RoomSpec { Name = FragmentName, Type = RoomType.Reward, Width = 14, Height = 10, Doors = Doors.All };
            // Three floors per level: floor 2 starts in the Landing, room floors end in the Exit room, the boss floor starts
            // in the Antechamber (FloorAssetBuilder.Level.Floors).
            yield return LandingSpec(3);
            yield return ExitSpec(3);
            yield return AntechamberSpec(3);

            yield return new RoomSpec
            {
                Name = BossName, Type = RoomType.Boss, Width = 30, Height = 20, Doors = Doors.All,
                // Mostly open: ASSIST closes off parts of it with walls during the fight.
                Obstacles = new[] { new RectInt(-10, 6, 1, 1), new RectInt(9, 6, 1, 1), new RectInt(-10, -7, 1, 1), new RectInt(9, -7, 1, 1) },
                Spawns = new[] { new Vector2(0, 0), new Vector2(-9, 0), new Vector2(9, 0) },
            };
        }

        [MenuItem("Tools/Dungeon/Generate Level 3 Rooms (Core)")]
        public static void BuildMenu()
        {
            List<GameObject> rooms = BuildAll();
            Debug.Log($"[Level3RoomBuilder] Built {rooms.Count} rooms in {PrefabFolder}:\n- " + string.Join("\n- ", rooms.Select(r => r.name)));
        }

        [MenuItem("Tools/Dungeon/Generate Level 3 Rooms (Core)", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Builds every room and returns the saved prefabs (start first, boss last).</summary>
        public static List<GameObject> BuildAll() => RoomPrefabBuilder.BuildAll(Specs(), CreatePalette(), PrefabFolder);

        public static Palette CreatePalette() => new Palette
        {
            Floor = PlaceholderTiles.Get($"{TileFolder}/L3_Floor.asset", FloorColor, solid: false),
            Accent = PlaceholderTiles.Get($"{TileFolder}/L3_Circuit.asset", AccentColor, solid: false),
            Wall = PlaceholderTiles.Get($"{TileFolder}/L3_Wall.asset", WallColor, solid: true),
            SealedColor = WallColor,
            AccentPattern = Circuit,
        };

        /// <summary>A blue outline just inside the walls, plus dashed lines every few cells.</summary>
        private static bool Circuit(RoomSpec spec, int x, int y)
        {
            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;
            int left = minX + LineInset, right = maxX - LineInset, bottom = minY + LineInset, top = maxY - LineInset;
            bool insideOutline = x >= left && x <= right && y >= bottom && y <= top;
            if (insideOutline && (x == left || x == right || y == bottom || y == top))
                return true;
            bool dashed = (Mod(x, LineSpacing) == 0 && Mod(y, 2) == 0) || (Mod(y, LineSpacing) == 0 && Mod(x, 2) == 0);
            return insideOutline && dashed;
        }

        private static int Mod(int a, int m) => ((a % m) + m) % m;

        public static GameObject Load(string roomName) => RoomPrefabBuilder.Load(PrefabFolder, roomName);
        public static List<GameObject> LoadCombatRooms() => RoomPrefabBuilder.LoadCombatRooms(PrefabFolder);
    }
}
