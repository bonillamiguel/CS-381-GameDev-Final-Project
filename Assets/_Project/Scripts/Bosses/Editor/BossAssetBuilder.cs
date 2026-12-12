using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Enemies.EditorTools;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Bosses.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Boss Assets. Builds the bosses, in Data/Enemies and Prefabs/Enemies. Safe to run again: only missing assets are created
    /// (existing ones keep their tuned values; Tools > Playtest > Reset Assets to Defaults overwrites them).
    ///   Level 1: "Adam Smashed" (big gold square with a health bar) and its turret.
    ///   Level 2: "Godrick the Glued" (big olive circle with mismatched glued-on limbs), its necklace bullets and fire.
    ///   Level 3: "ASSIST" (big near-black diamond with a cyan eye), its bullets and partition walls.
    /// </summary>
    public static class BossAssetBuilder
    {
        public static readonly Color AdamColor = new Color(1f, 0.8f, 0.2f);
        public static readonly Color TurretColor = new Color(0.85f, 0.45f, 0.1f);
        private const float BossSize = 2.4f;

        public static readonly Color GodrickColor = new Color(0.62f, 0.6f, 0.36f);
        private static readonly Color[] GodrickLimbColors =
        {
            new Color(0.85f, 0.7f, 0.55f), new Color(0.5f, 0.42f, 0.35f), new Color(0.75f, 0.65f, 0.4f), new Color(0.6f, 0.5f, 0.45f),
        };
        public static readonly Color NecklaceColor = new Color(1f, 0.85f, 0.3f);
        public static readonly Color NecklaceBulletColor = new Color(1f, 0.9f, 0.45f);
        public static readonly Color FireColor = new Color(1f, 0.5f, 0.1f);
        private const float GodrickSize = 2.8f;

        public static readonly Color AssistColor = new Color(0.08f, 0.1f, 0.14f);
        public static readonly Color AssistEyeColor = new Color(0.3f, 0.9f, 1f);
        public static readonly Color AssistPhase2Tint = new Color(0.45f, 0.08f, 0.12f);
        public static readonly Color AssistBulletColor = new Color(0.3f, 0.85f, 1f);
        public static readonly Color CopiedBulletColor = new Color(1f, 0.95f, 0.6f); // like the player's Debugger bullets
        public static readonly Color PartitionColor = new Color(0.25f, 0.55f, 0.95f, 0.95f);
        private const float AssistSize = 2.6f;
        public const string VitalsPath = "Assets/_Project/Data/Bosses/Vitals_Assist.asset";
        // S12: 2:45. A skilled mid build kills ASSIST in about 1:45 (docs/difficulty.md), so the timer is a real threat
        // for a weaker build or a slower player, and for everyone with all Heat on.
        private const float VitalsSeconds = 165f;

        // S12 fix 1: boss HP for a typical run's upgrades with no Heat (docs/difficulty.md, S12): Adam ~45-60 s,
        // Godrick ~60-75 s, ASSIST ~90-120 s (ASSIST's HP also scales with the player's build, S12 fix 2).
        // Existing assets still holding the old values are moved once (MigrateBalance).
        // S13: tuned for an average player (the balance sim's mid build at 70% uptime): Adam 2600 -> 2200, Godrick 5400 ->
        // 4400; ASSIST's base 5600 -> 1500, its HP now growing faster with the build (AssistBoss.ScaleFor), so a low build
        // beats it with 20+ s of vitals left and a mid one with ~45 s.
        // S14: Godrick 4400 -> 3800 (S13 smoke: a low build needed 181 s; mid ~62 s now, still in 60-75).
        private const float AdamHealth = 2200f, AdamHealthBefore = 650f, AdamHealthS12 = 2600f;
        private const float GodrickHealth = 3800f, GodrickHealthBefore = 950f, GodrickHealthS12 = 5400f, GodrickHealthS13 = 4400f;
        private const float AssistHealth = 1500f, AssistHealthBefore = 1100f, AssistHealthS12 = 5600f;
        private const float VitalsSecondsBefore = 180f;
        // S19 item 2 (the S18 playtest: no boss landed a hit; standing still 8 s, Godrick dealt 52 and ASSIST 42 against
        // their level's reference waves of 140 and 201): each boss must be the most dangerous thing on its floor. Mostly
        // patterns (GodrickBoss, AssistBoss, AdamSmashedBoss: S19), and their hits brought level with the level's own
        // enemies (L2's are x1.5, L3's x2 by the enemy mix): Godrick 14 -> 20, ASSIST 13 -> 22 per hit. HP unchanged,
        // so the time-to-kill targets hold.
        // S20: Godrick 20 -> 23: S19 smoke had his phase 1 at 1.15x the level's reference wave (8 hits of 20); ~1.3x now.
        private const float GodrickDamage = 23f, GodrickDamageS18 = 14f, GodrickDamageS19 = 20f;
        private const float AssistDamage = 22f, AssistDamageS18 = 13f;

        [MenuItem("Tools/Playtest/Create Boss Assets")]
        private static void BuildMenu()
        {
            GameObject adam = BuildAdamSmashed();
            GameObject godrick = BuildGodrick();
            GameObject assist = BuildAssist();
            Debug.Log($"[BossAssetBuilder] Built {AssetDatabase.GetAssetPath(adam)}, {AssetDatabase.GetAssetPath(godrick)} " +
                      $"and {AssetDatabase.GetAssetPath(assist)}.", assist);
        }

        /// <summary>Fields every BossBase boss needs from the builder.</summary>
        private static (string, object)[] BossBaseFields() => new (string, object)[]
        {
            ("effectSprite", PlaceholderSprites.Get(PlaceholderShape.Circle)),
            ("effectSortingOrder", SortingOrders.Effects),
            ("spawnDelay", 1.2f),
        };

        // ---------- Level 2: Godrick the Glued (#30) ----------

        /// <summary>
        /// S12 fix 1: one-time move of the shipped boss assets to the new HP and vitals time (only fields still holding
        /// the old shipped values; Inspector tuning since is kept). S13: from the S11 or the S12 values.
        /// </summary>
        public static void MigrateBalance()
        {
            foreach (float before in new[] { AdamHealthBefore, AdamHealthS12 })
                EditorAssetUtil.Migrate(BossData("Enemy_AdamSmashed"), ("maxHealth", before, AdamHealth));
            foreach (float before in new[] { GodrickHealthBefore, GodrickHealthS12, GodrickHealthS13 })
                EditorAssetUtil.Migrate(BossData("Enemy_GodrickTheGlued"), ("maxHealth", before, GodrickHealth));
            foreach (float before in new[] { AssistHealthBefore, AssistHealthS12 })
                EditorAssetUtil.Migrate(BossData("Enemy_Assist"), ("maxHealth", before, AssistHealth));
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<VitalsTimerData>(VitalsPath),
                ("durationSeconds", VitalsSecondsBefore, VitalsSeconds));
            // S19 item 2: the bosses' hits and the pattern numbers the prefabs already hold (new fields need nothing).
            foreach (float before in new[] { GodrickDamageS18, GodrickDamageS19 })
                EditorAssetUtil.Migrate(BossData("Enemy_GodrickTheGlued"), ("attackDamage", before, GodrickDamage));
            EditorAssetUtil.Migrate(BossData("Enemy_Assist"), ("attackDamage", AssistDamageS18, AssistDamage));
            EditorAssetUtil.Migrate(BossPrefab<GodrickBoss>("Boss_GodrickTheGlued"),
                ("necklaceDuration", 7f, 9f), ("necklaceFireInterval", 2f, 1.6f), ("necklaceDamageMultiplier", 0.7f, 1f),
                ("fireDamageMultiplier", 0.35f, 0.5f));
            EditorAssetUtil.Migrate(BossPrefab<AssistBoss>("Boss_Assist"), ("volleyInterval", 0.12f, 0.32f));
        }

        /// <summary>S19: a boss prefab's component (its fields are migrated like data: only while they hold the old value).</summary>
        private static T BossPrefab<T>(string prefab) where T : Component =>
            AssetDatabase.LoadAssetAtPath<T>($"{EnemyAssetBuilder.PrefabFolder}/{prefab}.prefab");

        private static EnemyData BossData(string file) =>
            AssetDatabase.LoadAssetAtPath<EnemyData>($"{EnemyAssetBuilder.DataFolder}/{file}.asset");

        public static GameObject BuildGodrick()
        {
            MigrateBalance();
            string folder = EnemyAssetBuilder.PrefabFolder;
            Projectile necklaceBullet = EnemyAssetBuilder.BulletVariant("Projectile_Necklace", folder, NecklaceBulletColor, Vector3.one * 0.4f);
            Projectile fire = EnemyAssetBuilder.BulletVariant("Projectile_Fire", folder, FireColor, Vector3.one * 0.5f);

            EnemyData data = EnemyAssetBuilder.Data("Enemy_GodrickTheGlued",
                ("displayName", "Godrick the Glued"),
                ("role", EnemyRole.Boss),
                ("maxHealth", GodrickHealth),
                ("moveSpeed", 1.9f),
                ("knockbackResistance", 1f),
                ("contactDamage", 14f),
                ("attackDamage", GodrickDamage),
                ("attackRange", 30f),
                ("attackCooldown", 0.8f), // was 1.0: fewer attacks than Adam Smashed (docs/difficulty.md, #35)
                ("telegraphTime", 0.9f),
                ("preferredDistance", 3.5f));

            var fields = new System.Collections.Generic.List<(string, object)>(BossBaseFields())
            {
                ("necklaceBullet", necklaceBullet),
                ("necklaceSprite", PlaceholderSprites.Get(PlaceholderShape.Ring)),
                ("necklaceColor", NecklaceColor),
                ("necklaceSortingOrder", SortingOrders.Enemies + 1),
                ("fireProjectile", fire),
                ("keepDistance", 3.5f),
            };
            return EnemyAssetBuilder.EnemyPrefab<GodrickBoss>("Boss_GodrickTheGlued", data, PlaceholderShape.Circle,
                GodrickColor, GodrickSize, root =>
                {
                    AddGluedLimbs(root);
                    AddHealthBar(root, GodrickSize);
                }, fields.ToArray());
        }

        // ---------- Level 3: ASSIST (#31) ----------

        public static GameObject BuildAssist()
        {
            MigrateBalance();
            string folder = EnemyAssetBuilder.PrefabFolder;
            Projectile bullet = EnemyAssetBuilder.BulletVariant("Projectile_Assist", folder, AssistBulletColor, Vector3.one * 0.38f);
            Projectile copiedBullet = EnemyAssetBuilder.BulletVariant("Projectile_AssistCopied", folder, CopiedBulletColor, new Vector3(0.55f, 0.3f, 1f));

            EnemyData data = EnemyAssetBuilder.Data("Enemy_Assist",
                ("displayName", "ASSIST"),
                ("role", EnemyRole.Boss),
                ("maxHealth", AssistHealth), // the base: scaled by the player's build when the fight starts (S12 fix 2)
                ("moveSpeed", 2f),
                ("knockbackResistance", 1f),
                ("contactDamage", 12f),
                ("attackDamage", AssistDamage),
                ("attackRange", 30f),
                ("attackCooldown", 0.85f), // was 1.1: fewer attacks than Adam Smashed (docs/difficulty.md, #35)
                ("telegraphTime", 0.9f),
                ("preferredDistance", 6f));

            var fields = new System.Collections.Generic.List<(string, object)>(BossBaseFields())
            {
                ("bulletPrefab", bullet),
                ("copiedBulletPrefab", copiedBullet),
                ("wallSprite", PlaceholderSprites.Get(PlaceholderShape.Square)),
                ("wallColor", PartitionColor),
                ("wallSortingOrder", SortingOrders.Walls),
                ("phase2Tint", AssistPhase2Tint),
                ("keepDistance", 6f),
            };
            return EnemyAssetBuilder.EnemyPrefab<AssistBoss>("Boss_Assist", data, PlaceholderShape.Diamond,
                AssistColor, AssistSize, root =>
                {
                    GameObject eye = EditorAssetUtil.Child(root.transform, "Eye");
                    eye.transform.localScale = Vector3.one * 0.7f;
                    var sprite = eye.AddComponent<SpriteRenderer>();
                    sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Circle);
                    sprite.color = AssistEyeColor;
                    sprite.sortingOrder = SortingOrders.Enemies + 1;
                    AddHealthBar(root, AssistSize);
                    // The vitals timer starts with the fight and stops when ASSIST dies (#32).
                    EditorAssetUtil.Set(root.AddComponent<VitalsTimer>(), ("settings", BuildVitalsData()));
                }, fields.ToArray());
        }

        /// <summary>Data/Bosses/Vitals_Assist: about 3 minutes, then the player dies. Created once; tune it on the asset.</summary>
        public static VitalsTimerData BuildVitalsData()
        {
            var vitals = EditorAssetUtil.LoadOrCreate<VitalsTimerData>(VitalsPath);
            EditorAssetUtil.Set(vitals,
                ("durationSeconds", VitalsSeconds),
                ("onExpiry", VitalsExpiry.KillPlayer),
                ("damagePerSecond", 20f));
            return vitals;
        }

        /// <summary>Mismatched limbs glued on at odd angles (placeholder art; they don't collide).</summary>
        private static void AddGluedLimbs(GameObject boss)
        {
            Sprite square = PlaceholderSprites.Get(PlaceholderShape.Square);
            var limbs = new[]
            {
                (new Vector3(-1.5f, 0.6f), new Vector3(1.4f, 0.45f), 25f),
                (new Vector3(1.5f, 0.4f), new Vector3(1.2f, 0.5f), -35f),
                (new Vector3(-0.9f, -1.3f), new Vector3(0.5f, 1.1f), 15f),
                (new Vector3(1.0f, -1.2f), new Vector3(0.45f, 1.3f), -20f),
            };
            for (int i = 0; i < limbs.Length; i++)
            {
                GameObject limb = EditorAssetUtil.Child(boss.transform, $"GluedLimb_{i + 1}", limbs[i].Item1);
                limb.transform.localRotation = Quaternion.Euler(0f, 0f, limbs[i].Item3);
                limb.transform.localScale = limbs[i].Item2;
                var sprite = limb.AddComponent<SpriteRenderer>();
                sprite.sprite = square;
                sprite.color = GodrickLimbColors[i % GodrickLimbColors.Length];
                sprite.sortingOrder = SortingOrders.Enemies - 1;
            }
        }

        public static GameObject BuildAdamSmashed()
        {
            MigrateBalance();
            Projectile bullet = EnemyAssetBuilder.EnemyBullet();
            GameObject turret = BuildTurret(bullet);

            EnemyData data = EnemyAssetBuilder.Data("Enemy_AdamSmashed",
                ("displayName", "Adam Smashed"),
                ("role", EnemyRole.Boss),
                ("maxHealth", AdamHealth), // S12: was 650 (a typical build killed him in ~20 s); S13: 2600 -> 2200
                ("moveSpeed", 2.2f),
                ("knockbackResistance", 1f),
                ("contactDamage", 12f),
                ("attackDamage", 12f),
                ("attackRange", 30f),
                ("attackCooldown", 1.1f), // the shipped value (#128 tried 0.7)
                ("telegraphTime", 0.8f),
                ("preferredDistance", 4f));

            return EnemyAssetBuilder.EnemyPrefab<AdamSmashedBoss>("Boss_AdamSmashed", data, PlaceholderShape.Square,
                AdamColor, BossSize, root => AddHealthBar(root, BossSize),
                ("bulletPrefab", bullet),
                ("turretPrefab", turret),
                ("spawnDelay", 1.2f));
        }

        private static GameObject BuildTurret(Projectile bullet)
        {
            EnemyData data = EnemyAssetBuilder.Data("Enemy_AdamTurret",
                ("displayName", "Smashed Turret"),
                ("role", EnemyRole.Ranged),
                ("maxHealth", 25f),
                ("moveSpeed", 0f),
                ("knockbackResistance", 1f),
                ("contactDamage", 0f),
                ("attackDamage", 8f),
                ("attackRange", 14f),
                ("attackCooldown", 1.6f),
                ("telegraphTime", 0.6f),
                ("preferredDistance", 0f));
            return EnemyAssetBuilder.EnemyPrefab<RangedEnemy>("Enemy_AdamTurret", data, PlaceholderShape.Triangle,
                TurretColor, 0.8f, root =>
                {
                    // Turrets don't get pushed around.
                    root.GetComponent<Rigidbody2D>().constraints = RigidbodyConstraints2D.FreezeAll;
                },
                ("bulletPrefab", bullet),
                ("bulletSpeed", 8f),
                ("shotCount", 2),
                ("spawnDelay", 0.8f));
        }

        public static void AddHealthBar(GameObject boss, float bossSize)
        {
            GameObject holder = EditorAssetUtil.Child(boss.transform, "HealthBar", new Vector3(0f, bossSize * 0.5f + 0.6f, 0f));
            GameObject bar = EditorAssetUtil.Child(holder.transform, "Bar");
            Sprite square = PlaceholderSprites.Get(PlaceholderShape.Square);
            const float width = 3f;

            GameObject back = EditorAssetUtil.Child(bar.transform, "Back");
            back.transform.localScale = new Vector3(width + 0.1f, 0.35f, 1f);
            var backSprite = back.AddComponent<SpriteRenderer>();
            backSprite.sprite = square;
            backSprite.color = new Color(0f, 0f, 0f, 0.7f);
            backSprite.sortingOrder = SortingOrders.WorldUI;

            GameObject fill = EditorAssetUtil.Child(bar.transform, "Fill");
            fill.transform.localScale = new Vector3(width, 0.25f, 1f);
            var fillSprite = fill.AddComponent<SpriteRenderer>();
            fillSprite.sprite = square;
            fillSprite.color = new Color(1f, 0.25f, 0.25f);
            fillSprite.sortingOrder = SortingOrders.WorldUI + 1;

            var healthBar = holder.AddComponent<WorldHealthBar>();
            EditorAssetUtil.Set(healthBar,
                ("health", boss.GetComponent<Health>()),
                ("fill", fill.transform),
                ("width", width),
                ("alwaysShow", true),
                ("barRoot", bar));
        }
    }
}
