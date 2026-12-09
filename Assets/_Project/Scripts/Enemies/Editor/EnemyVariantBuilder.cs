using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Enemy Variants (Levels 2-3). The Elden Necklace and Core enemies are Prefab
    /// Variants of the Level 1 (Cyberjunk) prefabs: same AI script and hierarchy, with their own EnemyData
    /// (stats), colour, size and a few AI numbers overridden. Each variant's EnemyData starts as a copy of the
    /// base enemy's data with the changes below, so stat differences are all data, not code.
    ///
    ///   Role       Cyberjunk (base)     Elden Necklace (L2)           Core (L3)
    ///   rusher     Mild-strom Brawler   Rotten Stray                  Autocomplete
    ///   ranged     Arasucka Security    Lord-Sworn-At Archer          Suggestion Bot
    ///   tank       MinTac Officer       Crucible Night-Shift Knight   Firewall
    ///   summoner   Netstroller          Spirit Mailer Snail           Content Farm
    ///   exploder   Flatbread            Leaky Jar                     Fork Bomb
    ///   (minions)  Pop-up Ad            Spirit Letter                 Listicle         (melee)
    ///              Pop-up Banner        Spirit Postcard               Clickbait        (ranged)
    ///
    /// Outputs Prefabs/Enemies/Level2|Level3/ and Data/Enemies/Level2|Level3/. Safe to run again; the base
    /// prefabs are rebuilt first, then every variant is saved again on top of them (GUIDs kept).
    /// </summary>
    public static class EnemyVariantBuilder
    {
        public const string Level2Prefabs = EnemyAssetBuilder.PrefabFolder + "/Level2";
        public const string Level3Prefabs = EnemyAssetBuilder.PrefabFolder + "/Level3";
        public const string Level2Data = EnemyAssetBuilder.DataFolder + "/Level2";
        public const string Level3Data = EnemyAssetBuilder.DataFolder + "/Level3";

        // Elden Necklace: earthy and spectral colours on gray stone.
        private static readonly Color StrayColor = new Color(0.62f, 0.33f, 0.25f);
        private static readonly Color ArcherColor = new Color(0.93f, 0.87f, 0.68f);
        private static readonly Color KnightColor = new Color(0.78f, 0.55f, 0.25f);
        private static readonly Color KnightShieldColor = new Color(1f, 0.85f, 0.45f);
        private static readonly Color SnailColor = new Color(0.65f, 0.7f, 1f);
        private static readonly Color LetterColor = new Color(0.9f, 0.95f, 1f);
        private static readonly Color JarColor = new Color(0.75f, 0.8f, 0.3f);
        private static readonly Color ArrowColor = new Color(0.95f, 0.9f, 0.75f);

        // Core: dark, saturated colours that read on the pale floor.
        private static readonly Color AutocompleteColor = new Color(0.2f, 0.35f, 0.8f);
        private static readonly Color SuggestionColor = new Color(0.85f, 0.2f, 0.65f);
        private static readonly Color FirewallColor = new Color(0.9f, 0.3f, 0.15f);
        private static readonly Color FirewallShieldColor = new Color(0.55f, 0.08f, 0.05f);
        private static readonly Color ContentFarmColor = new Color(0.15f, 0.55f, 0.3f);
        private static readonly Color ListicleColor = new Color(0.1f, 0.4f, 0.42f);
        private static readonly Color ForkBombColor = new Color(0.32f, 0.15f, 0.42f);
        private static readonly Color SuggestionBulletColor = new Color(0.95f, 0.25f, 0.75f);

        [MenuItem("Tools/Playtest/Create Enemy Variants (Levels 2-3)")]
        private static void BuildMenu()
        {
            EnemyAssetBuilder.BuildAll();
            List<GameObject> l2 = BuildLevel2();
            List<GameObject> l3 = BuildLevel3();
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnemyVariantBuilder] Built {l2.Count} Elden Necklace and {l3.Count} Core enemy variants.");
        }

        private static GameObject Base(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyAssetBuilder.PrefabFolder}/{name}.prefab");

        private static EnemyData BaseData(string name) =>
            AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyAssetBuilder.DataFolder}/{name}.asset");

        // ---------- Level 2: Elden Necklace ----------

        /// <summary>Builds the Level 2 variants (needs the Level 1 prefabs) and returns the Level 2 enemy pool.</summary>
        public static List<GameObject> BuildLevel2()
        {
            Projectile arrow = EnemyAssetBuilder.BulletVariant("Projectile_Arrow", Level2Prefabs, ArrowColor, new Vector3(0.7f, 0.22f, 1f));
            GameObject letter = Variant("Enemy_PopupAd", Level2Prefabs, Level2Data, "Enemy_L2_SpiritLetter", LetterColor, 1f,
                new[] { F("displayName", "Spirit Letter"), F("maxHealth", 14f), F("moveSpeed", 3f), F("attackDamage", 8f) });
            GameObject postcard = Variant("Enemy_PopupBanner", Level2Prefabs, Level2Data, "Enemy_L2_SpiritPostcard", LetterColor, 1f,
                new[] { F("displayName", "Spirit Postcard"), F("maxHealth", 12f), F("attackDamage", 7f) },
                F("bulletPrefab", arrow), F("bulletSpeed", 10f));

            var pool = new List<GameObject>
            {
                Variant("Enemy_MildstromBrawler", Level2Prefabs, Level2Data, "Enemy_L2_RottenStray", StrayColor, 1.05f,
                    new[] { F("displayName", "Rotten Stray"), F("maxHealth", 50f), F("moveSpeed", 4f), F("attackDamage", 22f),
                            F("telegraphTime", 0.6f) },
                    F("lungeDistance", 6f), F("lungeSpeed", 17f)),
                Variant("Enemy_ArasuckaSecurity", Level2Prefabs, Level2Data, "Enemy_L2_LordSwornAtArcher", ArcherColor, 1f,
                    new[] { F("displayName", "Lord-Sworn-At Archer"), F("maxHealth", 38f), F("attackDamage", 15f), F("attackRange", 11f),
                            F("preferredDistance", 7.5f), F("telegraphTime", 0.75f) },
                    F("bulletPrefab", arrow), F("bulletSpeed", 12f)),
                Variant("Enemy_MinTacOfficer", Level2Prefabs, Level2Data, "Enemy_L2_CrucibleNightShiftKnight", KnightColor, 1.1f,
                    new[] { F("displayName", "Crucible Night-Shift Knight"), F("maxHealth", 130f), F("moveSpeed", 1.7f), F("attackDamage", 24f) },
                    F("frontDamageMultiplier", 0.05f), F("turnSpeed", 85f), F("bashDistance", 3.2f))
                    .WithShieldColor(KnightShieldColor),
                Variant("Enemy_Netstroller", Level2Prefabs, Level2Data, "Enemy_L2_SpiritMailerSnail", SnailColor, 1.15f,
                    new[] { F("displayName", "Spirit Mailer Snail"), F("maxHealth", 50f), F("moveSpeed", 1.2f), F("attackCooldown", 3.2f) },
                    F("minionPrefab", letter), F("rangedMinionPrefab", postcard), F("maxMinions", 5)),
                Variant("Enemy_Flatbread", Level2Prefabs, Level2Data, "Enemy_L2_LeakyJar", JarColor, 1f,
                    new[] { F("displayName", "Leaky Jar"), F("maxHealth", 26f), F("moveSpeed", 3.8f), F("attackDamage", 30f) }, // speed: the shipped value (#128 tried 4.4)
                    // Leaky: it goes off when broken too, at half strength.
                    F("blastRadius", 2.8f), F("explodeWhenKilled", true), F("killedBlastMultiplier", 0.5f)),
            };
            FillSummonerMinion(pool, postcard);
            return pool;
        }

        /// <summary>Gives the pool's summoner (an existing one too) its level's ranged minion.</summary>
        private static void FillSummonerMinion(List<GameObject> pool, GameObject rangedMinion)
        {
            foreach (GameObject enemy in pool)
                if (enemy != null && enemy.GetComponent<SummonerEnemy>() != null)
                    EnemyAssetBuilder.FillMinionIfEmpty(enemy, rangedMinion);
        }

        // ---------- Level 3: Core ----------

        /// <summary>Builds the Level 3 variants (needs the Level 1 prefabs) and returns the Level 3 enemy pool.</summary>
        public static List<GameObject> BuildLevel3()
        {
            Projectile suggestion = EnemyAssetBuilder.BulletVariant("Projectile_Suggestion", Level3Prefabs, SuggestionBulletColor, Vector3.one * 0.35f);
            GameObject listicle = Variant("Enemy_PopupAd", Level3Prefabs, Level3Data, "Enemy_L3_Listicle", ListicleColor, 1f,
                new[] { F("displayName", "Listicle"), F("maxHealth", 16f), F("moveSpeed", 3.8f), F("attackDamage", 9f) });
            GameObject clickbait = Variant("Enemy_PopupBanner", Level3Prefabs, Level3Data, "Enemy_L3_Clickbait", ListicleColor, 1f,
                new[] { F("displayName", "Clickbait"), F("maxHealth", 14f), F("attackDamage", 8f), F("attackCooldown", 1.9f) },
                F("bulletPrefab", suggestion), F("bulletSpeed", 9f));

            var pool = new List<GameObject>
            {
                Variant("Enemy_MildstromBrawler", Level3Prefabs, Level3Data, "Enemy_L3_Autocomplete", AutocompleteColor, 1f,
                    // It finishes your sentence: short wind-up, fast lunge.
                    new[] { F("displayName", "Autocomplete"), F("maxHealth", 60f), F("moveSpeed", 4.4f), F("attackDamage", 26f),
                            F("telegraphTime", 0.5f) },
                    F("lungeDistance", 6.5f), F("lungeSpeed", 19f)),
                Variant("Enemy_ArasuckaSecurity", Level3Prefabs, Level3Data, "Enemy_L3_SuggestionBot", SuggestionColor, 1f,
                    // Three suggestions at once.
                    new[] { F("displayName", "Suggestion Bot"), F("maxHealth", 45f), F("attackDamage", 14f), F("attackRange", 11f),
                            F("attackCooldown", 2.3f) },
                    F("bulletPrefab", suggestion), F("bulletSpeed", 10f), F("shotCount", 3), F("shotInterval", 0.12f)),
                Variant("Enemy_MinTacOfficer", Level3Prefabs, Level3Data, "Enemy_L3_Firewall", FirewallColor, 1.2f,
                    new[] { F("displayName", "Firewall"), F("maxHealth", 160f), F("moveSpeed", 1.5f), F("attackDamage", 28f) },
                    F("shieldArc", 150f), F("frontDamageMultiplier", 0.05f), F("turnSpeed", 90f))
                    .WithShieldColor(FirewallShieldColor),
                Variant("Enemy_Netstroller", Level3Prefabs, Level3Data, "Enemy_L3_ContentFarm", ContentFarmColor, 1.1f,
                    new[] { F("displayName", "Content Farm"), F("maxHealth", 60f), F("attackCooldown", 3f) },
                    F("minionPrefab", listicle), F("rangedMinionPrefab", clickbait), F("minionsPerSummon", 3), F("maxMinions", 6)),
                Variant("Enemy_Flatbread", Level3Prefabs, Level3Data, "Enemy_L3_ForkBomb", ForkBombColor, 0.95f,
                    new[] { F("displayName", "Fork Bomb"), F("maxHealth", 30f), F("moveSpeed", 5f), /* the shipped value (#128 tried 5.6) */ F("attackDamage", 34f),
                            F("telegraphTime", 0.7f) },
                    F("blastRadius", 2.6f)),
            };
            FillSummonerMinion(pool, clickbait);
            return pool;
        }

        // ---------- Building blocks ----------

        private static (string, object) F(string field, object value) => (field, value);

        /// <summary>
        /// Saves a Prefab Variant of the base enemy prefab: its own EnemyData (a copy of the base data with
        /// dataChanges), body colour and size, and aiFields set on the AI component.
        /// </summary>
        private static GameObject Variant(string baseName, string prefabFolder, string dataFolder, string variantName,
                                          Color color, float sizeScale, (string, object)[] dataChanges,
                                          params (string field, object value)[] aiFields)
        {
            GameObject basePrefab = Base(baseName);
            EnemyData baseData = BaseData(baseName);
            if (basePrefab == null || baseData == null)
                throw new System.InvalidOperationException($"Missing base enemy {baseName}; run Tools > Playtest > Create Enemy Assets first.");

            EnemyData data = CopyData(baseData, $"{dataFolder}/{variantName}.asset", dataChanges);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                instance.name = variantName;
                var ai = instance.GetComponent<EnemyBase>();
                var fields = new List<(string, object)> { ("data", data) };
                fields.AddRange(aiFields);
                EditorAssetUtil.Set(ai, fields.ToArray());
                EditorAssetUtil.Set(instance.GetComponent<Health>(), ("maxHealth", data.MaxHealth));

                Transform body = instance.transform.Find("Body");
                if (body != null && body.TryGetComponent(out SpriteRenderer sprite))
                {
                    sprite.color = color;
                    body.localScale *= sizeScale;
                }
                if (instance.TryGetComponent(out CircleCollider2D circle))
                    circle.radius *= sizeScale;
                if (instance.TryGetComponent(out Rigidbody2D rb))
                    rb.mass *= sizeScale;

                return EditorAssetUtil.SavePrefab(instance, $"{prefabFolder}/{variantName}.prefab");
            }
            catch
            {
                if (instance != null)
                    Object.DestroyImmediate(instance);
                throw;
            }
        }

        /// <summary>Recolours the tank shield of a saved variant (kept as an override on the variant).</summary>
        private static GameObject WithShieldColor(this GameObject variant, Color color)
        {
            string path = AssetDatabase.GetAssetPath(variant);
            if (!EditorAssetUtil.MayWrite(path))
                return variant; // existing variant: keep its (possibly tuned) shield colour
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Transform shield = contents.transform.Find("Shield");
                if (shield != null && shield.TryGetComponent(out SpriteRenderer sprite))
                    sprite.color = color;
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>A copy of the base EnemyData at path with the changes applied; an existing one is kept as it is (unless resetting).</summary>
        private static EnemyData CopyData(EnemyData baseData, string path, (string, object)[] changes)
        {
            var data = EditorAssetUtil.LoadOrCreate<EnemyData>(path);
            if (!EditorAssetUtil.MayWrite(data))
                return data; // existing data: keep its tuned values
            string keepName = data.name;
            EditorUtility.CopySerialized(baseData, data);
            data.name = keepName;
            EditorAssetUtil.Set(data, changes);
            return data;
        }
    }
}
