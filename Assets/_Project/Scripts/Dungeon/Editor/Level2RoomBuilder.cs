using System.Collections.Generic;
using System.Linq;
using Game.Player.EditorTools;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;
using static Game.Dungeon.EditorTools.RoomPrefabBuilder;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Tools > Dungeon > Generate Level 2 Rooms (Elden Necklace). Builds 8 room prefabs into
    /// Prefabs/Dungeon/Level2/: a start room, six combat rooms (courtyard, catacomb, bridge, ruins, chapel,
    /// graveyard) and a boss arena, painted with placeholder tiles: gray stone floor with mossy green patches,
    /// dark mossy walls (tiles in Art/Tiles/Level2/). Every combat room has spawn points and its own wave config.
    /// Safe to run again: only missing rooms are created. After changing a room in Specs(), run Reset Assets to Defaults (or delete that prefab) to rebuild it.
    /// </summary>
    public static class Level2RoomBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Dungeon/Level2";
        public const string TileFolder = "Assets/_Project/Art/Tiles/Level2";
        public const string StartName = "Room_L2_Start";
        public const string BossName = "Room_L2_Boss";
        public const string FragmentName = "Room_L2_Fragment"; // #40: side room, a door each way (unused ones are sealed)

        // Placeholder palette (see docs/art-placeholders.md)
        public static readonly Color StoneColor = new Color(0.42f, 0.42f, 0.40f);
        public static readonly Color MossColor = new Color(0.33f, 0.46f, 0.25f);
        public static readonly Color WallColor = new Color(0.19f, 0.26f, 0.17f);
        private const int MossSeed = 2;
        private const float MossChance = 0.16f;      // per 2x2 patch
        private const float EdgeMossChance = 0.35f;  // extra moss along the walls

        private static Waves W(int minWaves, int maxWaves, int minEnemies, int maxEnemies) =>
            new Waves { MinWaves = minWaves, MaxWaves = maxWaves, MinEnemies = minEnemies, MaxEnemies = maxEnemies, ExtraPerLaterWave = 1 };

        /// <summary>The rooms. Cells run from -Width/2 to Width/2-1 (same for Y); world (0,0) is the centre.</summary>
        public static IEnumerable<RoomSpec> Specs()
        {
            yield return new RoomSpec
            {
                Name = StartName, Type = RoomType.Start, Width = 14, Height = 10, Doors = Doors.All,
                Customize = AddNoonveilPickup, // the third weapon is found here (#29)
            };

            yield return new RoomSpec
            {
                Name = "Room_L2_Courtyard", Type = RoomType.Combat, Width = 24, Height = 16, Doors = Doors.All,
                // Four pillars and a dead tree stump in the middle.
                Obstacles = new[] { new RectInt(-8, 3, 2, 2), new RectInt(6, 3, 2, 2), new RectInt(-8, -5, 2, 2), new RectInt(6, -5, 2, 2), new RectInt(-1, -1, 2, 2) },
                Spawns = new[] { new Vector2(-5, 5.5f), new Vector2(5, 5.5f), new Vector2(-5, -5.5f), new Vector2(5, -5.5f), new Vector2(-9, 4.5f), new Vector2(9, -4.5f) },
                Waves = W(2, 3, 2, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L2_Catacomb", Type = RoomType.Combat, Width = 24, Height = 14, Doors = Doors.E | Doors.W,
                // Burial niches sticking out of the long walls; the middle lane stays open.
                Obstacles = new[] { new RectInt(-8, 3, 1, 3), new RectInt(-2, 3, 1, 3), new RectInt(4, 3, 1, 3),
                                    new RectInt(-5, -6, 1, 3), new RectInt(1, -6, 1, 3), new RectInt(7, -6, 1, 3) },
                Spawns = new[] { new Vector2(-5, 4.5f), new Vector2(1, 4.5f), new Vector2(7, 4.5f), new Vector2(-8, -4.5f), new Vector2(-2, -4.5f), new Vector2(4, -4.5f) },
                Waves = W(2, 2, 3, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L2_Bridge", Type = RoomType.Combat, Width = 20, Height = 16, Doors = Doors.N | Doors.S,
                // Two broken parapets: fight on the bridge or around it.
                Obstacles = new[] { new RectInt(-5, -4, 1, 8), new RectInt(4, -4, 1, 8) },
                Spawns = new[] { new Vector2(-8, 5), new Vector2(7.5f, 5), new Vector2(-8, -5), new Vector2(7.5f, -5), new Vector2(-2.5f, 0), new Vector2(2.5f, 0) },
                Waves = W(2, 2, 2, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L2_Ruins", Type = RoomType.Combat, Width = 24, Height = 16, Doors = Doors.N | Doors.E | Doors.W,
                // L-shaped broken walls and rubble.
                Obstacles = new[] { new RectInt(-8, 2, 3, 1), new RectInt(-8, 3, 1, 2), new RectInt(5, -4, 3, 1), new RectInt(7, -3, 1, 2),
                                    new RectInt(2, 3, 2, 1), new RectInt(-4, -5, 2, 1) },
                Spawns = new[] { new Vector2(-6, 5), new Vector2(8, 5), new Vector2(-9, -5), new Vector2(8, -6), new Vector2(0, -5) },
                Waves = W(2, 3, 2, 3),
            };
            yield return new RoomSpec
            {
                Name = "Room_L2_Chapel", Type = RoomType.Combat, Width = 24, Height = 16, Doors = Doors.S | Doors.E | Doors.W,
                // An altar at the north end (2 tiles clear of the wall behind it) and four pews either side of the aisle.
                Obstacles = new[] { new RectInt(-2, 3, 4, 2), new RectInt(-8, 1, 4, 1), new RectInt(4, 1, 4, 1), new RectInt(-8, -3, 4, 1), new RectInt(4, -3, 4, 1) },
                Spawns = new[] { new Vector2(-9, 4.5f), new Vector2(8, 4.5f), new Vector2(-3.5f, 4.5f), new Vector2(3.5f, 4.5f), new Vector2(-6, -1), new Vector2(6, -1) },
                Waves = W(2, 2, 3, 4),
            };
            yield return new RoomSpec
            {
                Name = "Room_L2_Graveyard", Type = RoomType.Combat, Width = 24, Height = 16, Doors = Doors.All,
                // Rows of tombstones.
                Obstacles = new[] { new RectInt(-8, 3, 1, 2), new RectInt(-5, 3, 1, 2), new RectInt(4, 3, 1, 2), new RectInt(7, 3, 1, 2),
                                    new RectInt(-8, -5, 1, 2), new RectInt(-5, -5, 1, 2), new RectInt(4, -5, 1, 2), new RectInt(7, -5, 1, 2) },
                Spawns = new[] { new Vector2(-6.5f, 5.5f), new Vector2(5.5f, 5.5f), new Vector2(-6.5f, -6), new Vector2(5.5f, -6), new Vector2(-3, 2), new Vector2(2.5f, -2.5f) },
                Waves = W(3, 3, 2, 3),
            };
            yield return new RoomSpec { Name = FragmentName, Type = RoomType.Reward, Width = 14, Height = 10, Doors = Doors.All };
            // Three floors per level: floor 2 starts in the Landing, room floors end in the Exit room, the boss floor starts
            // in the Antechamber (FloorAssetBuilder.Level.Floors).
            yield return LandingSpec(2);
            yield return ExitSpec(2);
            yield return AntechamberSpec(2);

            yield return new RoomSpec
            {
                Name = BossName, Type = RoomType.Boss, Width = 30, Height = 20, Doors = Doors.All,
                // A wide arena for Godrick's sweeps, with four pillars to hide behind.
                Obstacles = new[] { new RectInt(-11, 5, 2, 2), new RectInt(9, 5, 2, 2), new RectInt(-11, -7, 2, 2), new RectInt(9, -7, 2, 2) },
                Spawns = new[] { new Vector2(0, 0), new Vector2(-9, 0), new Vector2(9, 0) },
            };
        }

        [MenuItem("Tools/Dungeon/Generate Level 2 Rooms (Elden Necklace)")]
        public static void BuildMenu()
        {
            List<GameObject> rooms = BuildAll();
            Debug.Log($"[Level2RoomBuilder] Built {rooms.Count} rooms in {PrefabFolder}:\n- " + string.Join("\n- ", rooms.Select(r => r.name)));
        }

        [MenuItem("Tools/Dungeon/Generate Level 2 Rooms (Elden Necklace)", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Builds every room and returns the saved prefabs (start first, boss last).</summary>
        public static List<GameObject> BuildAll() => RoomPrefabBuilder.BuildAll(Specs(), CreatePalette(), PrefabFolder);

        public static Palette CreatePalette() => new Palette
        {
            Floor = PlaceholderTiles.Get($"{TileFolder}/L2_Stone.asset", StoneColor, solid: false),
            Accent = PlaceholderTiles.Get($"{TileFolder}/L2_Moss.asset", MossColor, solid: false),
            Wall = PlaceholderTiles.Get($"{TileFolder}/L2_Wall.asset", WallColor, solid: true),
            SealedColor = WallColor,
            AccentPattern = Moss,
        };

        /// <summary>Noonveil lies in the lower-left of the start room, away from the start point and the doorways.</summary>
        private static void AddNoonveilPickup(GameObject room)
        {
            GameObject prefab = WeaponAssetBuilder.BuildNoonveilPickup();
            var pickup = (GameObject)PrefabUtility.InstantiatePrefab(prefab, room.transform);
            pickup.transform.localPosition = new Vector3(-3.5f, -2.8f, 0f);
        }

        /// <summary>Moss in 2x2 patches, more of it along the walls.</summary>
        private static bool Moss(RoomSpec spec, int x, int y)
        {
            int minX = -spec.Width / 2, maxX = spec.Width / 2 - 1;
            int minY = -spec.Height / 2, maxY = spec.Height / 2 - 1;
            bool nearWall = x <= minX + 1 || x >= maxX - 1 || y <= minY + 1 || y >= maxY - 1;
            float chance = MossChance + (nearWall ? EdgeMossChance : 0f);
            return Noise(x >> 1, y >> 1, MossSeed + spec.Name.Length) < chance;
        }

        public static GameObject Load(string roomName) => RoomPrefabBuilder.Load(PrefabFolder, roomName);
        public static List<GameObject> LoadCombatRooms() => RoomPrefabBuilder.LoadCombatRooms(PrefabFolder);
    }
}
