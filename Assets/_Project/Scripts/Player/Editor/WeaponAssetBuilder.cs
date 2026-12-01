using Game.Combat;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Player.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Weapon Assets. Creates or updates the playtest weapons in
    /// Assets/_Project/Data/ so their numbers match the design (safe to run again; GUIDs are kept).
    ///   Debugger: 3-round burst, 12-shot magazine; special Step Over (blink).
    ///   Mantis Butter Knives: 3-hit melee combo; special Pounce (leap).
    ///   Noonveil: wide, slow katana slash; special Transient Noonlight (a glowing wave that passes through
    ///   enemies). Not carried at the start: it's a pickup (Prefabs/Pickup_Noonveil) in the Level 2 start room.
    /// Running it again only creates missing weapons: numbers tuned on the WeaponData assets are kept. The values below
    /// are the defaults for new assets and for Tools > Playtest > Reset Assets to Defaults.
    /// </summary>
    public static class WeaponAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string DebuggerPath = DataFolder + "/Weapon_Debugger.asset";
        public const string KnivesPath = DataFolder + "/Weapon_MantisButterKnives.asset";
        private const string DebuggerProjectilePath = "Assets/_Project/Prefabs/Projectile_Debugger.prefab";
        public const string NoonveilPath = DataFolder + "/Weapon_Noonveil.asset";
        public const string NoonlightWavePath = "Assets/_Project/Prefabs/Projectile_NoonlightWave.prefab";
        public const string NoonveilPickupPath = "Assets/_Project/Prefabs/Pickup_Noonveil.prefab";
        private static readonly Color NoonlightColor = new Color(1f, 0.95f, 0.7f, 0.9f);
        private static readonly Color NoonveilPickupColor = new Color(1f, 0.92f, 0.6f);
        private static readonly Color PickupRingColor = new Color(1f, 0.92f, 0.6f, 0.45f);

        [MenuItem("Tools/Playtest/Create Weapon Assets")]
        public static void Build()
        {
            WeaponData debugger = BuildDebugger();
            WeaponData knives = BuildKnives();
            BuildNoonveilPickup();
            AssetDatabase.SaveAssets();
            Debug.Log($"[WeaponAssetBuilder] Updated {AssetDatabase.GetAssetPath(debugger)}, {AssetDatabase.GetAssetPath(knives)}, " +
                      $"{NoonveilPath} and {NoonveilPickupPath}.");
        }

        public static WeaponData BuildDebugger()
        {
            var debugger = EditorAssetUtil.LoadOrCreate<WeaponData>(DebuggerPath);
            var projectile = AssetDatabase.LoadAssetAtPath<GameObject>(DebuggerProjectilePath);
            EditorAssetUtil.Set(debugger,
                ("displayName", "Debugger"),
                ("description", "Fires a 3-round burst of breakpoints. 12-shot magazine."),
                ("kind", WeaponKind.Ranged),
                ("damage", 8f),
                ("attacksPerSecond", 2.5f), // bursts per second
                ("knockback", 2f),
                ("projectilePrefab", projectile),
                ("projectileSpeed", 20f),
                ("projectileLifetime", 1.2f),
                ("burstCount", 3),
                ("burstInterval", 0.07f),
                ("magazineSize", 12),
                ("reloadTime", 1.2f),
                ("baseSpread", 2f),
                ("spreadPerShot", 1.5f),
                ("maxSpread", 12f),
                ("spreadRecovery", 20f),
                ("specialName", "Step Over"),
                ("specialType", WeaponSpecial.Blink),
                ("specialCooldown", 3f),
                ("specialDamage", 15f),
                ("specialRange", 5f),
                ("specialRadius", 1f));
            if (projectile == null)
                Debug.LogWarning($"[WeaponAssetBuilder] {DebuggerProjectilePath} is missing; set the Debugger's Projectile Prefab by hand.");
            return debugger;
        }

        public static WeaponData BuildKnives()
        {
            var knives = EditorAssetUtil.LoadOrCreate<WeaponData>(KnivesPath);
            EditorAssetUtil.Set(knives,
                ("displayName", "Mantis Butter Knives"),
                ("description", "Arm blades, technically cutlery. Three-hit combo; the third hit knocks enemies back."),
                ("kind", WeaponKind.Melee),
                ("damage", 12f),
                ("attacksPerSecond", 4f), // swings per second
                ("knockback", 3f),
                ("projectilePrefab", null),
                ("magazineSize", 0),
                ("meleeRange", 1.7f),
                ("meleeArc", 140f),
                ("comboHits", 3),
                ("comboResetTime", 0.6f),
                ("specialName", "Pounce"),
                ("specialType", WeaponSpecial.Leap),
                ("specialCooldown", 3.5f),
                ("specialDamage", 30f),
                ("specialRange", 5.5f),
                ("specialRadius", 2f));
            return knives;
        }

        // ---------- Noonveil (#29) ----------

        public static WeaponData BuildNoonveil()
        {
            var noonveil = EditorAssetUtil.LoadOrCreate<WeaponData>(NoonveilPath);
            GameObject wave = BuildNoonlightWave();
            EditorAssetUtil.Set(noonveil,
                ("displayName", "Noonveil"),
                ("description", "A katana that is mostly reflection. Wide, slow slashes. Right click: Transient Noonlight, a glowing wave that cuts through everything in a line."),
                ("kind", WeaponKind.Melee),
                ("damage", 20f),
                ("attacksPerSecond", 2.2f), // slashes per second
                ("knockback", 4f),
                ("projectilePrefab", wave), // the wave the special fires
                ("projectileSpeed", 15f),
                ("magazineSize", 0),
                ("meleeRange", 2.6f),
                ("meleeArc", 210f),
                ("comboHits", 1),
                ("comboResetTime", 0.6f),
                ("specialName", "Transient Noonlight"),
                ("specialType", WeaponSpecial.Wave),
                ("specialCooldown", 4.5f),
                ("specialDamage", 32f),
                ("specialRange", 12f),
                ("specialRadius", 2.6f));
            return noonveil;
        }

        /// <summary>The glowing wave: a wide crescent that flies straight and passes through every enemy (stops at walls).</summary>
        private static GameObject BuildNoonlightWave()
        {
            var root = new GameObject("Projectile_NoonlightWave");
            root.transform.localScale = new Vector3(1.3f, 2.6f, 1f);
            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.6f, 0.95f);
            var sprite = root.AddComponent<SpriteRenderer>();
            sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Slash);
            sprite.color = NoonlightColor;
            sprite.sortingOrder = SortingOrders.Projectiles;
            var projectile = root.AddComponent<Projectile>();
            EditorAssetUtil.Set(projectile, ("pierce", 99));
            return EditorAssetUtil.SavePrefab(root, NoonlightWavePath);
        }

        /// <summary>Prefabs/Pickup_Noonveil: walk over it to get Noonveil. Placed in the Level 2 start room.</summary>
        public static GameObject BuildNoonveilPickup()
        {
            WeaponData noonveil = BuildNoonveil();
            var root = new GameObject("Pickup_Noonveil");
            try
            {
                var trigger = root.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 0.8f;

                GameObject ring = EditorAssetUtil.Child(root.transform, "Ring");
                ring.transform.localScale = Vector3.one * 1.6f;
                var ringSprite = ring.AddComponent<SpriteRenderer>();
                ringSprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Ring);
                ringSprite.color = PickupRingColor;
                ringSprite.sortingOrder = SortingOrders.Doors;

                GameObject visual = EditorAssetUtil.Child(root.transform, "Visual");
                visual.transform.localScale = new Vector3(0.9f, 1.4f, 1f);
                visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                var sprite = visual.AddComponent<SpriteRenderer>();
                sprite.sprite = PlaceholderSprites.Get(PlaceholderShape.Slash);
                sprite.color = NoonveilPickupColor;
                sprite.sortingOrder = SortingOrders.Effects;

                var pickup = root.AddComponent<WeaponPickup>();
                EditorAssetUtil.Set(pickup, ("weapon", noonveil), ("visual", visual.transform));
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }
            return EditorAssetUtil.SavePrefab(root, NoonveilPickupPath);
        }
    }
}
