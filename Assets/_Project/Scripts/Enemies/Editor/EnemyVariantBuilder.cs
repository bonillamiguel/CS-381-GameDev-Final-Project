using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Enemy Variants (Levels 1-3). Each area has its own enemies (stretch #5), all Prefab
    /// Variants of the Cyberjunk base prefabs (same AI scripts: no new behaviour classes, only the options below), with
    /// their own EnemyData (a copy of the base data with the changes below), a few AI numbers, and their own Kenney
    /// sprite tinted for the area (ArtApplier, docs/art.md).
    ///
    ///   Area             Enemy                         Built from (role)            What's different
    ///   Cyberjunk 2177   Junk Drone                    (base, melee)                kept
    ///                    MinTac Officer                (base, tank)                 kept
    ///                    Pop-up Ad                     (base, melee minion)         kept, now also spawned on its own
    ///                    Booster Gang Punk             Mild-strom Brawler (rusher)  new (the Brawler's numbers)
    ///                    Corpo Sec Drone               Arasucka Security (ranged)   new: keeps further back
    ///   Elden Necklace   Smudged Soldier               MinTac Officer (tank)        shield rusher: fast, long bash
    ///                    Crucible Night-Shift Knight   MinTac Officer (tank)        delayed swing (TankEnemy option)
    ///                    Leaky Jar                     Flatbread (exploder)         kept
    ///                    Spirit Jellyfish              Netstroller (summoner)       Spirit Letter + Spirit Postcard
    ///   The Core         Autocomplete                  Arasucka Security (ranged)   aims where you're about to be
    ///                    Content Filter                MinTac Officer (tank)        blocks every shot from the front
    ///                    Hallucination                 Booster Gang Punk (L1)       flickers (HallucinationFlicker)
    ///                    CAPTCHA Turret                Arasucka Security (ranged)   doesn't move, 3-shot bursts
    ///
    /// The earlier rosters (Rotten Stray, Archer, Snail, Firewall, Suggestion Bot, ...) are no longer built or used; their
    /// prefabs stay on disk (Retired). Floors and enemy mixes that still point at them are switched to these rosters once.
    /// Outputs Prefabs/Enemies/Level1|Level2|Level3/ and Data/Enemies/Level1|Level2|Level3/. Create-only like every builder.
    /// </summary>
    public static class EnemyVariantBuilder
    {
        public const string Level1Prefabs = EnemyAssetBuilder.PrefabFolder + "/Level1";
        public const string Level2Prefabs = EnemyAssetBuilder.PrefabFolder + "/Level2";
        public const string Level3Prefabs = EnemyAssetBuilder.PrefabFolder + "/Level3";
        public const string Level1Data = EnemyAssetBuilder.DataFolder + "/Level1";
        public const string Level2Data = EnemyAssetBuilder.DataFolder + "/Level2";
        public const string Level3Data = EnemyAssetBuilder.DataFolder + "/Level3";

        /// <summary>Enemies of the earlier rosters: a floor pool or enemy mix holding one of them gets the new roster.</summary>
        public static readonly HashSet<string> Retired = new HashSet<string>
        {
            "Enemy_MildstromBrawler", "Enemy_ArasuckaSecurity", "Enemy_Netstroller", "Enemy_Flatbread",
            "Enemy_L2_RottenStray", "Enemy_L2_LordSwornAtArcher", "Enemy_L2_CrucibleNightShiftKnight", "Enemy_L2_SpiritMailerSnail",
            "Enemy_L3_Autocomplete", "Enemy_L3_SuggestionBot", "Enemy_L3_Firewall", "Enemy_L3_ContentFarm", "Enemy_L3_ForkBomb",
        };

        /// <summary>True if the prefab (or its elite, Elite_&lt;name&gt;) is from an earlier roster.</summary>
        public static bool IsRetired(Object prefab) =>
            prefab != null && (Retired.Contains(prefab.name) ||
                               (prefab.name.StartsWith("Elite_") && Retired.Contains(prefab.name.Substring(6))));

        // Cyberjunk 2177: neon pinks and magentas (the sprite tint comes from the art library).
        private static readonly Color PunkColor = new Color(1f, 0.35f, 0.55f);
        private static readonly Color SecDroneColor = new Color(0.95f, 0.45f, 0.85f);

        // Elden Necklace: earthy and spectral colours on gray stone.
        private static readonly Color SoldierColor = new Color(0.6f, 0.55f, 0.45f);
        private static readonly Color SoldierShieldColor = new Color(0.8f, 0.75f, 0.6f);
        private static readonly Color KnightColor = new Color(0.78f, 0.55f, 0.25f);
        private static readonly Color KnightShieldColor = new Color(1f, 0.85f, 0.45f);
        private static readonly Color JellyfishColor = new Color(0.65f, 0.75f, 1f);
        private static readonly Color LetterColor = new Color(0.9f, 0.95f, 1f);
        private static readonly Color JarColor = new Color(0.75f, 0.8f, 0.3f);
        private static readonly Color ArrowColor = new Color(0.95f, 0.9f, 0.75f);

        // Core: dark, saturated colours that read on the pale floor.
        private static readonly Color AutocompleteColor = new Color(0.2f, 0.35f, 0.8f);
        private static readonly Color FilterColor = new Color(0.9f, 0.3f, 0.15f);
        private static readonly Color FilterShieldColor = new Color(0.55f, 0.08f, 0.05f);
        private static readonly Color HallucinationColor = new Color(0.55f, 0.3f, 0.75f);
        private static readonly Color CaptchaColor = new Color(0.3f, 0.6f, 0.55f);
        private static readonly Color SuggestionBulletColor = new Color(0.95f, 0.25f, 0.75f);

        [MenuItem("Tools/Playtest/Create Enemy Variants (Levels 1-3)")]
        private static void BuildMenu()
        {
            List<GameObject> bases = EnemyAssetBuilder.BuildAll();
            List<GameObject> l1 = BuildLevel1(bases);
            List<GameObject> l2 = BuildLevel2();
            List<GameObject> l3 = BuildLevel3();
            AssetDatabase.SaveAssets();
            Debug.Log($"[EnemyVariantBuilder] Built the rosters: {l1.Count} Cyberjunk, {l2.Count} Elden Necklace, {l3.Count} Core enemies.");
        }

        private static GameObject Base(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyAssetBuilder.PrefabFolder}/{name}.prefab");

        private static EnemyData BaseData(string name) =>
            AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyAssetBuilder.DataFolder}/{name}.asset");

        // ---------- Level 1: Cyberjunk 2177 ----------

        /// <summary>The Level 1 roster (needs the base prefabs from EnemyAssetBuilder.BuildAll, passed in).</summary>
        public static List<GameObject> BuildLevel1(List<GameObject> bases)
        {
            GameObject Find(string name) => bases.Find(b => b != null && b.name == name) ?? Base(name);
            return new List<GameObject>
            {
                Find("Enemy_JunkDrone"),
                Variant("Enemy_MildstromBrawler", Level1Prefabs, Level1Data, "Enemy_L1_BoosterGangPunk", PunkColor, 1f,
                    // The Brawler's numbers: a like-for-like swap, so Level 1 doesn't get harder.
                    // S14: hits softer and lunges less often (S14Retune).
                    new[] { F("displayName", "Booster Gang Punk"), F("attackDamage", 9f), F("contactDamage", 1.5f), F("attackCooldown", 2.4f) }),
                Variant("Enemy_ArasuckaSecurity", Level1Prefabs, Level1Data, "Enemy_L1_CorpoSecDrone", SecDroneColor, 0.9f,
                    new[] { F("displayName", "Corpo Sec Drone"), F("preferredDistance", 7f), F("attackDamage", 8f) }),
                Find("Enemy_MinTacOfficer"),
                Base("Enemy_PopupAd"),
            };
        }

        // ---------- Level 2: Elden Necklace ----------

        /// <summary>
        /// S13 (S12 smoke): the Elden Necklace damage spike was the Smudged Soldier leaning on a player who stands still:
        /// a fast shield rusher that kept the slow MinTac Officer's contact damage (8, x1.5 in Elden Necklace = 12 every
        /// 0.8 s, 132 of the 177 damage in 8 s, without one bash). Its threat is the telegraphed bash; touching it barely
        /// hurts.
        /// </summary>
        private const float SoldierContactDamage = 2f, SoldierContactDamageBefore = 8f; // S14: 3 -> 2 (S14Retune)

        /// <summary>
        /// S13: moves the shipped Smudged Soldier's contact damage once (only while it still holds the old value), and its
        /// elite's (made as a copy x EliteVariantBuilder.DamageMultiplier, so it doesn't follow by itself).
        /// </summary>
        public static void MigrateBalance()
        {
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<EnemyData>($"{Level2Data}/Enemy_L2_SmudgedSoldier.asset"),
                ("contactDamage", SoldierContactDamageBefore, SoldierContactDamage));
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<EnemyData>($"{EliteVariantBuilder.DataFolder}/Elite_Enemy_L2_SmudgedSoldier.asset"),
                ("contactDamage", SoldierContactDamageBefore * EliteVariantBuilder.DamageMultiplier,
                    SoldierContactDamage * EliteVariantBuilder.DamageMultiplier));
            foreach ((string asset, (string field, float before, float now)[] changes) in S14Retune)
            {
                EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyAssetBuilder.DataFolder}/{asset}.asset"),
                    changes.Select(c => (c.field, (object)c.before, (object)c.now)).ToArray());
                // The elite is a copy made once (damage x EliteVariantBuilder.DamageMultiplier), so it's moved too.
                string elite = $"{EliteVariantBuilder.DataFolder}/Elite_{System.IO.Path.GetFileName(asset)}.asset";
                EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<EnemyData>(elite),
                    changes.Select(c => c.field == "attackCooldown"
                        ? (c.field, (object)c.before, (object)c.now)
                        : (c.field, (object)(c.before * EliteVariantBuilder.DamageMultiplier), (object)(c.now * EliteVariantBuilder.DamageMultiplier))).ToArray());
            }
        }

        /// <summary>
        /// S14 (S13 smoke): each level's first-wave enemies, retuned one by one so that standing still against a level's
        /// reference first wave kills a mid build (its max HP then, no Heat) in 8+ s in Cyberjunk, ~6 s in Elden Necklace
        /// and ~5 s in the Core, with no enemy dealing over 1.5x its level's median (docs/difficulty.md, S14). Touches are
        /// chip damage now; the telegraphed attack is the threat. Damage is before the level's mix multiplier (x1 / x1.5 /
        /// x2). Each field moves once, only while it holds its value before S14; the builders above create the new values.
        /// </summary>
        private static readonly (string asset, (string field, float before, float now)[] changes)[] S14Retune =
        {
            ("Enemy_JunkDrone", new[] { ("attackDamage", 15f, 10f), ("contactDamage", 8f, 2f), ("attackCooldown", 1.6f, 2f) }),
            ("Level1/Enemy_L1_BoosterGangPunk", new[] { ("attackDamage", 18f, 9f), ("contactDamage", 6f, 1.5f), ("attackCooldown", 1.8f, 2.4f) }),
            ("Level1/Enemy_L1_CorpoSecDrone", new[] { ("attackDamage", 12f, 8f) }),
            ("Level2/Enemy_L2_SmudgedSoldier", new[] { ("attackDamage", 20f, 11f), ("contactDamage", 3f, SoldierContactDamage) }),
            ("Level2/Enemy_L2_NightShiftKnight", new[] { ("attackDamage", 24f, 20f), ("contactDamage", 8f, 3f) }),
            ("Level2/Enemy_L2_LeakyJar", new[] { ("attackDamage", 30f, 34f) }),
            ("Level3/Enemy_L3_Hallucination", new[] { ("attackDamage", 26f, 14f), ("contactDamage", 6f, 2f), ("attackCooldown", 1.8f, 2.2f) }),
            ("Level3/Enemy_L3_AutocompleteShooter", new[] { ("attackDamage", 14f, 15f) }),
            ("Level3/Enemy_L3_ContentFilter", new[] { ("attackDamage", 28f, 22f), ("contactDamage", 8f, 3f), ("attackCooldown", 2.2f, 2.6f) }),
            ("Level3/Enemy_L3_CaptchaTurret", new[] { ("attackDamage", 12f, 13f) }),
        };

        /// <summary>The Level 2 roster (needs the Level 1 base prefabs).</summary>
        public static List<GameObject> BuildLevel2()
        {
            MigrateBalance();
            Projectile arrow = EnemyAssetBuilder.BulletVariant("Projectile_Arrow", Level2Prefabs, ArrowColor, new Vector3(0.7f, 0.22f, 1f));
            GameObject letter = Variant("Enemy_PopupAd", Level2Prefabs, Level2Data, "Enemy_L2_SpiritLetter", LetterColor, 1f,
                new[] { F("displayName", "Spirit Letter"), F("maxHealth", 14f), F("moveSpeed", 3f), F("attackDamage", 8f) });
            GameObject postcard = Variant("Enemy_PopupBanner", Level2Prefabs, Level2Data, "Enemy_L2_SpiritPostcard", LetterColor, 1f,
                new[] { F("displayName", "Spirit Postcard"), F("maxHealth", 12f), F("attackDamage", 7f) },
                F("bulletPrefab", arrow), F("bulletSpeed", 10f));

            var pool = new List<GameObject>
            {
                Variant("Enemy_MinTacOfficer", Level2Prefabs, Level2Data, "Enemy_L2_SmudgedSoldier", SoldierColor, 0.9f,
                    // A shield rusher: turns fast and charges far behind a narrower shield that breaks sooner.
                    new[] { F("displayName", "Smudged Soldier"), F("maxHealth", 55f), F("moveSpeed", 3.4f), F("attackDamage", 11f),
                            F("attackRange", 5f), F("telegraphTime", 0.6f), F("attackCooldown", 1.6f),
                            F("contactDamage", SoldierContactDamage) },
                    F("shieldArc", 100f), F("frontDamageMultiplier", 0.15f), F("shieldHealthFraction", 2f), F("turnSpeed", 220f),
                    F("bashDistance", 5f), F("bashSpeed", 16f), F("bashAimTolerance", 25f))
                    .WithShieldColor(SoldierShieldColor),
                Variant("Enemy_MinTacOfficer", Level2Prefabs, Level2Data, "Enemy_L2_NightShiftKnight", KnightColor, 1.1f,
                    // The delayed swing: the red area fills, then it waits before it swings.
                    new[] { F("displayName", "Crucible Night-Shift Knight"), F("maxHealth", 130f), F("moveSpeed", 1.7f),
                            F("attackDamage", 20f), F("attackRange", 2.6f), F("contactDamage", 3f) },
                    F("frontDamageMultiplier", 0.05f), F("turnSpeed", 85f),
                    F("swingInsteadOfBash", true), F("swingRadius", 1.9f), F("swingDelay", 0.55f))
                    .WithShieldColor(KnightShieldColor),
                Variant("Enemy_Flatbread", Level2Prefabs, Level2Data, "Enemy_L2_LeakyJar", JarColor, 1f,
                    new[] { F("displayName", "Leaky Jar"), F("maxHealth", 26f), F("moveSpeed", 3.8f), F("attackDamage", 34f) }, // speed: the shipped value (#128 tried 4.4)
                    // Leaky: it goes off when broken too, at half strength.
                    F("blastRadius", 2.8f), F("explodeWhenKilled", true), F("killedBlastMultiplier", 0.5f)),
                Variant("Enemy_Netstroller", Level2Prefabs, Level2Data, "Enemy_L2_SpiritJellyfish", JellyfishColor, 1.1f,
                    new[] { F("displayName", "Spirit Jellyfish"), F("maxHealth", 50f), F("moveSpeed", 1.5f), F("attackCooldown", 3.2f) },
                    F("minionPrefab", letter), F("rangedMinionPrefab", postcard), F("maxMinions", 5)),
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

        /// <summary>The Level 3 roster (needs the Level 1 prefabs, including the Booster Gang Punk).</summary>
        public static List<GameObject> BuildLevel3()
        {
            Projectile suggestion = EnemyAssetBuilder.BulletVariant("Projectile_Suggestion", Level3Prefabs, SuggestionBulletColor, Vector3.one * 0.35f);
            return new List<GameObject>
            {
                Variant("Enemy_ArasuckaSecurity", Level3Prefabs, Level3Data, "Enemy_L3_AutocompleteShooter", AutocompleteColor, 1f,
                    // It finishes your sentence: aims where you're about to be, then a second shot completes it.
                    new[] { F("displayName", "Autocomplete"), F("maxHealth", 45f), F("attackDamage", 15f), F("attackRange", 11f),
                            F("attackCooldown", 2.1f), F("telegraphTime", 0.8f) },
                    F("bulletPrefab", suggestion), F("bulletSpeed", 11f), F("leadFraction", 1f), F("shotCount", 2), F("shotInterval", 0.15f)),
                Variant("Enemy_MinTacOfficer", Level3Prefabs, Level3Data, "Enemy_L3_ContentFilter", FilterColor, 1.2f,
                    // Blocks every shot from the front, and the shield doesn't break: get round it.
                    new[] { F("displayName", "Content Filter"), F("maxHealth", 150f), F("moveSpeed", 1.5f), F("attackDamage", 22f),
                            F("contactDamage", 3f), F("attackCooldown", 2.6f) },
                    F("shieldArc", 150f), F("frontDamageMultiplier", 0f), F("frontKnockbackMultiplier", 0f),
                    F("shieldHealthFraction", 0f), F("turnSpeed", 75f))
                    .WithShieldColor(FilterShieldColor),
                Variant("Level1/Enemy_L1_BoosterGangPunk", Level3Prefabs, Level3Data, "Enemy_L3_Hallucination", HallucinationColor, 1f,
                    // A flickering copy of a Cyberjunk punk with the Core's numbers.
                    new[] { F("displayName", "Hallucination"), F("maxHealth", 60f), F("moveSpeed", 4.4f), F("attackDamage", 14f),
                            F("telegraphTime", 0.55f), F("contactDamage", 2f), F("attackCooldown", 2.2f) },
                    F("lungeDistance", 6.5f), F("lungeSpeed", 19f))
                    .Customize(go =>
                    {
                        if (go.GetComponent<HallucinationFlicker>() == null)
                            go.AddComponent<HallucinationFlicker>();
                    }),
                Variant("Enemy_ArasuckaSecurity", Level3Prefabs, Level3Data, "Enemy_L3_CaptchaTurret", CaptchaColor, 1.1f,
                    // Prove you're human: it doesn't move, it shoots three at a time.
                    new[] { F("displayName", "CAPTCHA Turret"), F("maxHealth", 70f), F("moveSpeed", 0f), F("attackDamage", 13f),
                            F("attackRange", 13f), F("attackCooldown", 1.8f), F("preferredDistance", 0f) },
                    F("bulletPrefab", suggestion), F("bulletSpeed", 9f), F("shotCount", 3), F("shotInterval", 0.1f))
                    .Customize(go =>
                    {
                        if (go.TryGetComponent(out Rigidbody2D rb))
                            rb.constraints = RigidbodyConstraints2D.FreezeAll; // a turret: pushes and knockback don't move it
                    }),
            };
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

        /// <summary>Edits a saved variant once (when it's created, or when resetting), e.g. to add a component.</summary>
        private static GameObject Customize(this GameObject variant, System.Action<GameObject> edit)
        {
            string path = AssetDatabase.GetAssetPath(variant);
            if (!EditorAssetUtil.MayWrite(path))
                return variant; // existing variant: keep it as it is
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(contents);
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
