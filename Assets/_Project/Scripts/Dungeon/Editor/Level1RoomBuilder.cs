using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static Game.Dungeon.EditorTools.RoomPrefabBuilder;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Tools > Dungeon > Generate Level 1 Rooms. Builds the Level 1 room prefabs from the test tiles
    /// (Art/Tiles/Floor and Wall) into Prefabs/Dungeon/Level1/, following docs/rooms.md:
    /// a start room, six combat rooms with different obstacles and door combinations, and a boss room.
    /// Safe to run again: only missing room prefabs are created; existing ones are kept (Reset Assets to Defaults rebuilds them in place, GUIDs kept).
    /// To add a room, add a RoomSpec to Specs() and run it again. The building itself is in RoomPrefabBuilder.
    /// </summary>
    public static class Level1RoomBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Dungeon/Level1";
        private const string FloorTilePath = "Assets/_Project/Art/Tiles/Floor.asset";
        private const string WallTilePath = "Assets/_Project/Art/Tiles/Wall.asset";
        private static readonly Color SealedColor = new Color(0.118f, 0.118f, 0.18f); // same as the Wall tile

        public const string StartName = "Room_L1_Start";
        public const string BossName = "Room_L1_Boss";
        public const string FragmentName = "Room_L1_Fragment"; // #40: side room, a door each way (unused ones are sealed)

        /// <summary>The rooms. Cells run from -Width/2 to Width/2-1 (same for Y); world (0,0) is the centre.</summary>
        public static IEnumerable<RoomSpec> Specs()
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
            yield return new RoomSpec { Name = FragmentName, Type = RoomType.Reward, Width = 14, Height = 10, Doors = Doors.All };
            // Three floors per level: floor 2 starts in the Landing, room floors end in the Exit room, the boss floor starts
            // in the Antechamber (FloorAssetBuilder.Level.Floors).
            yield return LandingSpec(1);
            yield return ExitSpec(1);
            yield return AntechamberSpec(1);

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
            var palette = new Palette
            {
                Floor = AssetDatabase.LoadAssetAtPath<TileBase>(FloorTilePath),
                Wall = AssetDatabase.LoadAssetAtPath<TileBase>(WallTilePath),
                SealedColor = SealedColor,
            };
            if (palette.Floor == null || palette.Wall == null)
                throw new System.InvalidOperationException($"Missing {FloorTilePath} or {WallTilePath}.");
            return RoomPrefabBuilder.BuildAll(Specs(), palette, PrefabFolder);
        }

        public static GameObject Load(string roomName) => RoomPrefabBuilder.Load(PrefabFolder, roomName);

        public static List<GameObject> LoadCombatRooms() => RoomPrefabBuilder.LoadCombatRooms(PrefabFolder);
    }
}
