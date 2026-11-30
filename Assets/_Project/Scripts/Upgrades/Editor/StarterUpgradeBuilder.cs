using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Upgrades.EditorTools
{
    /// <summary>
    /// Tools > Upgrades > Create Starter Upgrades. Creates or updates the 10 starter upgrades in
    /// Assets/_Project/Data/Upgrades/ (stat-only effects; 8 Tech, 2 Imagination).
    /// Tech upgrades show a line of code; Imagination ones a short human line. Safe to run again
    /// (assets keep their GUIDs, values reset to the ones below).
    /// </summary>
    public static class StarterUpgradeBuilder
    {
        public const string Folder = "Assets/_Project/Data/Upgrades";

        private struct Spec
        {
            public string File, Name, Line, Description;
            public UpgradePool Pool;
            public UpgradeRarity Rarity;
            public int Suspicion;
            public StatModifier[] Modifiers;
        }

        private static StatModifier Mod(StatType stat, ModifierType type, float value) => new StatModifier(stat, type, value);

        private static IEnumerable<Spec> Specs()
        {
            yield return Tech("GorillaGripArms", "Gorilla Grip Arms", "melee.damage *= 1.3;", "+30% melee damage.",
                UpgradeRarity.Common, Mod(StatType.MeleeDamage, ModifierType.PercentAdd, 0.3f));
            yield return Tech("KiroShyOptics", "Kiro-shy Optics", "critChance += 0.10;", "+10% critical hit chance.",
                UpgradeRarity.Rare, Mod(StatType.CritChance, ModifierType.Flat, 0.10f));
            yield return Tech("SubdermalBubbleWrap", "Subdermal Bubble Wrap", "maxHP += 15;", "+15 max HP (and heals 15).",
                UpgradeRarity.Common, Mod(StatType.MaxHealth, ModifierType.Flat, 15f));
            yield return Tech("OverstretchedTendons", "Overstretched Tendons", "dash.charges += 1;", "+1 dash charge.",
                UpgradeRarity.Rare, Mod(StatType.DashCharges, ModifierType.Flat, 1f));
            yield return Tech("NerdtreesFavor", "Nerdtree's Favor", "maxHP += 10; speed *= 1.1;", "+10 max HP and +10% move speed.",
                UpgradeRarity.Rare, Mod(StatType.MaxHealth, ModifierType.Flat, 10f), Mod(StatType.MoveSpeed, ModifierType.PercentAdd, 0.1f));
            yield return Tech("RuinArc", "Ruin Arc", "damage *= 1.15;", "+15% damage with everything.",
                UpgradeRarity.Epic, Mod(StatType.Damage, ModifierType.PercentAdd, 0.15f));
            yield return Tech("ShardOfTheJarGuy", "Shard of the Jar Guy", "special.damage *= 1.3;", "+30% right-click special damage.",
                UpgradeRarity.Rare, Mod(StatType.SpecialDamage, ModifierType.PercentAdd, 0.3f));
            yield return Tech("HotSwapHolster", "Hot-Swap Holster", "reload.time *= 0.75;", "Reload 25% faster.",
                UpgradeRarity.Common, Mod(StatType.ReloadTime, ModifierType.PercentAdd, -0.25f));

            yield return Imagination("SpeedrunnersNotes", "Speedrunner's Notes",
                "You've done this route a hundred times. Go faster.", "+20% move speed.",
                UpgradeRarity.Rare, 1, Mod(StatType.MoveSpeed, ModifierType.PercentAdd, 0.2f));
            yield return Imagination("GrandpasLuckyDice", "Grandpa's Lucky Dice",
                "He swore the dice remembered him.", "+5% crit chance, critical hits do +50% more.",
                UpgradeRarity.Epic, 2, Mod(StatType.CritChance, ModifierType.Flat, 0.05f), Mod(StatType.CritMultiplier, ModifierType.Flat, 0.5f));
        }

        private static Spec Tech(string file, string name, string code, string desc, UpgradeRarity rarity, params StatModifier[] mods) =>
            new Spec { File = file, Name = name, Line = code, Description = desc, Pool = UpgradePool.Tech, Rarity = rarity, Suspicion = 0, Modifiers = mods };

        private static Spec Imagination(string file, string name, string line, string desc, UpgradeRarity rarity, int suspicion, params StatModifier[] mods) =>
            new Spec { File = file, Name = name, Line = line, Description = desc, Pool = UpgradePool.Imagination, Rarity = rarity, Suspicion = suspicion, Modifiers = mods };

        [MenuItem("Tools/Upgrades/Create Starter Upgrades")]
        private static void BuildMenu()
        {
            List<UpgradeData> all = BuildAll();
            Debug.Log($"[StarterUpgradeBuilder] {all.Count} upgrades in {Folder}:\n- " +
                      string.Join("\n- ", all.Select(u => $"{u.DisplayName} ({u.Pool}, {u.Rarity})")));
        }

        /// <summary>Builds every starter upgrade and returns them (Tech first).</summary>
        public static List<UpgradeData> BuildAll()
        {
            var result = new List<UpgradeData>();
            foreach (Spec spec in Specs())
            {
                var asset = EditorAssetUtil.LoadOrCreate<UpgradeData>($"{Folder}/Upgrade_{spec.File}.asset");
                EditorAssetUtil.Set(asset,
                    ("displayName", spec.Name),
                    ("description", spec.Description),
                    ("codeLine", spec.Line),
                    ("pool", spec.Pool),
                    ("rarity", spec.Rarity),
                    ("suspicionCost", spec.Suspicion),
                    ("effect", UpgradeEffect.None),
                    ("effectValue", 0f),
                    ("effectDuration", 0f));
                SetModifiers(asset, spec.Modifiers);
                result.Add(asset);
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        public static List<UpgradeData> Tech(List<UpgradeData> all) => all.Where(u => u.Pool == UpgradePool.Tech).ToList();
        public static List<UpgradeData> Imagination(List<UpgradeData> all) => all.Where(u => u.Pool == UpgradePool.Imagination).ToList();

        private static void SetModifiers(UpgradeData asset, StatModifier[] modifiers)
        {
            var so = new SerializedObject(asset);
            SerializedProperty list = EditorAssetUtil.Prop(so, "modifiers");
            list.arraySize = modifiers.Length;
            for (int i = 0; i < modifiers.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("stat").intValue = (int)modifiers[i].stat;
                element.FindPropertyRelative("type").intValue = (int)modifiers[i].type;
                element.FindPropertyRelative("value").floatValue = modifiers[i].value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
