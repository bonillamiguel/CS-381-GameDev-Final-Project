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
    /// Default curve, per area roster (stretch #5, EnemyVariantBuilder):
    ///   Level 1: Junk Drone, Booster Gang Punk, Corpo Sec Drone from the first room; one MinTac Officer from room 2;
    ///            Pop-up Ads (up to 3) from room 2.
    ///   Level 2: Smudged Soldiers, up to 2 Night-Shift Knights and 2 Leaky Jars from the first room; one Spirit
    ///            Jellyfish from room 2.
    ///   Level 3: Hallucinations, Autocompletes, up to 2 Content Filters and 2 CAPTCHA Turrets from the first room;
    ///            one extra enemy per wave.
    /// A mix that still points at an enemy of the earlier rosters (EnemyVariantBuilder.Retired) is rewritten once.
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
            if (!EditorAssetUtil.MayWrite(mix) && !HasRetired(mix))
            {
                MigrateBalance(mix, level);
                return mix; // tuned values are kept
            }

            switch (level)
            {
                case 1:
                    Write(mix, extraWaves: 0, extraEnemies: 0, health: 1f,
                        E("Enemy_JunkDrone", 3f),
                        E("Level1/Enemy_L1_BoosterGangPunk", 3f),
                        E("Level1/Enemy_L1_CorpoSecDrone", 3f),
                        E("Enemy_MinTacOfficer", 1.5f, fromRoom: 2, max: 1),
                        E("Enemy_PopupAd", 2f, fromRoom: 2, max: 3));
                    break;
                case 2:
                    Write(mix, extraWaves: 0, extraEnemies: 0, health: 1f,
                        E("Level2/Enemy_L2_SmudgedSoldier", 3.5f),
                        E("Level2/Enemy_L2_NightShiftKnight", 2f, max: 2),
                        E("Level2/Enemy_L2_LeakyJar", 2f, max: 2),
                        E("Level2/Enemy_L2_SpiritJellyfish", 1.5f, fromRoom: 2, max: 1));
                    break;
                default:
                    Write(mix, extraWaves: 0, extraEnemies: 1, health: 1f,
                        E("Level3/Enemy_L3_Hallucination", 3f),
                        E("Level3/Enemy_L3_AutocompleteShooter", 3f),
                        E("Level3/Enemy_L3_ContentFilter", 2f, max: 2),
                        E("Level3/Enemy_L3_CaptchaTurret", 1.5f, max: 2));
                    break;
            }
            MigrateBalance(mix, level);
            return mix;
        }

        /// <summary>
        /// S12 fix 3: later levels have fewer, more dangerous enemies (docs/difficulty.md, S12). Fields that still hold the
        /// pre-S12 values are moved once (balanceVersion), so Inspector tuning is kept. Level 1 is unchanged.
        /// 2 (S13): the Core's enemies hit x2.0 (was x1.75): standing still there must hurt more than in Elden Necklace.
        /// </summary>
        public const int BalanceVersion = 2;
        private const float CoreDamageS12 = 1.75f, CoreDamage = 2f;

        private static readonly (int level, int maxWaves, float count, float health, float damage, int extraEnemiesBefore, int extraEnemies)[] Balance =
        {
            (2, 2, 0.75f, 1.35f, 1.5f, 0, 0),
            (3, 2, 0.7f, 1.5f, CoreDamageS12, 1, 0), // version 1; version 2 then moves the damage to CoreDamage
        };

        public static void MigrateBalance(EnemyMixData mix, int level)
        {
            var so = new SerializedObject(mix);
            SerializedProperty version = EditorAssetUtil.Prop(so, "balanceVersion");
            if (version.intValue >= BalanceVersion)
                return;
            if (version.intValue < 1)
                foreach (var b in Balance)
                    if (b.level == level)
                        EditorAssetUtil.Migrate(mix,
                            ("maxRoomWaves", 0, b.maxWaves),
                            ("enemyCountMultiplier", 1f, b.count),
                            ("healthMultiplier", 1f, b.health),
                            ("damageMultiplier", 1f, b.damage),
                            ("extraEnemiesPerWave", b.extraEnemiesBefore, b.extraEnemies));
            if (version.intValue < 2 && level == 3)
                EditorAssetUtil.Migrate(mix, ("damageMultiplier", CoreDamageS12, CoreDamage));
            so.Update();
            EditorAssetUtil.Prop(so, "balanceVersion").intValue = BalanceVersion;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mix);
        }


        /// <summary>The mix still points at an enemy of the earlier rosters.</summary>
        private static bool HasRetired(EnemyMixData mix)
        {
            var so = new SerializedObject(mix);
            SerializedProperty list = EditorAssetUtil.Prop(so, "entries");
            for (int i = 0; i < list.arraySize; i++)
                if (EnemyVariantBuilder.IsRetired(list.GetArrayElementAtIndex(i).FindPropertyRelative("enemy").objectReferenceValue))
                    return true;
            return false;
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
