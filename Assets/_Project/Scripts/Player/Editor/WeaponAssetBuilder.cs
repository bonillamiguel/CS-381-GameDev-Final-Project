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
    /// Running it again resets the numbers to the values below, so change them here if a tuning should stick.
    /// </summary>
    public static class WeaponAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string DebuggerPath = DataFolder + "/Weapon_Debugger.asset";
        public const string KnivesPath = DataFolder + "/Weapon_MantisButterKnives.asset";
        private const string DebuggerProjectilePath = "Assets/_Project/Prefabs/Projectile_Debugger.prefab";

        [MenuItem("Tools/Playtest/Create Weapon Assets")]
        public static void Build()
        {
            WeaponData debugger = BuildDebugger();
            WeaponData knives = BuildKnives();
            AssetDatabase.SaveAssets();
            Debug.Log($"[WeaponAssetBuilder] Updated {AssetDatabase.GetAssetPath(debugger)} and {AssetDatabase.GetAssetPath(knives)}.");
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
    }
}
