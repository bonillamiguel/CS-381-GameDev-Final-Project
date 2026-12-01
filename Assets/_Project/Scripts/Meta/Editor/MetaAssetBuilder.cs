using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;

namespace Game.Meta.EditorTools
{
    /// <summary>
    /// Tools > Meta > Create Progression Assets: Data/Meta/Progression.asset (credits, scenes, level select) and the five
    /// permanent upgrades the Hub terminal sells (Data/Meta/Upgrades/Meta_*.asset, 3 levels each). Create-only like every
    /// builder: tune the assets in the Inspector; Reset Assets to Defaults puts these values back.
    /// </summary>
    public static class MetaAssetBuilder
    {
        public const string Folder = "Assets/_Project/Data/Meta";
        public const string ProgressionPath = Folder + "/Progression.asset";
        public const string SuspicionPath = Folder + "/Suspicion.asset";
        private const string UpgradeFolder = Folder + "/Upgrades";

        [MenuItem("Tools/Meta/Create Progression Assets")]
        private static void BuildMenu() => Build();

        public static ProgressionData Build()
        {
            var upgrades = new List<MetaUpgradeData>
            {
                Upgrade("MaxHealth", "meta-max-hp", "Ergonomic Chair", "maxHP += 10;",
                    "+10 max HP per level.", MetaUpgradeKind.Stat, StatType.MaxHealth, ModifierType.Flat, 10f, 40, 80, 160),
                Upgrade("Damage", "meta-damage", "Mechanical Keyboard", "damage *= 1.05;",
                    "+5% damage per level.", MetaUpgradeKind.Stat, StatType.Damage, ModifierType.PercentAdd, 0.05f, 50, 100, 200),
                Upgrade("DashCooldown", "meta-dash", "Standing Desk", "dash.cooldown -= 0.1;",
                    "-0.1 s dash cooldown per level.", MetaUpgradeKind.Stat, StatType.DashCooldown, ModifierType.Flat, -0.1f, 50, 100, 200),
                Upgrade("Flask", "meta-flask", "Second Coffee Mug", "flask.charges += 1;",
                    "+1 starting flask charge per level.", MetaUpgradeKind.Stat, StatType.HealCharges, ModifierType.Flat, 1f, 60, 120, 240),
                Upgrade("Reroll", "meta-reroll", "Rubber Duck", "run.rerolls += 1;",
                    "+1 free reroll per run per level (used after an offer's own reroll).", MetaUpgradeKind.FreeRerolls,
                    StatType.MaxHealth, ModifierType.Flat, 1f, 40, 80, 160),
            };

            var progression = EditorAssetUtil.LoadOrCreate<ProgressionData>(ProgressionPath);
            EditorAssetUtil.Set(progression, ("permanentUpgrades", upgrades));
            AssetDatabase.SaveAssets();
            return progression;
        }

        public static ProgressionData Load() => AssetDatabase.LoadAssetAtPath<ProgressionData>(ProgressionPath) ?? Build();

        /// <summary>Data/Meta/Suspicion.asset: tiers at 1 / 3 / 5, the tier lines from docs/story.md, elite chances.</summary>
        public static SuspicionData Suspicion()
        {
            var data = EditorAssetUtil.LoadOrCreate<SuspicionData>(SuspicionPath);
            EditorAssetUtil.Set(data, ("tierLines", Game.Story.EditorTools.StoryImporter.GetAll(
                "suspicion-tier-1", "suspicion-tier-2", "suspicion-tier-3")));
            return data;
        }

        private static MetaUpgradeData Upgrade(string file, string id, string name, string code, string description,
                                               MetaUpgradeKind kind, StatType stat, ModifierType type, float value, params int[] costs)
        {
            string path = $"{UpgradeFolder}/Meta_{file}.asset";
            var asset = EditorAssetUtil.LoadOrCreate<MetaUpgradeData>(path);
            if (!EditorAssetUtil.MayWrite(asset))
                return asset;
            EditorAssetUtil.Set(asset,
                ("id", id), ("displayName", name), ("codeLine", code), ("description", description),
                ("kind", kind), ("stat", stat), ("modifierType", type), ("valuePerLevel", value));
            var so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty("costs");
            list.arraySize = costs.Length;
            for (int i = 0; i < costs.Length; i++)
                list.GetArrayElementAtIndex(i).intValue = costs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
