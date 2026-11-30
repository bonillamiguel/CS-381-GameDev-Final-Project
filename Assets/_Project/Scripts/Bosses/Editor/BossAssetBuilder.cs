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
    /// Tools > Playtest > Create Boss Assets. Builds the Level 1 boss "Adam Smashed" (big gold square with a
    /// health bar) and its turret, in Data/Enemies and Prefabs/Enemies. Safe to run again.
    /// </summary>
    public static class BossAssetBuilder
    {
        public static readonly Color AdamColor = new Color(1f, 0.8f, 0.2f);
        public static readonly Color TurretColor = new Color(0.85f, 0.45f, 0.1f);
        private const float BossSize = 2.4f;

        [MenuItem("Tools/Playtest/Create Boss Assets")]
        private static void BuildMenu()
        {
            GameObject boss = BuildAdamSmashed();
            Debug.Log($"[BossAssetBuilder] Built {AssetDatabase.GetAssetPath(boss)}.", boss);
        }

        public static GameObject BuildAdamSmashed()
        {
            Projectile bullet = EnemyAssetBuilder.EnemyBullet();
            GameObject turret = BuildTurret(bullet);

            EnemyData data = EnemyAssetBuilder.Data("Enemy_AdamSmashed",
                ("displayName", "Adam Smashed"),
                ("role", EnemyRole.Boss),
                ("maxHealth", 650f),
                ("moveSpeed", 2.2f),
                ("knockbackResistance", 1f),
                ("contactDamage", 12f),
                ("attackDamage", 12f),
                ("attackRange", 30f),
                ("attackCooldown", 1.1f),
                ("telegraphTime", 0.8f),
                ("preferredDistance", 4f));

            return EnemyAssetBuilder.EnemyPrefab<AdamSmashedBoss>("Boss_AdamSmashed", data, PlaceholderShape.Square,
                AdamColor, BossSize, AddHealthBar,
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

        private static void AddHealthBar(GameObject boss)
        {
            GameObject holder = EditorAssetUtil.Child(boss.transform, "HealthBar", new Vector3(0f, BossSize * 0.5f + 0.6f, 0f));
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
