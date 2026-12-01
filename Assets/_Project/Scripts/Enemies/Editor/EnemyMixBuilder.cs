using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Enemy Mixes (Levels 1-3): the difficulty curve (#35), one EnemyMixData per level in
    /// Data/Enemies/Mix/. Build Playable Scenes also runs it and gives each level's WaveSpawner its mix.
    /// Create-only like every builder: tune the assets in the Inspector; Reset Assets to Defaults puts these values back.
    ///
    /// Default curve (dev plan: "Level 1 uses rushers, ranged and tanks, with exploders late. Level 2 adds summoners
    /// and exploders. The Core mixes everything"):
    ///   Level 1: melee, rusher and ranged from the first room; one tank from room 2; summoner and exploders from room 3.
    ///   Level 2: rusher, ranged and up to 2 tanks from the first room; summoner and exploders from room 2.
    ///   Level 3: everything from the first room, more exploders, up to 2 summoners; one extra enemy per wave.
    /// Per-enemy stats (Level 2 ~1.3x HP, Level 3 ~1.6x) stay on the EnemyData assets; Health Multiplier starts at 1.
    /// </summary>
    public static class EnemyMixBuilder
    {
        public const string Folder = "Assets/_Project/Data/Enemies/Mix";
        private const string Prefabs = "Assets/_Project/Prefabs/Enemies";

        public static string PathFor(int level) => $"{Folder}/EnemyMix_L{level}.asset";

        [MenuItem("Tools/Playtest/Create Enemy Mixes (Levels 1-3)")]
        private static void BuildMenu()
        {
            EnemyMixData first = Build(1);
            Build(2);
            Build(3);
            AssetDatabase.SaveAssets();
            Selection.activeObject = first;
            Debug.Log($"[EnemyMixBuilder] Enemy mixes ready in {Folder}.", first);
        }

        [MenuItem("Tools/Playtest/Create Enemy Mixes (Levels 1-3)", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Loads the level's mix, creating it with the default curve if it doesn't exist (or when resetting).</summary>
        public static EnemyMixData Build(int level)
        {
            string path = PathFor(level);
            var mix = EditorAssetUtil.LoadOrCreate<EnemyMixData>(path);
            if (!EditorAssetUtil.MayWrite(mix))
                return mix; // tuned values are kept

            switch (level)
            {
                case 1:
                    Write(mix, extraWaves: 0, extraEnemies: 0, health: 1f,
                        E("Enemy_JunkDrone", 3f),
                        E("Enemy_MildstromBrawler", 3f),
                        E("Enemy_ArasuckaSecurity", 3f),
                        E("Enemy_MinTacOfficer", 1.5f, fromRoom: 2, max: 1),
                        E("Enemy_Netstroller", 1f, fromRoom: 3, max: 1),
                        E("Enemy_Flatbread", 1.5f, fromRoom: 3, max: 2));
                    break;
                case 2:
                    Write(mix, extraWaves: 0, extraEnemies: 0, health: 1f,
                        E("Level2/Enemy_L2_RottenStray", 3f),
                        E("Level2/Enemy_L2_LordSwornAtArcher", 3f),
                        E("Level2/Enemy_L2_CrucibleNightShiftKnight", 2f, max: 2),
                        E("Level2/Enemy_L2_SpiritMailerSnail", 1.5f, fromRoom: 2, max: 1),
                        E("Level2/Enemy_L2_LeakyJar", 2f, fromRoom: 2, max: 2));
                    break;
                default:
                    Write(mix, extraWaves: 0, extraEnemies: 1, health: 1f,
                        E("Level3/Enemy_L3_Autocomplete", 3f),
                        E("Level3/Enemy_L3_SuggestionBot", 3f),
                        E("Level3/Enemy_L3_Firewall", 2f, max: 2),
                        E("Level3/Enemy_L3_ContentFarm", 1.5f, max: 2),
                        E("Level3/Enemy_L3_ForkBomb", 2.5f, max: 3));
                    break;
            }
            return mix;
        }

        private static EnemyMixData.Entry E(string prefab, float weight, int fromRoom = 1, int max = 0)
        {
            string path = $"{Prefabs}/{prefab}.prefab";
            var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (enemy == null)
                Debug.LogWarning($"[EnemyMixBuilder] Missing {path}; run Build Playable Scenes (it builds the enemies first).");
            return new EnemyMixData.Entry(enemy, weight, fromRoom, max);
        }

        private static void Write(EnemyMixData mix, int extraWaves, int extraEnemies, float health, params EnemyMixData.Entry[] entries)
        {
            var so = new SerializedObject(mix);
            SerializedProperty list = EditorAssetUtil.Prop(so, "entries");
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("enemy").objectReferenceValue = entries[i].Enemy;
                p.FindPropertyRelative("weight").floatValue = entries[i].Weight;
                p.FindPropertyRelative("fromCombatRoom").intValue = entries[i].FromCombatRoom;
                p.FindPropertyRelative("maxPerWave").intValue = entries[i].MaxPerWave;
            }
            EditorAssetUtil.Prop(so, "extraWaves").intValue = extraWaves;
            EditorAssetUtil.Prop(so, "extraEnemiesPerWave").intValue = extraEnemies;
            EditorAssetUtil.Prop(so, "healthMultiplier").floatValue = health;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mix);
        }
    }
}
