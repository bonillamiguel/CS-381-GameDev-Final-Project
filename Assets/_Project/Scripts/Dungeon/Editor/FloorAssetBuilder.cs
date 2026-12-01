using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Creates or updates the three FloorData assets in Data/Floors/ and chains them
    /// (Level 1 -> Level 2 -> Level 3; Level 3 has no Next Floor, so its boss ends the run).
    /// Each builder fills in its own part (rooms here; enemies, boss, upgrades from their builders through
    /// SetFields), and Tools > Playtest > Build Playable Scenes runs them all.
    /// </summary>
    public static class FloorAssetBuilder
    {
        public const string Folder = "Assets/_Project/Data/Floors";
        public const string Level1Path = Folder + "/Floor_L1_Cyberjunk.asset";
        public const string Level2Path = Folder + "/Floor_L2_EldenNecklace.asset";
        public const string Level3Path = Folder + "/Floor_L3_Core.asset";
        public const string Level1SceneName = "Level1_Cyberjunk";
        public const string Level2SceneName = "Level2_EldenNecklace";
        public const string Level3SceneName = "Level3_Core";

        /// <summary>Identity of one level. The text lives here so a re-run keeps it the same.</summary>
        public class Level
        {
            public int Number;
            public string Path, SceneName, DisplayName, CardText, Currency;
            public int MinRooms, MaxRooms;
        }

        public static readonly Level L1 = new Level
        {
            Number = 1, Path = Level1Path, SceneName = Level1SceneName, DisplayName = "Cyberjunk 2177",
            CardText = "Welcome to Night-ish City", Currency = "Teddies", MinRooms = 4, MaxRooms = 6,
        };

        public static readonly Level L2 = new Level
        {
            Number = 2, Path = Level2Path, SceneName = Level2SceneName, DisplayName = "Elden Necklace",
            CardText = "Welcome to the Lands Between Meetings", Currency = "Runes (Expired)", MinRooms = 5, MaxRooms = 6,
        };

        public static readonly Level L3 = new Level
        {
            Number = 3, Path = Level3Path, SceneName = Level3SceneName, DisplayName = "The Core",
            CardText = "ASSIST is typing...", Currency = "Tokens", MinRooms = 5, MaxRooms = 7,
        };

        public static IReadOnlyList<Level> Levels => new[] { L1, L2, L3 };

        [MenuItem("Tools/Dungeon/Create Floor Data (Levels 1-3)")]
        private static void BuildMenu()
        {
            FloorData first = BuildAllRooms();
            Selection.activeObject = first;
            Debug.Log($"[FloorAssetBuilder] Updated {Level1Path}, {Level2Path} and {Level3Path}.", first);
        }

        /// <summary>Loads the level's FloorData (creating it if needed). Its fields are only written when it was just created (or when resetting).</summary>
        public static FloorData LoadOrCreate(Level level)
        {
            var floor = EditorAssetUtil.LoadOrCreate<FloorData>(level.Path);
            EditorAssetUtil.Set(floor,
                ("displayName", level.DisplayName),
                ("levelNumber", level.Number),
                ("sceneName", level.SceneName),
                ("levelCardText", level.CardText),
                ("currencyName", level.Currency),
                ("minRooms", level.MinRooms),
                ("maxRooms", level.MaxRooms));
            return floor;
        }

        public static FloorData LoadOrCreateLevel1() => LoadOrCreate(L1);

        /// <summary>Builds the room prefabs of every level, points each floor at its rooms and chains the floors.</summary>
        public static FloorData BuildAllRooms()
        {
            FloorData l1 = BuildLevel1Rooms();
            FloorData l2 = BuildLevel2Rooms();
            FloorData l3 = BuildLevel3Rooms();
            EditorAssetUtil.Set(l1, ("nextFloor", l2));
            EditorAssetUtil.Set(l2, ("nextFloor", l3));
            EditorAssetUtil.Set(l3, ("nextFloor", null));
            AssetDatabase.SaveAssets();
            return l1;
        }

        /// <summary>Builds the Level 1 rooms and points the floor at them.</summary>
        public static FloorData BuildLevel1Rooms()
        {
            Level1RoomBuilder.BuildAll();
            FloorData floor = SetRooms(L1, Level1RoomBuilder.Load(Level1RoomBuilder.StartName),
                Level1RoomBuilder.LoadCombatRooms(), Level1RoomBuilder.Load(Level1RoomBuilder.BossName));
            SetIfEmpty(L1, "fragmentRoom", Level1RoomBuilder.Load(Level1RoomBuilder.FragmentName));
            return floor;
        }

        /// <summary>Builds the Level 2 (Elden Necklace) rooms and points the floor at them.</summary>
        public static FloorData BuildLevel2Rooms()
        {
            Level2RoomBuilder.BuildAll();
            FloorData floor = SetRooms(L2, Level2RoomBuilder.Load(Level2RoomBuilder.StartName),
                Level2RoomBuilder.LoadCombatRooms(), Level2RoomBuilder.Load(Level2RoomBuilder.BossName));
            SetIfEmpty(L2, "fragmentRoom", Level2RoomBuilder.Load(Level2RoomBuilder.FragmentName));
            return floor;
        }

        /// <summary>Builds the Level 3 (Core) rooms and points the floor at them.</summary>
        public static FloorData BuildLevel3Rooms()
        {
            Level3RoomBuilder.BuildAll();
            FloorData floor = SetRooms(L3, Level3RoomBuilder.Load(Level3RoomBuilder.StartName),
                Level3RoomBuilder.LoadCombatRooms(), Level3RoomBuilder.Load(Level3RoomBuilder.BossName));
            SetIfEmpty(L3, "fragmentRoom", Level3RoomBuilder.Load(Level3RoomBuilder.FragmentName));
            return floor;
        }

        private static FloorData SetRooms(Level level, GameObject start, List<GameObject> combat, GameObject boss)
        {
            FloorData floor = LoadOrCreate(level);
            EditorAssetUtil.Set(floor,
                ("startRoom", start),
                ("roomTemplates", combat),
                ("bossRoom", boss));
            AssetDatabase.SaveAssets();
            return floor;
        }

        /// <summary>Sets fields on one level's FloorData (enemy pool, boss, upgrades, ...).</summary>
        public static void SetFields(Level level, params (string field, object value)[] values)
        {
            EditorAssetUtil.Set(LoadOrCreate(level), values);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Adds the items a list field doesn't have yet. Lets new assets (e.g. a new fragment upgrade) reach floors that
        /// already exist without overwriting anything tuned (the create-only Set does nothing on an existing floor).
        /// </summary>
        public static void AddMissing(Level level, string listField, IEnumerable<Object> items)
        {
            FloorData floor = LoadOrCreate(level);
            var so = new SerializedObject(floor);
            SerializedProperty list = EditorAssetUtil.Prop(so, listField);
            var have = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++)
                have.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);
            bool changed = false;
            foreach (Object item in items)
            {
                if (item == null || have.Contains(item))
                    continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
                have.Add(item);
                changed = true;
            }
            if (!changed)
                return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(floor);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Sets an object field (or an empty list field) only when it's empty; a value someone set is kept.</summary>
        public static void SetIfEmpty(Level level, string field, object value)
        {
            FloorData floor = LoadOrCreate(level);
            var so = new SerializedObject(floor);
            SerializedProperty p = EditorAssetUtil.Prop(so, field);
            bool empty = p.isArray ? p.arraySize == 0 : p.objectReferenceValue == null;
            if (!empty)
                return;
            if (p.isArray && value is System.Collections.IList items)
            {
                p.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = items[i] as Object;
            }
            else
            {
                p.objectReferenceValue = value as Object;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(floor);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Level 1 only (kept for older callers).</summary>
        public static void SetFields(params (string field, object value)[] values) => SetFields(L1, values);
    }
}
