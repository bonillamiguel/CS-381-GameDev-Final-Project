using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Enemies.EditorTools
{
    /// <summary>
    /// Tools > Playtest > Create Enemy Navigation Settings: Data/Enemies/EnemyNavigation.asset (EnemyNavigationData,
    /// the flow-field pathing tunables). Build Playable Scenes also runs it and gives each level's EnemyNavigator the
    /// asset. Create-only like every builder: tune it in the Inspector; Reset Assets to Defaults puts the defaults back.
    /// </summary>
    public static class EnemyNavigationBuilder
    {
        public const string AssetPath = "Assets/_Project/Data/Enemies/EnemyNavigation.asset";

        [MenuItem("Tools/Playtest/Create Enemy Navigation Settings")]
        private static void BuildMenu()
        {
            EnemyNavigationData data = Build();
            AssetDatabase.SaveAssets();
            Selection.activeObject = data;
            Debug.Log($"[EnemyNavigationBuilder] Enemy navigation settings ready at {AssetPath}.", data);
        }

        [MenuItem("Tools/Playtest/Create Enemy Navigation Settings", true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        /// <summary>Loads the settings, creating them with the defaults if missing (or when resetting).</summary>
        public static EnemyNavigationData Build()
        {
            var data = EditorAssetUtil.LoadOrCreate<EnemyNavigationData>(AssetPath, out bool created);
            if (!created && EditorAssetUtil.MayWrite(data))
            {
                // Resetting: the defaults are the field initialisers.
                var defaults = ScriptableObject.CreateInstance<EnemyNavigationData>();
                string name = data.name;
                EditorUtility.CopySerialized(defaults, data);
                data.name = name;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(data);
            }
            return data;
        }
    }
}
