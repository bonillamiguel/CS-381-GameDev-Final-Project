using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Tools.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Game.Upgrades.EditorTools
{
    /// <summary>
    /// Tools > Upgrades > Create Upgrades. Creates or updates the whole upgrade pool (23: 19 Tech, 4 Imagination)
    /// in Assets/_Project/Data/Upgrades/: the 10 starter upgrades (stat-only) and the #39 ones, Cyberjunk and
    /// Elden Necklace items, some with a special Effect (chain hits, bleed, heal on crit, slow time, hiding,
    /// a healing flask, homing bullets). Effects are run by PlayerUpgradeEffects / PlayerFlask / Projectile homing;
    /// their numbers are the asset's Effect Value / Effect Duration. See docs/upgrades.md.
    /// Every upgrade sets its Max Stacks (.Stacks(n); 1 = unique; Imagination upgrades are always unique).
    /// Tech upgrades show a line of code; Imagination ones a short human line. Safe to run again: only missing
    /// upgrades are created; tuned assets are kept (Reset Assets to Defaults writes the values below).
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
            public UpgradeEffect Effect;
            public float EffectValue, EffectDuration;
            public int MaxStacks;

            /// <summary>How many copies a run can hold (1 = unique). Rules per upgrade: docs/upgrades.md.</summary>
            public Spec Stacks(int max)
            {
                MaxStacks = max;
                return this;
            }

            public Spec With(UpgradeEffect effect, float value, float duration = 0f)
            {
                Effect = effect;
                EffectValue = value;
                EffectDuration = duration;
                return this;
            }
        }

        private static StatModifier Mod(StatType stat, ModifierType type, float value) => new StatModifier(stat, type, value);

        private static IEnumerable<Spec> Specs()
        {
            yield return Tech("GorillaGripArms", "Gorilla Grip Arms", "melee.damage *= 1.3;", "+30% melee damage.",
                UpgradeRarity.Common, Mod(StatType.MeleeDamage, ModifierType.PercentAdd, 0.3f)).Stacks(2);
            yield return Tech("KiroShyOptics", "Kiro-shy Optics", "critChance += 0.10;", "+10% critical hit chance.",
                UpgradeRarity.Rare, Mod(StatType.CritChance, ModifierType.Flat, 0.10f)).Stacks(2);
            yield return Tech("SubdermalBubbleWrap", "Subdermal Bubble Wrap", "maxHP += 15;", "+15 max HP (and heals 15).",
                UpgradeRarity.Common, Mod(StatType.MaxHealth, ModifierType.Flat, 15f)).Stacks(5);
            yield return Tech("OverstretchedTendons", "Overstretched Tendons", "dash.charges += 1;", "+1 dash charge.",
                UpgradeRarity.Rare, Mod(StatType.DashCharges, ModifierType.Flat, 1f)).Stacks(2);
            yield return Tech("NerdtreesFavor", "Nerdtree's Favor", "maxHP += 10; speed *= 1.1;", "+10 max HP and +10% move speed.",
                UpgradeRarity.Rare, Mod(StatType.MaxHealth, ModifierType.Flat, 10f), Mod(StatType.MoveSpeed, ModifierType.PercentAdd, 0.1f)).Stacks(1);
            yield return Tech("RuinArc", "Ruin Arc", "damage *= 1.15;", "+15% damage with everything.",
                UpgradeRarity.Epic, Mod(StatType.Damage, ModifierType.PercentAdd, 0.15f)).Stacks(2);
            yield return Tech("ShardOfTheJarGuy", "Shard of the Jar Guy", "special.damage *= 1.3;", "+30% right-click special damage.",
                UpgradeRarity.Rare, Mod(StatType.SpecialDamage, ModifierType.PercentAdd, 0.3f)).Stacks(2);
            yield return Tech("HotSwapHolster", "Hot-Swap Holster", "reload.time *= 0.75;", "Reload 25% faster.",
                UpgradeRarity.Common, Mod(StatType.ReloadTime, ModifierType.PercentAdd, -0.25f)).Stacks(2);

            // ---------- #39: Cyberjunk 2177 ----------
            yield return Tech("Sandwichvistan", "Sandwichvistan", "if (dashed) Time.scale = 0.5f;",
                SandwichvistanDescription,
                UpgradeRarity.Epic).With(UpgradeEffect.DashSlowTime, 0.5f, 1.5f).Stacks(1);
            yield return Tech("MonoWiFi", "Mono-Wi-Fi", "hit.Chain(targets: 2);",
                "Hits jump to 2 more enemies nearby for half damage. A second copy: 4 enemies.",
                UpgradeRarity.Rare).With(UpgradeEffect.ChainHit, 2f).Stacks(2);
            yield return Tech("SmartishLink", "Smart-ish Link", "bullets.homing += 0.5;",
                "Your bullets curve toward the nearest enemy.",
                UpgradeRarity.Rare, Mod(StatType.ProjectileHoming, ModifierType.Flat, 0.5f)).Stacks(1);
            yield return Tech("OverclockedTriggerFinger", "Overclocked Trigger Finger", "attackSpeed *= 1.2;",
                "+20% attack speed (shots and swings).",
                UpgradeRarity.Common, Mod(StatType.FireRate, ModifierType.PercentAdd, 0.2f)).Stacks(2);
            yield return Tech("DiscountSynapseBooster", "Discount Synapse Booster", "dash.cooldown *= 0.75;",
                "Dash charges come back 25% faster.",
                UpgradeRarity.Common, Mod(StatType.DashCooldown, ModifierType.PercentAdd, -0.25f)).Stacks(2);

            // ---------- #39: Elden Necklace ----------
            yield return Tech("FlaskOfMildSadness", "Flask of Mild Sadness", "flask.charges += 1;",
                "+1 flask charge. Press E to drink: heals 35% of max HP. Refills every level.",
                UpgradeRarity.Common, Mod(StatType.HealCharges, ModifierType.Flat, 1f)).Stacks(3);
            yield return Tech("BloodhoundsShuffle", "Bloodhound's Shuffle", "if (dashed) enemies.Forget(1f);",
                BloodhoundDescription,
                UpgradeRarity.Rare, Mod(StatType.DashDistance, ModifierType.Flat, 0.5f)).With(UpgradeEffect.DashHidden, 0.5f, 1f).Stacks(3);
            yield return Tech("CreeksOfKetchup", "Creeks of Ketchup", "hit.Bleed(4, stacks: 5);",
                KetchupDescription,
                UpgradeRarity.Rare).With(UpgradeEffect.BuildBleed, 5f, 3f).Stacks(1);
            yield return Tech("AssassinsCrimsonSpork", "Assassin's Crimson Spork", "if (crit) hp += 3;",
                "Critical hits heal 3 HP. +5% crit chance.",
                UpgradeRarity.Rare, Mod(StatType.CritChance, ModifierType.Flat, 0.05f)).With(UpgradeEffect.HealOnCrit, 3f).Stacks(2);
            yield return Tech("TwinbladeCoupon", "Twinblade Coupon", "ranged.damage *= 1.25;",
                "+25% ranged damage. Expired, but they took it anyway.",
                UpgradeRarity.Common, Mod(StatType.RangedDamage, ModifierType.PercentAdd, 0.25f)).Stacks(2);
            yield return Tech("GreatRuneOfTheUnemployed", "Great Rune of the Unemployed", "maxHP += 25; knockback *= 1.3;",
                "+25 max HP and +30% knockback.",
                UpgradeRarity.Epic, Mod(StatType.MaxHealth, ModifierType.Flat, 25f), Mod(StatType.Knockback, ModifierType.PercentAdd, 0.3f)).Stacks(1);

            // Script v2: each fragment is a trace a real person left in the archive's files (its line says what it is).
            yield return Imagination("SpeedrunnersNotes", "Speedrunner's Notes",
                FragmentTrace[0].now, "+20% move speed.",
                UpgradeRarity.Rare, 1, Mod(StatType.MoveSpeed, ModifierType.PercentAdd, 0.2f));
            yield return Imagination("GrandpasLuckyDice", "Grandpa's Lucky Dice",
                FragmentTrace[1].now, "+5% crit chance, critical hits do +50% more.",
                UpgradeRarity.Epic, 1, Mod(StatType.CritChance, ModifierType.Flat, 0.05f), Mod(StatType.CritMultiplier, ModifierType.Flat, 0.5f));
            yield return Imagination("MomsFridgeDrawing", "Mom's Fridge Drawing",
                FragmentTrace[2].now, "+20 max HP.",
                UpgradeRarity.Rare, 1, Mod(StatType.MaxHealth, ModifierType.Flat, 20f));
            yield return Imagination("ColdPizzaAt3AM", "Cold Pizza at 3 A.M.",
                FragmentTrace[3].now, "+15% attack speed and +10% move speed.",
                UpgradeRarity.Rare, 1, Mod(StatType.FireRate, ModifierType.PercentAdd, 0.15f), Mod(StatType.MoveSpeed, ModifierType.PercentAdd, 0.1f));
            yield return Imagination("HandDrawnMap", "Hand-Drawn Map",
                FragmentTrace[4].now, "The minimap shows every room of each floor.",
                UpgradeRarity.Rare, 1).With(UpgradeEffect.RevealFloor, 1f);
        }

        /// <summary>
        /// The fragments' card lines (codeLine): what each trace is in the archive (script v2), and the line it had before,
        /// which an existing asset still holding it is moved off once (assets are create-only).
        /// </summary>
        private static readonly (string file, string old, string now)[] FragmentTrace =
        {
            ("SpeedrunnersNotes", "You've done this route a hundred times. Go faster.",
                "A speedrunner's route file, given away for free."),
            ("GrandpasLuckyDice", "He swore the dice remembered him.",
                "A dice-roll mod a player made so their grandpa could play."),
            ("MomsFridgeDrawing", "You drew it in second grade. It's still on the fridge.",
                "A six-legged dragon a kid drew of the game. Their mom scanned it in."),
            ("ColdPizzaAt3AM", "The best code you ever wrote, you wrote at 3 a.m.",
                "A developer's comment in the code: // 3am. cold pizza. ship it."),
            ("HandDrawnMap", "Someone drew every room of this place by hand. For fun.",
                "A player's scanned paper map. Coffee stain on the boss room."),
        };

        /// <summary>Each fragment's asset and the id of his pickup line (docs/story.md, `fragment-&lt;id&gt;`).</summary>
        public static List<(UpgradeData fragment, string lineId)> FragmentPickupLines()
        {
            string[] ids = { "fragment-speedrunners-notes", "fragment-lucky-dice", "fragment-fridge-drawing", "fragment-cold-pizza", "fragment-hand-drawn-map" };
            var list = new List<(UpgradeData, string)>();
            for (int i = 0; i < FragmentTrace.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_{FragmentTrace[i].file}.asset");
                if (asset != null)
                    list.Add((asset, ids[i]));
            }
            return list;
        }

        private const string KetchupDescription = "Hits make enemies bleed: 4 damage a second per stack for 3 s, up to 5 stacks.";
        private const string KetchupDescriptionBefore =
            "Hits make enemies bleed: 4 damage a second per stack for 3 s, up to 5 stacks. A second copy: up to 10.";

        // S19: bosses find you again almost at once, ASSIST never loses you, and chained dashes give less of both effects
        // (PlayerUpgradeEffects' diminishing returns). Two lines on the card with room to spare in any fallback font
        // (~125 characters at most: Cascadia Mono / Courier New fit ~72 a line).
        private const string SandwichvistanDescription =
            "Dashing slows time to half speed for 1.5 s, less if chained. You don't slow down.";
        private const string SandwichvistanDescriptionBefore = "Dashing slows time to half speed for 1.5 s. You don't slow down.";
        private const string BloodhoundDescription =
            "After a dash, enemies lose track of you for 1 s (bosses briefly, ASSIST never); less if chained. +0.5 dash distance. Stacks.";
        private const string BloodhoundDescriptionBefore =
            "After a dash, enemies lose track of you for 1 s. +0.5 dash distance. Each extra copy: +0.5 s, +0.5 distance.";
        /// <summary>The first S19 text (1991d8b, never shipped in a build: three lines in a wide fallback font).</summary>
        private const string BloodhoundDescriptionS19a =
            "After a dash, enemies lose track of you for 1 s (bosses briefly, ASSIST never); less if chained. " +
            "+0.5 dash distance per copy; extra copies +0.5 s.";

        /// <summary>
        /// S12 fix 4: power creep. The S11 run held 31 upgrades with crit, Lucky Dice and homing stacked; the damage
        /// upgrades now stack to 2 (crit chance tops out at 40% instead of 60%), homing and bleed are unique. Existing
        /// assets still at the old Max Stacks are moved once (Inspector tuning since is kept). docs/upgrades.md.
        /// </summary>
        private static readonly (string file, int before, int now)[] StackLimits =
        {
            ("GorillaGripArms", 3, 2), ("KiroShyOptics", 3, 2), ("ShardOfTheJarGuy", 3, 2), ("SmartishLink", 2, 1),
            ("OverclockedTriggerFinger", 3, 2), ("CreeksOfKetchup", 2, 1), ("AssassinsCrimsonSpork", 3, 2),
            ("TwinbladeCoupon", 3, 2),
        };

        private static void MigrateStackLimits()
        {
            foreach (var (file, before, now) in StackLimits)
                EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_{file}.asset"),
                    ("maxStacks", before, now));
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_CreeksOfKetchup.asset"),
                ("description", KetchupDescriptionBefore, KetchupDescription));
            EditorAssetUtil.Migrate(AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_Sandwichvistan.asset"),
                ("description", SandwichvistanDescriptionBefore, SandwichvistanDescription));
            var bloodhound = AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_BloodhoundsShuffle.asset");
            EditorAssetUtil.Migrate(bloodhound, ("description", BloodhoundDescriptionBefore, BloodhoundDescription));
            EditorAssetUtil.Migrate(bloodhound, ("description", BloodhoundDescriptionS19a, BloodhoundDescription));
        }

        /// <summary>One-time migration: an existing fragment asset still showing its old line gets the script v2 one.</summary>
        private static void MoveFragmentLines()
        {
            foreach (var (file, old, now) in FragmentTrace)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>($"{Folder}/Upgrade_{file}.asset");
                if (asset == null || asset.CodeLine != old)
                    continue;
                var so = new SerializedObject(asset);
                so.FindProperty("codeLine").stringValue = now;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static Spec Tech(string file, string name, string code, string desc, UpgradeRarity rarity, params StatModifier[] mods) =>
            new Spec { File = file, Name = name, Line = code, Description = desc, Pool = UpgradePool.Tech, Rarity = rarity, Suspicion = 0, Modifiers = mods };

        private static Spec Imagination(string file, string name, string line, string desc, UpgradeRarity rarity, int suspicion, params StatModifier[] mods) =>
            new Spec { File = file, Name = name, Line = line, Description = desc, Pool = UpgradePool.Imagination, Rarity = rarity, Suspicion = suspicion, Modifiers = mods };

        [MenuItem("Tools/Upgrades/Create Upgrades")]
        private static void BuildMenu()
        {
            List<UpgradeData> all = BuildAll();
            Debug.Log($"[StarterUpgradeBuilder] {all.Count} upgrades in {Folder}:\n- " +
                      string.Join("\n- ", all.Select(u => $"{u.DisplayName} ({u.Pool}, {u.Rarity})")));
        }

        /// <summary>Builds every starter upgrade and returns them (Tech first).</summary>
        public static List<UpgradeData> BuildAll()
        {
            MoveFragmentLines();
            MigrateStackLimits();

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
                    ("effect", spec.Effect),
                    ("effectValue", spec.EffectValue),
                    ("effectDuration", spec.EffectDuration),
                    ("maxStacks", Mathf.Max(1, spec.MaxStacks)));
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
            if (!EditorAssetUtil.MayWrite(asset))
                return; // existing upgrade: keep its (possibly tuned) modifiers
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
