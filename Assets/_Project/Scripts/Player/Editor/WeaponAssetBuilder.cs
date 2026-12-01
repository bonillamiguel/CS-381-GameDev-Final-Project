using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Player.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Weapon Assets. Creates or updates the playtest weapons in
    /// Assets/_Project/Data/ so their numbers match the design (safe to run again; GUIDs are kept).
    ///   Debugger: 3-round burst, 12-shot magazine.
    /// After running it, tune the numbers on the assets in the Inspector as usual. Running it again
    /// resets them to these values, so change the values here if you want them to stick.
    /// </summary>
    public static class WeaponAssetBuilder
    {
        public const string DataFolder = "Assets/_Project/Data";
        public const string DebuggerPath = DataFolder + "/Weapon_Debugger.asset";
        private const string DebuggerProjectilePath = "Assets/_Project/Prefabs/Projectile_Debugger.prefab";

        [MenuItem("Tools/Playtest/Create Weapon Assets")]
        public static void Build()
        {
            WeaponData debugger = BuildDebugger();
            AssetDatabase.SaveAssets();
            Debug.Log($"[WeaponAssetBuilder] Updated {AssetDatabase.GetAssetPath(debugger)}.", debugger);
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
                ("spreadRecovery", 20f));
            if (projectile == null)
                Debug.LogWarning($"[WeaponAssetBuilder] {DebuggerProjectilePath} is missing; set the Debugger's Projectile Prefab by hand.");
            return debugger;
        }
    }
}
