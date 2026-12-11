using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Enemy Assets. Creates or updates the Level 1 (Cyberjunk) enemies, one per role:
    /// Junk Drone (melee), Arasucka Security (ranged), Mild-strom Brawler (rusher), MinTac Officer (tank),
    /// Netstroller (summoner, spawns Pop-up Ads) and Flatbread (exploder):
    /// EnemyData assets in Data/Enemies/ and placeholder prefabs (tinted shapes) in Prefabs/Enemies/,
    /// plus the shared enemy bullet. Safe to run again: only missing assets are created; existing ones (and their
    /// tuned values) are kept. The numbers here are the defaults for new assets and for Reset Assets to Defaults.
    /// </summary>
    public static class EnemyAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data/Enemies";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Enemies";
        public const string EnemyBulletPath = PrefabFolder + "/Projectile_Enemy.prefab";

        // Placeholder colours (see docs/art-placeholders.md)
        public static readonly Color JunkDroneColor = new Color(0.62f, 0.52f, 0.85f);
        public static readonly Color ArasuckaColor = new Color(1f, 0.6f, 0.1f);
        public static readonly Color BrawlerColor = new Color(1f, 0.25f, 0.7f);
        public static readonly Color EnemyBulletColor = new Color(1f, 0.35f, 0.2f);
        public static readonly Color MinTacColor = new Color(0.35f, 0.55f, 0.85f);
        public static readonly Color ShieldColor = new Color(0.8f, 0.9f, 1f);
        public static readonly Color NetstrollerColor = new Color(0.2f, 0.85f, 0.6f);
        public static readonly Color PopupAdColor = new Color(1f, 0.92f, 0.3f);
        public static readonly Color FlatbreadColor = new Color(0.95f, 0.7f, 0.4f);
        public static readonly Color BlastColor = new Color(1f, 0.75f, 0.3f, 0.8f);

        [MenuItem("Tools/Playtest/Create Enemy Assets")]
        public static void BuildMenu()
        {
            List<GameObject> pool = BuildAll();
            Debug.Log($"[EnemyAssetBuilder] Built {pool.Count} Level 1 enemies in {PrefabFolder}.");
        }

        /// <summary>Builds every enemy and returns the Level 1 enemy pool (prefabs).</summary>
        public static List<GameObject> BuildAll()
        {
            var pool = new List<GameObject>();
            Projectile bullet = EnemyBullet();
            pool.Add(BuildJunkDrone());
            pool.Add(BuildArasuckaSecurity(bullet));
            pool.Add(BuildMildstromBrawler());
            pool.Add(BuildMinTacOfficer());
            GameObject banner = BuildPopupBanner(bullet);
            GameObject netstroller = BuildNetstroller(BuildPopupAd(), banner);
            FillMinionIfEmpty(netstroller, banner); // an existing Netstroller gets its ranged minion too
            pool.Add(netstroller);
            pool.Add(BuildFlatbread());
            AssetDatabase.SaveAssets();
            return pool;
        }

        // ---------- Tank, summoner, exploder (#33) ----------

        public static GameObject BuildMinTacOfficer()
        {
            EnemyData data = Data("Enemy_MinTacOfficer",
                ("displayName", "MinTac Officer"),
                ("role", EnemyRole.Tank),
                ("maxHealth", 90f),
                ("moveSpeed", 1.6f),
                ("knockbackResistance", 0.6f),
                ("contactDamage", 8f),
                ("attackDamage", 18f),
                ("attackRange", 3.2f),
                ("attackCooldown", 2.2f),
                ("telegraphTime", 0.7f),
                ("preferredDistance", 0f));
            return EnemyPrefab<TankEnemy>("Enemy_MinTacOfficer", data, PlaceholderShape.Square, MinTacColor, 1.25f, AddShield,
                ("frontDamageMultiplier", 0.1f),
                ("turnSpeed", 100f),
                ("bashDistance", 2.8f));
        }

        /// <summary>The small enemy the Netstroller spawns.</summary>
        public static GameObject BuildPopupAd()
        {
            EnemyData data = Data("Enemy_PopupAd",
                ("displayName", "Pop-up Ad"),
                ("role", EnemyRole.Rusher),
                ("maxHealth", 10f),
                ("moveSpeed", 3.4f),
                ("knockbackResistance", 0f),
                ("contactDamage", 5f),
                ("attackDamage", 6f),
                ("attackRange", 1.2f),
                ("attackCooldown", 1.2f),
                ("telegraphTime", 0.45f),
                ("preferredDistance", 0f));
            return EnemyPrefab<MeleeEnemy>("Enemy_PopupAd", data, PlaceholderShape.Square, PopupAdColor, 0.55f, null,
                ("spawnDelay", 0.35f));
        }

        /// <summary>The Netstroller's ranged minion: a small yellow triangle that keeps its distance and shoots.</summary>
        public static GameObject BuildPopupBanner(Projectile bullet)
        {
            EnemyData data = Data("Enemy_PopupBanner",
                ("displayName", "Pop-up Banner"),
                ("role", EnemyRole.Ranged),
                ("maxHealth", 8f),
                ("moveSpeed", 2.8f),
                ("knockbackResistance", 0f),
                ("contactDamage", 3f),
                ("attackDamage", 5f),
                ("attackRange", 8f),
                ("attackCooldown", 2.2f),
                ("telegraphTime", 0.7f),
                ("preferredDistance", 5f));
            return EnemyPrefab<RangedEnemy>("Enemy_PopupBanner", data, PlaceholderShape.Triangle, PopupAdColor, 0.55f, null,
                ("bulletPrefab", bullet),
                ("bulletSpeed", 8f),
                ("shotCount", 1),
                ("spawnDelay", 0.35f));
        }

        /// <summary>
        /// Sets a summoner prefab's ranged minion if it has none, or still has the Level 1 one inherited from the
        /// Netstroller (Level 2-3 variants). Lets the ranged minions reach summoners that already exist; a minion
        /// someone picked by hand is kept.
        /// </summary>
        public static void FillMinionIfEmpty(GameObject summonerPrefab, GameObject rangedMinion)
        {
            if (summonerPrefab == null || rangedMinion == null)
                return;
            string path = AssetDatabase.GetAssetPath(summonerPrefab);
            var levelOne = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Enemy_PopupBanner.prefab");
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var summoner = contents.GetComponent<SummonerEnemy>();
                if (summoner == null)
                    return;
                var so = new SerializedObject(summoner);
                SerializedProperty p = EditorAssetUtil.Prop(so, "rangedMinionPrefab");
                Object current = p.objectReferenceValue;
                if (current == rangedMinion || (current != null && current != levelOne))
                    return;
                p.objectReferenceValue = rangedMinion;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        public static GameObject BuildNetstroller(GameObject minion, GameObject rangedMinion)
        {
            EnemyData data = Data("Enemy_Netstroller",
                ("displayName", "Netstroller"),
                ("role", EnemyRole.Summoner),
                ("maxHealth", 35f),
                ("moveSpeed", 2.2f),
                ("knockbackResistance", 0f),
                ("contactDamage", 4f),
                ("attackDamage", 0f),
                ("attackRange", 9f),
                ("attackCooldown", 3.5f),
                ("telegraphTime", 0.9f),
                ("preferredDistance", 7f));
            return EnemyPrefab<SummonerEnemy>("Enemy_Netstroller", data, PlaceholderShape.Circle, NetstrollerColor, 1.05f, null,
                ("minionPrefab", minion),
                ("rangedMinionPrefab", rangedMinion),
                ("minionsPerSummon", 2),
                ("maxMinions", 4));
        }

        public static GameObject BuildFlatbread()
        {
            EnemyData data = Data("Enemy_Flatbread",
                ("displayName", "Flatbread"),
                ("role", EnemyRole.Exploder),
                ("maxHealth", 20f),
                ("moveSpeed", 4.6f), // the shipped asset's value (#128 tried 5.2; kept at 4.6, docs/difficulty.md)
                ("knockbackResistance", 0f),
                ("contactDamage", 0f),
                ("attackDamage", 25f),
                ("attackRange", 1.8f),
                ("attackCooldown", 1f),
                ("telegraphTime", 0.8f),
                ("preferredDistance", 0f));
            return EnemyPrefab<ExploderEnemy>("Enemy_Flatbread", data, PlaceholderShape.Circle, FlatbreadColor, 0.9f, null,
                ("blastRadius", 2.4f),
                ("blastSprite", PlaceholderSprites.Get(PlaceholderShape.Circle)),
                ("blastColor", BlastColor),
                ("blastSortingOrder", SortingOrders.Effects));
        }

        /// <summary>The tank's shield: a flat bar in front of the body, turned by TankEnemy.</summary>
        private static void AddShield(GameObject root)
        {
            GameObject shield = EditorAssetUtil.Child(root.transform, "Shield");
            shield.transform.localScale = new Vector3(0.3f, 1.5f, 1f);
            var sprite = shield.AddComponent<SpriteRenderer>();
            sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Square);
            sprite.color = ShieldColor;
            sprite.sortingOrder = SortingOrders.Enemies + 1;
            EditorAssetUtil.Set(root.GetComponent<TankEnemy>(), ("shieldVisual", sprite), ("shieldBlockFlash", Color.white));
        }

        public static GameObject BuildJunkDrone()
        {
            EnemyData data = Data("Enemy_JunkDrone",
                ("displayName", "Junk Drone"),
                ("role", EnemyRole.Tank),
                ("maxHealth", 45f),
                ("moveSpeed", 2.2f), // the shipped asset's value (#128 tried 4.6; kept at 2.2, docs/difficulty.md)
                ("knockbackResistance", 0.2f),
                ("contactDamage", 2f),  // S14 (was 8): see EnemyVariantBuilder.S14Retune
                ("attackDamage", 10f),  // S14 (was 15)
                ("attackRange", 1.8f),
                ("attackCooldown", 2f), // S14 (was 1.6)
                ("telegraphTime", 0.6f),
                ("preferredDistance", 0f));
            return EnemyPrefab<MeleeEnemy>("Enemy_JunkDrone", data, PlaceholderShape.Square, JunkDroneColor, 1f, null);
        }

        public static GameObject BuildArasuckaSecurity(Projectile bullet)
        {
            EnemyData data = Data("Enemy_ArasuckaSecurity",
                ("displayName", "Arasucka Security"),
                ("role", EnemyRole.Ranged),
                ("maxHealth", 30f),
                ("moveSpeed", 2.6f),
                ("knockbackResistance", 0f),
                ("contactDamage", 5f),
                ("attackDamage", 12f),
                ("attackRange", 10f),
                ("attackCooldown", 2f),
                ("telegraphTime", 0.8f),
                ("preferredDistance", 6.5f));
            return EnemyPrefab<RangedEnemy>("Enemy_ArasuckaSecurity", data, PlaceholderShape.Triangle, ArasuckaColor, 1f, null,
                ("bulletPrefab", bullet),
                ("bulletSpeed", 9f),
                ("shotCount", 1));
        }

        public static GameObject BuildMildstromBrawler()
        {
            EnemyData data = Data("Enemy_MildstromBrawler",
                ("displayName", "Mild-strom Brawler"),
                ("role", EnemyRole.Rusher),
                ("maxHealth", 40f),
                ("moveSpeed", 3.6f),
                ("knockbackResistance", 0.3f),
                ("contactDamage", 6f),
                ("attackDamage", 18f),
                ("attackRange", 5f),
                ("attackCooldown", 1.8f),
                ("telegraphTime", 0.65f),
                ("preferredDistance", 0f));
            return EnemyPrefab<RusherEnemy>("Enemy_MildstromBrawler", data, PlaceholderShape.Diamond, BrawlerColor, 1.1f, null,
                ("lungeDistance", 5.5f),
                ("lungeSpeed", 16f));
        }

        // ---------- Shared building blocks (also used by the boss builder) ----------

        public static EnemyData Data(string fileName, params (string field, object value)[] values)
        {
            var data = EditorAssetUtil.LoadOrCreate<EnemyData>($"{DataFolder}/{fileName}.asset");
            EditorAssetUtil.Set(data, values);
            return data;
        }

        /// <summary>
        /// Root: Rigidbody2D (dynamic, no gravity), CircleCollider2D, Health (Team Enemy), the AI component.
        /// Child "Body": the tinted placeholder sprite, so effects can scale/flash it without touching physics.
        /// </summary>
        public static GameObject EnemyPrefab<T>(string prefabName, EnemyData data, PlaceholderShape shape, Color color,
                                                float size, System.Action<GameObject> customize,
                                                params (string field, object value)[] aiFields)
            where T : EnemyBase
        {
            var root = new GameObject(prefabName);
            try
            {
                var body = root.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.mass = 1f + size;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

                var collider = root.AddComponent<CircleCollider2D>();
                collider.radius = size * 0.45f;

                var health = root.AddComponent<Health>();
                EditorAssetUtil.Set(health, ("team", Team.Enemy), ("maxHealth", data.MaxHealth), ("destroyOnDeath", false));

                GameObject bodyGo = EditorAssetUtil.Child(root.transform, "Body");
                bodyGo.transform.localScale = Vector3.one * size;
                var sprite = bodyGo.AddComponent<SpriteRenderer>();
                sprite.sprite = PlaceholderSprites.Get(shape);
                sprite.color = color;
                sprite.sortingOrder = SortingOrders.Enemies;

                var ai = root.AddComponent<T>();
                var fields = new List<(string, object)>
                {
                    ("data", data),
                    ("telegraphLineSprite", PlaceholderSprites.Get(PlaceholderShape.Square)),
                    ("telegraphAreaSprite", PlaceholderSprites.Get(PlaceholderShape.Circle)),
                    ("telegraphSortingOrder", SortingOrders.Telegraphs),
                };
                fields.AddRange(aiFields);
                EditorAssetUtil.Set(ai, fields.ToArray());

                AddExtras(root);
                customize?.Invoke(root);
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }
            return EditorAssetUtil.SavePrefab(root, $"{PrefabFolder}/{prefabName}.prefab");
        }

        /// <summary>Components every enemy gets on top of the basics (hit feedback etc. are added here later).</summary>
        private static void AddExtras(GameObject root)
        {
            var flash = root.AddComponent<DamageFlash>();
            EditorAssetUtil.Set(flash,
                ("health", root.GetComponent<Health>()),
                ("renderers", new List<SpriteRenderer> { root.transform.Find("Body").GetComponent<SpriteRenderer>() }),
                ("flashColor", Color.white));
        }

        /// <summary>The bullet every Level 1 enemy and the boss shoot (pooled Projectile, red-orange circle).</summary>
        public static Projectile EnemyBullet()
        {
            var root = new GameObject("Projectile_Enemy");
            root.transform.localScale = Vector3.one * 0.35f;
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.45f;
            var sprite = root.AddComponent<SpriteRenderer>();
            sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Circle);
            sprite.color = EnemyBulletColor;
            sprite.sortingOrder = SortingOrders.Projectiles;
            root.AddComponent<Projectile>();
            GameObject prefab = EditorAssetUtil.SavePrefab(root, EnemyBulletPath);
            return prefab != null ? prefab.GetComponent<Projectile>() : null;
        }

        /// <summary>
        /// A Prefab Variant of the enemy bullet with its own colour and size. Long and thin (x well above y)
        /// uses the square sprite, e.g. an arrow; otherwise it stays a circle.
        /// </summary>
        public static Projectile BulletVariant(string name, string folder, Color color, Vector3 scale)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(EnemyBulletPath) == null)
                EnemyBullet();
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyBulletPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = name;
            instance.transform.localScale = scale;
            if (instance.TryGetComponent(out SpriteRenderer sprite))
            {
                sprite.color = color;
                if (scale.x > scale.y * 1.5f)
                    sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Square);
            }
            GameObject saved = EditorAssetUtil.SavePrefab(instance, $"{folder}/{name}.prefab");
            return saved != null ? saved.GetComponent<Projectile>() : null;
        }
    }
}
