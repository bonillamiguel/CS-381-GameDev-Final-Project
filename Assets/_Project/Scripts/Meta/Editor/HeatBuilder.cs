using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;


namespace Game.Meta.EditorTools
{
    /// <summary>
    /// Data/Meta/Heat.asset and its modifiers in Data/Meta/Heat/ (stretch #9, docs/meta.md). Create-only like the other
    /// builders: tune the assets in the Inspector, or reset them to these defaults with Tools > Playtest > Reset Assets.
    /// Build Playable Scenes wires the result into the WaveSpawner, RunManager and CreditsAwarder of every level, and the
    /// Hub's HeatScreen.
    /// </summary>
    public static class HeatBuilder
    {
        public const string HeatPath = "Assets/_Project/Data/Meta/Heat.asset";
        public const string ModifierFolder = "Assets/_Project/Data/Meta/Heat";

        public static HeatData Build()
        {
            EditorAssetUtil.EnsureFolder(ModifierFolder);
            MigrateBalance();
            var modifiers = new List<HeatModifierData>
            {
                Modifier("BloatedWeights", "heat-bloated-weights", "Bloated Weights", "enemies.hp *= 1.4;",
                    "Enemies (bosses too) spawn with 40% more HP.", 0.25f, HeatEffect.EnemyHealth, 0.4f),
                Modifier("StrictMode", "heat-strict-mode", "Strict Mode", "damage.taken *= 1.4;",
                    "You take 40% more damage from everything.", 0.3f, HeatEffect.DamageTaken, 0.4f),
                Modifier("ExtraEpoch", "heat-extra-epoch", "Extra Epoch", "waves += 1;",
                    "Every combat room has one more wave.", 0.25f, HeatEffect.ExtraWaves, 1f),
                Modifier("MemoryLeak", "heat-memory-leak", "Memory Leak", "maxHP *= 0.65;",
                    "35% less max HP for the whole run.", 0.3f, HeatEffect.PlayerStat, -0.35f, StatType.MaxHealth, ModifierType.PercentAdd),
                Modifier("Throttled", "heat-throttled", "Throttled", "dash.cooldown += 1;",
                    "The dash takes a full second longer to come back.", 0.2f, HeatEffect.PlayerStat, 1f, StatType.DashCooldown, ModifierType.Flat),
            };
            var heat = EditorAssetUtil.LoadOrCreate<HeatData>(HeatPath);
            EditorAssetUtil.Set(heat, ("modifiers", modifiers), ("maxCreditsBonus", MaxCreditsBonus));
            return heat;
        }

        /// <summary>
        /// S12 fix 5: with all five on, the S11 run felt almost no difference. Each modifier now clearly changes a run, and
        /// pays more (all five: +130%, the cap). Existing assets are moved once, field by field, only while they still hold
        /// the values below (Inspector tuning since is kept). docs/difficulty.md, S12 fix 5.
        /// </summary>
        private const float MaxCreditsBonus = 1.3f;

        private static void MigrateBalance()
        {
            Move("BloatedWeights", ("codeLine", "enemies.hp *= 1.3;", "enemies.hp *= 1.4;"),
                ("description", "Enemies (bosses too) spawn with 30% more HP.", "Enemies (bosses too) spawn with 40% more HP."),
                ("creditsBonus", 0.2f, 0.25f), ("value", 0.3f, 0.4f));
            Move("StrictMode", ("codeLine", "damage.taken *= 1.25;", "damage.taken *= 1.4;"),
                ("description", "You take 25% more damage from everything.", "You take 40% more damage from everything."),
                ("creditsBonus", 0.2f, 0.3f), ("value", 0.25f, 0.4f));
            Move("MemoryLeak", ("codeLine", "maxHP *= 0.8;", "maxHP *= 0.65;"),
                ("description", "20% less max HP for the whole run.", "35% less max HP for the whole run."),
                ("creditsBonus", 0.15f, 0.3f), ("value", -0.2f, -0.35f));
            Move("Throttled", ("codeLine", "dash.cooldown += 0.5;", "dash.cooldown += 1;"),
                ("description", "The dash takes half a second longer to come back.", "The dash takes a full second longer to come back."),
                ("creditsBonus", 0.1f, 0.2f), ("value", 0.5f, 1f));
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<HeatData>(HeatPath), ("maxCreditsBonus", 1f, MaxCreditsBonus));
        }

        private static void Move(string file, params (string field, object old, object now)[] changes) =>
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<HeatModifierData>($"{ModifierFolder}/Heat_{file}.asset"), changes);

        private static HeatModifierData Modifier(string file, string id, string name, string code, string description, float bonus,
                                                 HeatEffect effect, float value, StatType stat = StatType.HealCharges,
                                                 ModifierType type = ModifierType.Flat)
        {
            var asset = EditorAssetUtil.LoadOrCreate<HeatModifierData>($"{ModifierFolder}/Heat_{file}.asset");
            EditorAssetUtil.Set(asset,
                ("id", id), ("displayName", name), ("codeLine", code), ("description", description), ("creditsBonus", bonus),
                ("effect", effect), ("value", value), ("stat", stat), ("modifierType", type));
            return asset;
        }
    }
}
