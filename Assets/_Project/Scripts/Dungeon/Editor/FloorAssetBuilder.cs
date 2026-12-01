using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Creates or updates Data/Floors/Floor_L1_Cyberjunk.asset. Each builder fills in its own part
    /// (rooms here; enemies, boss, upgrades from their builders through SetFields), and
    /// Tools > Playtest > Build Playable Scenes runs them all.
    /// </summary>
    public static class FloorAssetBuilder
    {
        public const string Level1Path = "Assets/_Project/Data/Floors/Floor_L1_Cyberjunk.asset";
        public const string Level1SceneName = "Level1_Cyberjunk";

        [MenuItem("Tools/Dungeon/Create Level 1 Floor Data")]
        private static void BuildMenu()
        {
            FloorData floor = BuildLevel1Rooms();
            Selection.activeObject = floor;
            Debug.Log($"[FloorAssetBuilder] Updated {Level1Path}.", floor);
        }

        public static FloorData LoadOrCreateLevel1()
        {
            var floor = EditorAssetUtil.LoadOrCreate<FloorData>(Level1Path, out bool created);
            if (created)
            {
                EditorAssetUtil.Set(floor,
                    ("displayName", "Cyberjunk 2177"),
                    ("levelNumber", 1),
                    ("sceneName", Level1SceneName),
                    ("levelCardText", "Welcome to Night-ish City"),
                    ("currencyName", "Teddies"));
            }
            return floor;
        }

        /// <summary>Builds the Level 1 rooms and points the floor at them (4-6 combat rooms).</summary>
        public static FloorData BuildLevel1Rooms()
        {
            Level1RoomBuilder.BuildAll();
            FloorData floor = LoadOrCreateLevel1();
            List<GameObject> combat = Level1RoomBuilder.LoadCombatRooms();
            EditorAssetUtil.Set(floor,
                ("startRoom", Level1RoomBuilder.Load(Level1RoomBuilder.StartName)),
                ("roomTemplates", combat),
                ("bossRoom", Level1RoomBuilder.Load(Level1RoomBuilder.BossName)),
                ("minRooms", 4),
                ("maxRooms", 6));
            AssetDatabase.SaveAssets();
            return floor;
        }

        public static void SetFields(params (string field, object value)[] values)
        {
            EditorAssetUtil.Set(LoadOrCreateLevel1(), values);
            AssetDatabase.SaveAssets();
        }
    }
}
