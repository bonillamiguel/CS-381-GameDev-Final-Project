using System.Collections.Generic;
using Game.Core;
using Game.Tools.EditorTools;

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
            var modifiers = new List<HeatModifierData>
            {
                Modifier("BloatedWeights", "heat-bloated-weights", "Bloated Weights", "enemies.hp *= 1.3;",
                    "Enemies (bosses too) spawn with 30% more HP.", 0.2f, HeatEffect.EnemyHealth, 0.3f),
                Modifier("StrictMode", "heat-strict-mode", "Strict Mode", "damage.taken *= 1.25;",
                    "You take 25% more damage from everything.", 0.2f, HeatEffect.DamageTaken, 0.25f),
                Modifier("ExtraEpoch", "heat-extra-epoch", "Extra Epoch", "waves += 1;",
                    "Every combat room has one more wave.", 0.25f, HeatEffect.ExtraWaves, 1f),
                Modifier("MemoryLeak", "heat-memory-leak", "Memory Leak", "maxHP *= 0.8;",
                    "20% less max HP for the whole run.", 0.15f, HeatEffect.PlayerStat, -0.2f, StatType.MaxHealth, ModifierType.PercentAdd),
                Modifier("Throttled", "heat-throttled", "Throttled", "dash.cooldown += 0.5;",
                    "The dash takes half a second longer to come back.", 0.1f, HeatEffect.PlayerStat, 0.5f, StatType.DashCooldown, ModifierType.Flat),
            };
            var heat = EditorAssetUtil.LoadOrCreate<HeatData>(HeatPath);
            EditorAssetUtil.Set(heat, ("modifiers", modifiers), ("maxCreditsBonus", 1f));
            return heat;
        }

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
