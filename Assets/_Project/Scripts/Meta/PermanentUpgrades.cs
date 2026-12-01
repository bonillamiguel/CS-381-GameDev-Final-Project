using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// The permanent upgrades the Hub terminal sells (ProgressionData.PermanentUpgrades), with the levels owned in the
    /// active save. The RunManager applies them when the player spawns; the shop buys levels.
    /// </summary>
    public static class PermanentUpgrades
    {
        public static int LevelOf(MetaUpgradeData upgrade) =>
            upgrade == null ? 0 : Mathf.Clamp(SaveSystem.Data.LevelOf(upgrade.Id), 0, upgrade.MaxLevel);

        public static int NextCost(MetaUpgradeData upgrade) => upgrade == null ? -1 : upgrade.CostOfNext(LevelOf(upgrade));

        public static bool CanBuy(MetaUpgradeData upgrade)
        {
            int cost = NextCost(upgrade);
            return cost >= 0 && SaveSystem.Data.credits >= cost;
        }

        /// <summary>Buys the next level: spends the credits and saves. False if maxed or not enough credits.</summary>
        public static bool TryBuy(MetaUpgradeData upgrade)
        {
            if (!CanBuy(upgrade))
                return false;
            int level = LevelOf(upgrade);
            SaveSystem.Data.SetLevel(upgrade.Id, level + 1);
            if (!SaveSystem.TrySpend(upgrade.CostOfNext(level))) // saves
            {
                SaveSystem.Data.SetLevel(upgrade.Id, level);
                return false;
            }
            return true;
        }

        /// <summary>Adds every owned Stat upgrade to the player's stats (source = the upgrade asset).</summary>
        public static void ApplyTo(PlayerStats stats, ProgressionData progression)
        {
            if (stats == null || progression == null)
                return;
            foreach (MetaUpgradeData upgrade in progression.PermanentUpgrades)
            {
                int level = LevelOf(upgrade);
                if (upgrade == null || level <= 0 || upgrade.Kind != MetaUpgradeKind.Stat)
                    continue;
                stats.AddModifier(new StatModifier(upgrade.Stat, upgrade.ModifierType, upgrade.ValuePerLevel * level, upgrade));
            }
        }

        /// <summary>Extra rerolls for a whole run from the FreeRerolls upgrades owned.</summary>
        public static int FreeRerolls(ProgressionData progression)
        {
            int total = 0;
            if (progression != null)
                foreach (MetaUpgradeData upgrade in progression.PermanentUpgrades)
                    if (upgrade != null && upgrade.Kind == MetaUpgradeKind.FreeRerolls)
                        total += Mathf.RoundToInt(upgrade.ValuePerLevel * LevelOf(upgrade));
            return total;
        }
    }
}
