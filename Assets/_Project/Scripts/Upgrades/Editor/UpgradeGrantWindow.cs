using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using Game.UI;
using UnityEditor;
using UnityEngine;

namespace Game.Upgrades.EditorTools
{
    /// <summary>
    /// Tools > Upgrades > Grant Upgrades (Play mode). Editor-only debug window: lists every UpgradeData in the project
    /// with how many the run owns, and grants copies through UpgradeManager.Apply (the same path as picking one, so
    /// the stacking rules apply). "Max" takes it to its Max Stacks; "Open upgrade screen" shows an offer right away,
    /// to check that maxed upgrades drop out of the pool, that fewer cards show when few are left, and the fallback.
    /// </summary>
    public class UpgradeGrantWindow : EditorWindow
    {
        private Vector2 scroll;
        private string filter = "";
        private List<UpgradeData> upgrades;

        [MenuItem("Tools/Upgrades/Grant Upgrades (Play mode)")]
        private static void OpenWindow() => GetWindow<UpgradeGrantWindow>("Grant Upgrades");

        private void OnEnable() => Reload();
        private void OnInspectorUpdate() => Repaint();

        private void Reload()
        {
            upgrades = new List<UpgradeData>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(UpgradeData)))
            {
                var u = AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guid));
                if (u != null)
                    upgrades.Add(u);
            }
            upgrades.Sort((a, b) => a.Pool != b.Pool ? a.Pool.CompareTo(b.Pool) : string.CompareOrdinal(a.DisplayName, b.DisplayName));
        }

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play mode in a level scene to grant upgrades.", MessageType.Info);
                if (GUILayout.Button("Reload upgrade list"))
                    Reload();
                return;
            }

            var manager = FindAnyObjectByType<UpgradeManager>();
            if (manager == null)
            {
                EditorGUILayout.HelpBox("No UpgradeManager in the scene.", MessageType.Warning);
                return;
            }

            EditorGUILayout.LabelField($"Eligible in this floor's pool: {manager.EligibleCount()} " +
                                       $"(cards per offer {manager.ChoicesPerOffer}){(manager.HasFallback ? "  -> fallback" : "")}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Open upgrade screen"))
                {
                    var screen = FindAnyObjectByType<UpgradeScreen>();
                    if (screen != null && !screen.IsOpen)
                        screen.Open();
                }
                if (GUILayout.Button("Max every upgrade in the pool"))
                    foreach (UpgradeData u in manager.PoolUpgrades())
                        MaxOut(manager, u);
            }
            filter = EditorGUILayout.TextField("Filter", filter);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (UpgradeData u in upgrades)
            {
                if (u == null || (filter.Length > 0 && u.DisplayName.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0))
                    continue;
                int owned = RunStats.Current.CountOf(u);
                bool maxed = owned >= u.MaxStacks;
                string state = !manager.PoolUpgrades().Contains(u) ? "not in pool" : manager.IsEligible(u) ? "offerable" : "not offered";
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"{u.DisplayName}  [{u.Pool}, {u.Rarity}]", GUILayout.MinWidth(220));
                    EditorGUILayout.LabelField($"{owned}/{u.MaxStacks}", GUILayout.Width(40));
                    EditorGUILayout.LabelField(state, GUILayout.Width(80));
                    using (new EditorGUI.DisabledScope(maxed))
                    {
                        if (GUILayout.Button("+1", GUILayout.Width(40)))
                            manager.Apply(u);
                        if (GUILayout.Button("Max", GUILayout.Width(45)))
                            MaxOut(manager, u);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private static void MaxOut(UpgradeManager manager, UpgradeData upgrade)
        {
            while (RunStats.Current.CountOf(upgrade) < upgrade.MaxStacks && manager.Apply(upgrade)) { }
        }
    }
}
