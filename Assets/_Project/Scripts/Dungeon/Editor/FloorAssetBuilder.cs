using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Dungeon.EditorTools
{
    /// <summary>
    /// Creates or updates the FloorData assets in Data/Floors/.
    ///
    /// Each level has a **level asset** (Floor_L1_Cyberjunk, Floor_L2_EldenNecklace, Floor_L3_Core): the level's shared
    /// values. Each builder fills in its own part there (rooms here; enemies, boss, upgrades, music from their builders
    /// through SetFields). The scenes don't play it.
    ///
    /// The game plays the **floors**: three per level (Level.Floors), each its own FloorData: two room floors (start,
    /// combat rooms, an exit room) and a boss floor (an antechamber, then the boss room), chained through Next Floor
    /// across all levels (Level 3's boss floor has none, so its boss ends the run). BuildFloors creates each floor that's
    /// missing with its identity, rooms and story beats, and fills every empty field (enemy pool, elites, upgrades, music,
    /// ...) from its level asset; values already set on a floor are kept (create-only, like every builder).
    /// Tools > Playtest > Build Playable Scenes runs them all.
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
            /// <summary>The level's three floors, in order (the last one is the boss floor).</summary>
            public Floor[] Floors;
            public Floor FirstFloor => Floors[0];
        }

        /// <summary>
        /// One floor of a level. Combat rooms per level stay what a level had before it was split (Level 1: 4-6, Level 2:
        /// 5-6, Level 3: 5-7). Story beats are docs/story.md ids (null = none).
        /// </summary>
        public class Floor
        {
            public int Number;
            public string Path, Name;
            public int MinRooms, MaxRooms, CombatRoomOffset;
            public bool Boss;
            public string Intro, Outro, BossIntro;
            /// <summary>Names the floor had before (an existing asset still showing one gets Name, once).</summary>
            public string[] OldNames = new string[0];
        }

        /// <summary>A room floor. intro / outro: docs/story.md ids, "" = the default id, null = no beat.</summary>
        private static Floor RoomFloor(int level, int number, string file, string name, int min, int max, int offset,
                                       string intro = "", string outro = "", params string[] oldNames) => new Floor
        {
            Number = number, Path = $"{Folder}/Floor_L{level}_{number}_{file}.asset", Name = name, MinRooms = min, MaxRooms = max,
            CombatRoomOffset = offset, OldNames = oldNames,
            Intro = intro == "" ? $"floor-{level}-{number}-intro" : intro,
            Outro = outro == "" ? $"floor-{level}-{number}-outro" : outro,
        };

        private static Floor BossFloor(int level, string file, string name, int offset, string bossIntro, string intro = "",
                                       params string[] oldNames) => new Floor
        {
            Number = 3, Path = $"{Folder}/Floor_L{level}_3_{file}.asset", Name = name, MinRooms = 0, MaxRooms = 0, Boss = true,
            CombatRoomOffset = offset, OldNames = oldNames, Intro = intro == "" ? $"floor-{level}-3-intro" : intro,
            Outro = $"floor-{level}-3-outro", BossIntro = bossIntro,
        };

        public static readonly Level L1 = new Level
        {
            Number = 1, Path = Level1Path, SceneName = Level1SceneName, DisplayName = "Cyberjunk 2177",
            CardText = "Welcome to Night-ish City", Currency = "Teddies", MinRooms = 4, MaxRooms = 6,
            Floors = new[]
            {
                RoomFloor(1, 1, "Streets", "the streets", 2, 3, 0),
                RoomFloor(1, 2, "CorpoPlaza", "Konbini Plaza", 2, 3, 2, oldNames: new[] { "the corpo plaza" }),
                BossFloor(1, "AdamSmashed", "Arasnacka Tower", 4, "boss-adam", oldNames: new[] { "Adam Smashed" }),
            },
        };

        public static readonly Level L2 = new Level
        {
            Number = 2, Path = Level2Path, SceneName = Level2SceneName, DisplayName = "Elden Necklace",
            CardText = "Welcome to the Lands Between Meetings", Currency = "Runes (Expired)", MinRooms = 5, MaxRooms = 6,
            Floors = new[]
            {
                RoomFloor(2, 1, "Field", "Limpgrave", 2, 3, 0, intro: "level-2-intro", outro: null, oldNames: new[] { "the field" }),
                RoomFloor(2, 2, "StormfailCastle", "Stormfail Castle", 3, 3, 2, outro: null),
                BossFloor(2, "Godrick", "Godrick", 5, "boss-godrick", intro: null),
            },
        };

        public static readonly Level L3 = new Level
        {
            Number = 3, Path = Level3Path, SceneName = Level3SceneName, DisplayName = "The Core",
            CardText = "ASSIST is typing...", Currency = "Tokens", MinRooms = 5, MaxRooms = 7,
            Floors = new[]
            {
                RoomFloor(3, 1, "DataLake", "Data Lake", 2, 3, 0, intro: "level-3-intro"),
                RoomFloor(3, 2, "TrainingSet", "the Training Set", 3, 4, 2),
                BossFloor(3, "Assist", "ASSIST", 5, "boss-assist", intro: null),
            },
        };

        public static IReadOnlyList<Level> Levels => new[] { L1, L2, L3 };

        [MenuItem("Tools/Dungeon/Create Floor Data (Levels 1-3)")]
        private static void BuildMenu()
        {
            BuildAllRooms();
            FloorData first = BuildFloors();
            Selection.activeObject = first;
            Debug.Log($"[FloorAssetBuilder] Updated {Level1Path}, {Level2Path} and {Level3Path}, and their 9 floors.", first);
        }

        // ---------- Floors (three per level) ----------

        /// <summary>Fields a floor takes from its level asset while they're empty on the floor.</summary>
        private static readonly string[] SharedFields =
        {
            "currencySprite", "roomTemplates", "fragmentRoom", "enemyPool", "eliteEnemyPool",
            "techUpgrades", "fragmentUpgrades", "music", "bossMusic",
        };

        /// <summary>The floor's asset (null if it doesn't exist yet).</summary>
        public static FloorData LoadFloor(Floor floor) => AssetDatabase.LoadAssetAtPath<FloorData>(floor.Path);

        /// <summary>The level's first floor: what its scene builds when a run starts there.</summary>
        public static FloorData LoadFirstFloor(Level level) => LoadFloor(level.FirstFloor);

        /// <summary>
        /// Creates the 9 floors that are missing, fills the empty fields of every floor (from its level asset, its rooms
        /// and docs/story.md) and chains them: 1-1 -> 1-2 -> 1-3 -> 2-1 -> ... -> 3-3. Run after the level assets are filled
        /// in (rooms, enemies, boss, upgrades, music) and the story is imported. Returns the first floor.
        /// </summary>
        public static FloorData BuildFloors()
        {
            var made = new List<FloorData>();
            foreach (Level level in Levels)
            {
                FloorData shared = LoadOrCreate(level);
                for (int i = 0; i < level.Floors.Length; i++)
                    made.Add(BuildFloor(level, level.Floors[i], shared));
            }
            for (int i = 0; i < made.Count; i++)
                SetIfEmpty(made[i], "nextFloor", i + 1 < made.Count ? made[i + 1] : null);
            AssetDatabase.SaveAssets();
            return made[0];
        }

        private static FloorData BuildFloor(Level level, Floor def, FloorData shared)
        {
            var floor = EditorAssetUtil.LoadOrCreate<FloorData>(def.Path);
            EditorAssetUtil.Set(floor,
                ("displayName", level.DisplayName),
                ("levelNumber", level.Number),
                ("floorNumber", def.Number),
                ("floorName", def.Name),
                ("sceneName", level.SceneName),
                ("levelCardText", level.CardText),
                ("currencyName", level.Currency),
                ("minRooms", def.MinRooms),
                ("maxRooms", def.MaxRooms),
                ("combatRoomOffset", def.CombatRoomOffset));

            SetIfEmpty(floor, "startRoom", FirstRoomOf(level, def));
            MoveToLanding(level, def, floor);
            SetIfEmpty(floor, def.Boss ? "bossRoom" : "exitRoom", def.Boss ? shared.BossRoom : ExitRoomOf(level));
            if (def.Boss)
                SetIfEmpty(floor, "bossPrefab", shared.BossPrefab);
            CopyIfEmpty(shared, floor, SharedFields);
            AddMissing(floor, "fragmentUpgrades", shared.FragmentUpgrades);

            RenameFromOld(def, floor);
            SetStoryBeats(def, floor);
            return floor;
        }

        /// <summary>
        /// The floor's story beats always follow docs/story.md (the script, not tuning): each beat field is written
        /// directly, even on an existing asset, and a beat the script no longer has is cleared.
        /// </summary>
        private static void SetStoryBeats(Floor def, FloorData floor)
        {
            var so = new SerializedObject(floor);
            bool changed = false;
            foreach ((string field, string id) in new[] { ("introDialogue", def.Intro), ("outroDialogue", def.Outro), ("bossIntroDialogue", def.BossIntro) })
            {
                Object beat = string.IsNullOrEmpty(id) ? null : Game.Story.EditorTools.StoryImporter.Get(id);
                SerializedProperty p = EditorAssetUtil.Prop(so, field);
                if (p.objectReferenceValue == beat)
                    continue;
                p.objectReferenceValue = beat;
                changed = true;
            }
            if (!changed)
                return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(floor);
        }

        /// <summary>
        /// A floor made before its rename (script v2: Konbini Plaza, Arasnacka Tower, Limpgrave) still shows an old name.
        /// Create-only keeps existing assets, so this one field is written directly when it still holds an old name.
        /// </summary>
        private static void RenameFromOld(Floor def, FloorData floor)
        {
            if (def.OldNames == null || System.Array.IndexOf(def.OldNames, floor.FloorName) < 0)
                return;
            var so = new SerializedObject(floor);
            EditorAssetUtil.Prop(so, "floorName").stringValue = def.Name;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(floor);
            Debug.Log($"[FloorAssetBuilder] {floor.name}: renamed to \"{def.Name}\".", floor);
        }

        /// <summary>Where a floor begins: the start room on a level's first floor, the landing on its later room floors
        /// (you arrive down the previous floor's exit), the antechamber on the boss floor.</summary>
        private static GameObject FirstRoomOf(Level level, Floor def) =>
            def.Boss ? AntechamberOf(level) : def.Number == 1 ? StartRoomOf(level) : LandingOf(level) != null ? LandingOf(level) : StartRoomOf(level);

        /// <summary>
        /// A later room floor made before the landing was wired in still starts in its level's start room. The
        /// create-only policy keeps existing assets (EditorAssetUtil.Set does nothing on them), so this one field is
        /// written directly, like ReplaceRetiredRoster. Runs once in effect: afterwards the floor starts in the landing.
        /// </summary>
        private static void MoveToLanding(Level level, Floor def, FloorData floor)
        {
            GameObject landing = LandingOf(level);
            if (def.Boss || def.Number <= 1 || landing == null || floor.StartRoom == null || floor.StartRoom != StartRoomOf(level))
                return;
            var so = new SerializedObject(floor);
            EditorAssetUtil.Prop(so, "startRoom").objectReferenceValue = landing;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(floor);
            Debug.Log($"[FloorAssetBuilder] {floor.name}: starts in {landing.name} now (was the level's start room).", floor);
        }

        private static GameObject StartRoomOf(Level level) => RoomOf(level, "Start");
        private static GameObject LandingOf(Level level) => RoomOf(level, "Landing");
        private static GameObject AntechamberOf(Level level) => RoomOf(level, "Antechamber");
        private static GameObject ExitRoomOf(Level level) => RoomOf(level, "Exit");

        private static GameObject RoomOf(Level level, string name) =>
            RoomPrefabBuilder.Load($"Assets/_Project/Prefabs/Dungeon/Level{level.Number}", $"Room_L{level.Number}_{name}");

        /// <summary>Copies each field from one FloorData to another while it's empty on the other (object or list fields).</summary>
        private static void CopyIfEmpty(FloorData from, FloorData to, IEnumerable<string> fields)
        {
            var source = new SerializedObject(from);
            var target = new SerializedObject(to);
            bool changed = false;
            foreach (string field in fields)
            {
                SerializedProperty s = EditorAssetUtil.Prop(source, field), t = EditorAssetUtil.Prop(target, field);
                if (t.isArray)
                {
                    if (t.arraySize > 0 || s.arraySize == 0)
                        continue;
                    t.arraySize = s.arraySize;
                    for (int i = 0; i < s.arraySize; i++)
                        t.GetArrayElementAtIndex(i).objectReferenceValue = s.GetArrayElementAtIndex(i).objectReferenceValue;
                    changed = true;
                }
                else if (t.objectReferenceValue == null && s.objectReferenceValue != null)
                {
                    t.objectReferenceValue = s.objectReferenceValue;
                    changed = true;
                }
            }
            if (!changed)
                return;
            target.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(to);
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
        /// Stretch #5: if the level asset or one of its floors still holds an enemy of the earlier rosters
        /// (EnemyVariantBuilder.Retired) in its Enemy Pool or Elite Enemy Pool, both lists get the area's own roster.
        /// Runs once in effect: afterwards nothing retired is left, so later tuning is kept.
        /// </summary>
        public static void ReplaceRetiredRoster(Level level, List<GameObject> pool, List<GameObject> elites)
        {
            var targets = new List<FloorData> { LoadOrCreate(level) };
            foreach (Floor f in level.Floors)
            {
                FloorData floor = LoadFloor(f);
                if (floor != null)
                    targets.Add(floor);
            }
            foreach (FloorData floor in targets)
            {
                var so = new SerializedObject(floor);
                if (!HoldsRetired(EditorAssetUtil.Prop(so, "enemyPool")) && !HoldsRetired(EditorAssetUtil.Prop(so, "eliteEnemyPool")))
                    continue;
                WriteList(EditorAssetUtil.Prop(so, "enemyPool"), pool);
                WriteList(EditorAssetUtil.Prop(so, "eliteEnemyPool"), elites);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(floor);
                Debug.Log($"[FloorAssetBuilder] {floor.name}: the area's own enemies replace the earlier roster.", floor);
            }
            AssetDatabase.SaveAssets();
        }

        private static bool HoldsRetired(SerializedProperty list)
        {
            for (int i = 0; i < list.arraySize; i++)
                if (Game.Enemies.EditorTools.EnemyVariantBuilder.IsRetired(list.GetArrayElementAtIndex(i).objectReferenceValue))
                    return true;
            return false;
        }

        private static void WriteList(SerializedProperty list, List<GameObject> items)
        {
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>
        /// Adds the items a list field doesn't have yet. Lets new assets (e.g. a new fragment upgrade) reach floors that
        /// already exist without overwriting anything tuned (the create-only Set does nothing on an existing floor).
        /// </summary>
        public static void AddMissing(Level level, string listField, IEnumerable<Object> items) =>
            AddMissing(LoadOrCreate(level), listField, items);

        /// <summary>AddMissing on one FloorData (a level asset or a floor).</summary>
        public static void AddMissing(FloorData floor, string listField, IEnumerable<Object> items)
        {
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
        public static void SetIfEmpty(Level level, string field, object value) => SetIfEmpty(LoadOrCreate(level), field, value);

        /// <summary>SetIfEmpty on one FloorData (a level asset or a floor).</summary>
        public static void SetIfEmpty(FloorData floor, string field, object value)
        {
            if (value == null)
                return;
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
