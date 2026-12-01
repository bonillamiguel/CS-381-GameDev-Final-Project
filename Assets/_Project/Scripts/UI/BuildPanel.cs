using System;
using System.Collections.Generic;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.Meta;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The player's build in three columns: weapons carried (the one in hand marked) with their numbers after the
    /// player's stat modifiers, the upgrades owned with stacks, and every PlayerStats value as base -> current
    /// (changed values highlighted).
    ///
    /// Reads everything live, nothing is copied: the player comes from PlayerLocator (GameEvents.PlayerSpawned), the
    /// numbers from its PlayerStatsHolder / PlayerLoadout and each WeaponData, the upgrades from RunStats.Current.
    /// Refreshes itself when enabled and on UpgradePicked / PlayerWeaponChanged / PlayerHealthChanged.
    ///
    /// Reusable: BuildScreen (Tab) hosts one; another screen (e.g. the pause menu, #51) can host its own copy
    /// (PlaytestUiBuilder.BuildBuildPanel) and just switch it on, or call Refresh().
    /// </summary>
    public class BuildPanel : MonoBehaviour
    {
        [SerializeField] private Text weaponsText;
        [SerializeField] private Text upgradesText;
        [Tooltip("Optional second upgrades column: long lists are split between the two.")]
        [SerializeField] private Text upgradesTextRight;
        [SerializeField] private Text statsText;
        [SerializeField] private UiTheme theme;

        [Header("Text")]
        [SerializeField] private string currentMarker = "> ";
        [SerializeField] private string otherMarker = "  ";
        [SerializeField] private string inHandText = "// in hand";
        [SerializeField] private string noPlayerText = "// no player";
        [SerializeField] private string noWeaponsText = "// no weapons";
        [SerializeField] private string noUpgradesText = "// no upgrades yet";
        [SerializeField] private string uniqueText = "unique";
        [SerializeField] private string arrow = " -> ";
        [Tooltip("Upgrade descriptions are cut to their first line and this many characters.")]
        [SerializeField, Min(10)] private int maxDescriptionLength = 70;
        [Tooltip("With more different upgrades than this, the list is split over both upgrade columns.")]
        [SerializeField, Min(1)] private int upgradesPerColumn = 10;

        private static readonly StatType[] AllStats = (StatType[])Enum.GetValues(typeof(StatType));

        private void OnEnable()
        {
            GameEvents.UpgradePicked += HandleUpgrade;
            GameEvents.PlayerWeaponChanged += HandleWeapon;
            GameEvents.PlayerHealthChanged += HandleHealth;
            Refresh();
        }

        private void OnDisable()
        {
            GameEvents.UpgradePicked -= HandleUpgrade;
            GameEvents.PlayerWeaponChanged -= HandleWeapon;
            GameEvents.PlayerHealthChanged -= HandleHealth;
        }

        private void HandleUpgrade(UpgradeData _) => Refresh();
        private void HandleWeapon(WeaponData _) => Refresh();
        private void HandleHealth(float current, float max) => Refresh();

        /// <summary>Re-reads the player, weapons, upgrades and stats.</summary>
        public void Refresh()
        {
            if (theme == null)
                return;
            GameObject player = PlayerLocator.Player;
            PlayerStats stats = player != null && player.TryGetComponent(out PlayerStatsHolder holder) ? holder.Stats : null;
            PlayerLoadout loadout = player != null ? player.GetComponent<PlayerLoadout>() : null;

            if (weaponsText != null)
                weaponsText.text = WeaponsText(loadout, stats);
            List<string> entries = UpgradeEntries();
            int split = upgradesTextRight != null && entries.Count > upgradesPerColumn ? (entries.Count + 1) / 2 : entries.Count;
            if (upgradesText != null)
                upgradesText.text = entries.Count == 0 ? Dim(noUpgradesText) : string.Join("\n", entries.GetRange(0, split));
            if (upgradesTextRight != null)
                upgradesTextRight.text = string.Join("\n", entries.GetRange(split, entries.Count - split));
            if (statsText != null)
                statsText.text = StatsText(stats);
        }

        // ---------- Weapons ----------

        private string WeaponsText(PlayerLoadout loadout, PlayerStats stats)
        {
            if (loadout == null)
                return Dim(noPlayerText);
            if (loadout.Weapons.Count == 0)
                return Dim(noWeaponsText);

            var sb = new StringBuilder();
            foreach (WeaponData w in loadout.Weapons)
            {
                if (w == null)
                    continue;
                bool current = w == loadout.CurrentWeapon;
                string name = current ? Paint(w.DisplayName, theme.function) : Paint(w.DisplayName, theme.text);
                sb.Append(current ? currentMarker : otherMarker).Append(name)
                  .Append(Dim($"  [{w.Kind.ToString().ToLowerInvariant()}]"));
                if (current)
                    sb.Append("  ").Append(Paint(inHandText, theme.comment));
                sb.Append('\n');

                bool melee = w.Kind == WeaponKind.Melee;
                float damageMult = Stat(stats, StatType.Damage) * Stat(stats, melee ? StatType.MeleeDamage : StatType.RangedDamage);
                string burst = !melee && w.BurstCount > 1 ? Dim($" x{w.BurstCount}") : "";
                Line(sb, "damage", Value(w.Damage, w.Damage * damageMult, "0.#") + burst);

                float rate = w.AttacksPerSecond * Stat(stats, StatType.FireRate);
                Line(sb, "rate", Value(w.AttacksPerSecond, rate, "0.##", "/s") +
                                 Dim($"  ({1f / Mathf.Max(0.01f, rate):0.##} s)"));

                if (!melee)
                {
                    string mag = w.MagazineSize > 0 ? Num(w.MagazineSize.ToString()) : Num("inf");
                    string reload = w.MagazineSize > 0
                        ? Dim(", reload ") + Value(w.ReloadTime, w.ReloadTime * Stat(stats, StatType.ReloadTime), "0.##", " s")
                        : "";
                    Line(sb, "ammo", mag + reload);
                }
                else
                {
                    Line(sb, "reach", Num($"{w.MeleeRange:0.#}") + Dim($", combo {w.ComboHits}"));
                }

                if (w.SpecialType != WeaponSpecial.None)
                {
                    float specialMult = Stat(stats, StatType.Damage) * Stat(stats, StatType.SpecialDamage);
                    Line(sb, "special", Paint(string.IsNullOrEmpty(w.SpecialName) ? w.SpecialType.ToString() : w.SpecialName, theme.keyword));
                    Line(sb, "", Value(w.SpecialDamage, w.SpecialDamage * specialMult, "0.#") + Dim(" dmg, ") +
                                 Num($"{w.SpecialCooldown:0.##} s") + Dim(" cooldown"));
                }
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        // ---------- Upgrades ----------

        /// <summary>One entry per different upgrade owned, in the order taken: name + stacks, then the description.</summary>
        private List<string> UpgradeEntries()
        {
            var entries = new List<string>();
            var seen = new HashSet<UpgradeData>();
            foreach (UpgradeData u in RunStats.Current.Upgrades)
            {
                var sb = new StringBuilder();
                if (u == null || !seen.Add(u))
                    continue;
                int count = RunStats.Current.CountOf(u);
                string stacks = u.IsUnique ? uniqueText : $"{count}/{u.MaxStacks}";
                Color nameColor = u.Pool == UpgradePool.Imagination ? theme.stringColor : theme.RarityColor(u.Rarity);
                sb.Append(Paint(u.DisplayName, nameColor)).Append("  ")
                  .Append(Paint(stacks, count >= u.MaxStacks ? theme.function : theme.number));
                string description = ShortDescription(u.Description);
                if (description.Length > 0)
                    sb.Append("\n  ").Append(Paint("// " + description, theme.comment));
                entries.Add(sb.ToString());
            }
            return entries;
        }

        private string ShortDescription(string description)
        {
            if (string.IsNullOrEmpty(description))
                return "";
            string line = description.Split('\n')[0].Trim();
            return line.Length <= maxDescriptionLength ? line : line.Substring(0, maxDescriptionLength - 3).TrimEnd() + "...";
        }

        // ---------- Stats ----------

        private string StatsText(PlayerStats stats)
        {
            if (stats == null)
                return Dim(noPlayerText);
            var sb = new StringBuilder();
            foreach (StatType stat in AllStats)
            {
                float b = stats.GetBase(stat);
                float c = stats.Get(stat);
                bool changed = !Mathf.Approximately(b, c);
                string label = Label(stat);
                if (changed)
                    sb.Append(Paint(label, theme.function)).Append(Dim(" = ")).Append(Dim(FormatStat(stat, b)))
                      .Append(Dim(arrow)).Append(Paint(FormatStat(stat, c), theme.function));
                else
                    sb.Append(Paint(label, theme.text)).Append(Dim(" = ")).Append(Dim(FormatStat(stat, b) + arrow + FormatStat(stat, c)));
                sb.Append('\n');
            }
            return sb.ToString().TrimEnd('\n');
        }

        /// <summary>"maxHealth" from MaxHealth.</summary>
        private static string Label(StatType stat)
        {
            string name = stat.ToString();
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        private static string FormatStat(StatType stat, float value)
        {
            switch (stat)
            {
                case StatType.MaxHealth:
                case StatType.DashCharges:
                case StatType.HealCharges:
                    return Mathf.RoundToInt(value).ToString();
                case StatType.CritChance:
                    return $"{value * 100f:0.#}%";
                case StatType.Damage:
                case StatType.MeleeDamage:
                case StatType.RangedDamage:
                case StatType.SpecialDamage:
                case StatType.CritMultiplier:
                case StatType.FireRate:
                case StatType.ReloadTime:
                case StatType.Knockback:
                    return $"x{value:0.##}";
                case StatType.DashCooldown:
                    return $"{value:0.##} s";
                default:
                    return $"{value:0.##}";
            }
        }

        // ---------- Formatting ----------

        private static float Stat(PlayerStats stats, StatType stat) => stats != null ? stats.Get(stat) : 1f;

        private void Line(StringBuilder sb, string label, string value) =>
            sb.Append("    ").Append(Dim(label.PadRight(8))).Append(value).Append('\n');

        /// <summary>"10" when unchanged, "10 -> 12.5" (highlighted) when a modifier changed it.</summary>
        private string Value(float baseValue, float current, string format, string unit = "")
        {
            if (Mathf.Approximately(baseValue, current))
                return Num(baseValue.ToString(format) + unit);
            return Dim(baseValue.ToString(format) + arrow) + Paint(current.ToString(format) + unit, theme.function);
        }

        private string Num(string s) => Paint(s, theme.number);
        private string Dim(string s) => Paint(s, theme.dimText);
        private static string Paint(string s, Color c) => $"<color={UiTheme.Hex(c)}>{s}</color>";
    }
}
