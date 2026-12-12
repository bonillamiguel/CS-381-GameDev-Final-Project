using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Upgrades;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// S12 fix 6: the smoke test's balance sim. For one boss, estimates how long a low, mid and high upgrade build takes to
    /// kill it, with no Heat and with all five Heat modifiers on. Pure logic over the real assets (the floors' upgrade
    /// pools and pick counts, the player's base stats and weapons, the boss's HP and phase transition, ASSIST's build
    /// scaling, Heat's enemy HP), so it follows every retune. docs/difficulty.md, S12.
    ///
    /// Builds: the picks a run gets by this boss (combat rooms, elite bonus picks, shop buys, fragments, from the floors
    /// and the generator), drawn from each floor's own pool with the game's rarity weights (UpgradeRoller), seeded:
    ///   low  = 60% of the picks, a random card of each offer, half the fragments;
    ///   mid  = all the picks, the card that adds the most damage of each offer;
    ///   high = 135% of the picks (a lucky / shop-heavy run), the best of two offers (a reroll).
    /// Damage per second: the same formulas as PlayerWeapon / PlayerMelee / PlayerSpecial / bleed, with the best weapon the
    /// player holds, times how much of a fight you actually hit (Uptime*). Those were calibrated so the S11 build gives
    /// the S11 kill times (Adam ~20 s, Godrick ~12 s, ASSIST ~10 s): a skilled player's misses and dodging, so they
    /// stand for CalibratedUptime (85%).
    /// S13: each tier is a different player too, hitting PlayerUptime of the time (missing, dodging, repositioning):
    /// low 55%, mid 70%, high 85%; its DPS is the calibrated DPS x PlayerUptime / CalibratedUptime.
    /// Time to kill = (HP + ASSIST's phase-2 copied heal) / effective DPS + the phase transition (the phase-2 line
    /// pauses the game, so it isn't counted).
    /// </summary>
    public sealed class BalanceSim
    {
        // Calibrated on the S11 playthrough (docs/difficulty.md, S12).
        public const float Accuracy = 0.75f;           // ranged shots that land, no homing
        public const float AccuracyPerHoming = 0.3f;   // + per point of homing
        public const float UptimeRanged = 0.5f;
        public const float UptimeMelee = 0.33f;        // closing in on a boss that keeps its distance
        public const float UptimeSpecial = 0.46f;
        public const float UptimeBleed = 0.6f;
        public const float ShopBuysPerRoomFloor = 0.5f; // 55 credits: about one buy every other shop without Heat
        // S13: share of a fight each tier of player spends landing hits; the S11 calibration above is a skilled player's.
        public const float CalibratedUptime = 0.85f;
        public const float LowUptime = 0.55f, MidUptime = 0.70f, HighUptime = 0.85f;

        public static float PlayerUptime(Tier tier) => tier == Tier.Low ? LowUptime : tier == Tier.High ? HighUptime : MidUptime;
        public const int Seeds = 16;

        public enum Tier { Low, Mid, High }

        public struct Inputs
        {
            public List<FloorData> RoomFloors;      // the run's room floors up to this boss, in order
            public int Level;                       // this boss's level
            public PlayerStats BaseStats;           // a copy of the player's base values (no modifiers)
            public List<WeaponData> Weapons;        // the weapons the player holds
            public float FinisherMultiplier;        // PlayerMelee
            public float BleedPerStack;             // PlayerUpgradeEffects
            public RarityWeights Weights;           // UpgradeManager
            public int ElitePicksPerFloor;          // FloorGenerator: elite rooms x bonus picks
            public float FragmentsPerLevel;         // FloorGenerator: fragment rooms + extra chance
            public float BossHealth;                // the boss's EnemyData max HP
            public float TransitionSeconds;         // IPhasedBoss.PhaseTransitionSeconds
            public float FullHeatHealth;            // every EnemyHealth Heat modifier on (e.g. 1.4)
            public System.Func<PlayerStats, int, float> HealthScale; // ASSIST: its HP scale for a build (else null)
            public System.Func<List<UpgradeData>, float, System.Random, float> PhaseHeal; // ASSIST: HP its phase-2 copies heal (build, max HP)
        }

        public struct Result
        {
            public Tier Tier;
            public int Upgrades;
            public float Dps;
            public float Health;
            /// <summary>Of Health: what phase 2's copied heal upgrades add (ASSIST).</summary>
            public float PhaseHeal;
            public float Uptime;
            public float Seconds;
            public float SecondsFullHeat;
        }

        private readonly Inputs input;

        public BalanceSim(Inputs input) => this.input = input;

        /// <summary>Expected Tech picks and fragments by this boss.</summary>
        public (float tech, float fragments) ExpectedPicks()
        {
            float tech = 0f;
            foreach (FloorData f in input.RoomFloors)
                tech += (f.MinRooms + f.MaxRooms) * 0.5f + input.ElitePicksPerFloor + ShopBuysPerRoomFloor;
            return (tech, input.FragmentsPerLevel * input.Level);
        }

        private (int tech, int fragments) PickCounts(Tier tier)
        {
            (float tech, float frags) = ExpectedPicks();
            float pickShare = tier == Tier.Low ? 0.6f : tier == Tier.High ? 1.35f : 1f;
            return (Mathf.RoundToInt(tech * pickShare), Mathf.RoundToInt(frags * (tier == Tier.Low ? 0.5f : 1f)));
        }

        /// <summary>
        /// S14: the max HP a tier's build is expected to have by now (RoomFloors / Level: the floors and levels already
        /// played). Its number of picks, but each card of an offer equally likely: the Run builds take the card that adds
        /// the most damage, which never takes max HP, and a real player sometimes does. No floors yet: the base max HP.
        /// </summary>
        public float ExpectedMaxHealth(Tier tier)
        {
            if (input.RoomFloors == null || input.RoomFloors.Count == 0)
                return StatsOf(new List<UpgradeData>()).Get(StatType.MaxHealth);
            (int techPicks, int fragPicks) = PickCounts(tier);
            float sum = 0f;
            for (int seed = 0; seed < Seeds; seed++)
            {
                var rng = new System.Random(seed * 7919 + (int)tier * 31 + input.Level);
                sum += StatsOf(Build(tier, techPicks, fragPicks, rng, randomCards: true)).Get(StatType.MaxHealth);
            }
            return sum / Seeds;
        }

        public Result Run(Tier tier)
        {
            (int techPicks, int fragPicks) = PickCounts(tier);

            float uptime = PlayerUptime(tier);
            float sumDps = 0f, sumHealth = 0f, sumUpgrades = 0f, sumHeal = 0f;
            for (int seed = 0; seed < Seeds; seed++)
            {
                var rng = new System.Random(seed * 7919 + (int)tier * 31 + input.Level);
                List<UpgradeData> build = Build(tier, techPicks, fragPicks, rng);
                PlayerStats stats = StatsOf(build);
                float dps = EffectiveDps(stats, build) * uptime / CalibratedUptime;
                float scale = input.HealthScale != null ? input.HealthScale(stats, build.Count) : 1f;
                float health = input.BossHealth * scale;
                float heal = input.PhaseHeal != null ? input.PhaseHeal(build, health, rng) : 0f;
                sumDps += dps;
                sumHealth += health + heal;
                sumHeal += heal;
                sumUpgrades += build.Count;
            }
            float avgDps = sumDps / Seeds, avgHealth = sumHealth / Seeds;
            return new Result
            {
                Tier = tier,
                Upgrades = Mathf.RoundToInt(sumUpgrades / Seeds),
                Dps = avgDps,
                Health = avgHealth,
                PhaseHeal = sumHeal / Seeds,
                Uptime = uptime,
                Seconds = avgHealth / Mathf.Max(0.01f, avgDps) + input.TransitionSeconds,
                SecondsFullHeat = avgHealth * input.FullHeatHealth / Mathf.Max(0.01f, avgDps) + input.TransitionSeconds,
            };
        }

        // ---------- Builds ----------

        private List<UpgradeData> Build(Tier tier, int techPicks, int fragPicks, System.Random rng, bool randomCards = false)
        {
            var build = new List<UpgradeData>();
            float total = input.RoomFloors.Sum(f => (f.MinRooms + f.MaxRooms) * 0.5f + input.ElitePicksPerFloor + ShopBuysPerRoomFloor);
            int given = 0;
            for (int i = 0; i < input.RoomFloors.Count; i++)
            {
                FloorData floor = input.RoomFloors[i];
                float share = ((floor.MinRooms + floor.MaxRooms) * 0.5f + input.ElitePicksPerFloor + ShopBuysPerRoomFloor) / Mathf.Max(0.01f, total);
                int picks = i == input.RoomFloors.Count - 1 ? techPicks - given : Mathf.RoundToInt(techPicks * share);
                for (int p = 0; p < picks; p++)
                {
                    UpgradeData pick = Pick(floor.TechUpgrades, build, tier, rng, randomCards);
                    if (pick != null)
                        build.Add(pick);
                }
                given += Mathf.Max(0, picks);
            }
            var fragments = input.RoomFloors.SelectMany(f => f.FragmentUpgrades).Where(u => u != null).Distinct().ToList();
            for (int i = 0; i < fragPicks; i++)
            {
                List<UpgradeData> offer = UpgradeRoller.Roll(fragments, 1, input.Weights, rng, u => build.Contains(u) ? 0f : input.Weights.For(u.Rarity));
                if (offer.Count > 0)
                    build.Add(offer[0]);
            }
            return build;
        }

        private UpgradeData Pick(IReadOnlyList<UpgradeData> pool, List<UpgradeData> build, Tier tier, System.Random rng, bool randomCard = false)
        {
            System.Func<UpgradeData, float> weight = u => build.Count(b => b == u) >= u.MaxStacks ? 0f : input.Weights.For(u.Rarity);
            List<UpgradeData> offer = UpgradeRoller.Roll(pool, 3, input.Weights, rng, weight);
            if (tier == Tier.High)
                offer.AddRange(UpgradeRoller.Roll(pool, 3, input.Weights, rng, u => offer.Contains(u) ? 0f : weight(u)));
            if (offer.Count == 0)
                return null;
            if (tier == Tier.Low || randomCard)
                return offer[rng.Next(offer.Count)];
            UpgradeData best = null;
            float bestDps = float.MinValue;
            foreach (UpgradeData u in offer)
            {
                var with = new List<UpgradeData>(build) { u };
                float dps = EffectiveDps(StatsOf(with), with) + (float)rng.NextDouble() * 0.01f; // ties at random
                if (dps > bestDps)
                {
                    bestDps = dps;
                    best = u;
                }
            }
            return best;
        }

        private PlayerStats StatsOf(List<UpgradeData> build)
        {
            var stats = new PlayerStats();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(input.BaseStats), stats); // base values only

            foreach (UpgradeData u in build)
                stats.ApplyUpgrade(u);
            return stats;
        }

        // ---------- Damage per second (the game's own formulas) ----------

        public float EffectiveDps(PlayerStats s, List<UpgradeData> build)
        {
            float best = 0f;
            foreach (WeaponData w in input.Weapons)
                if (w != null)
                    best = Mathf.Max(best, WeaponDps(w, s));
            float bleedStacks = 0f;
            foreach (UpgradeData u in build)
                if (u.Effect == UpgradeEffect.BuildBleed)
                    bleedStacks += u.EffectValue;
            return best + bleedStacks * input.BleedPerStack * UptimeBleed;
        }

        private float WeaponDps(WeaponData w, PlayerStats s)
        {
            float crit = 1f + Mathf.Clamp01(s.Get(StatType.CritChance)) * Mathf.Max(0f, s.Get(StatType.CritMultiplier) - 1f);
            float main;
            if (w.Kind == WeaponKind.Ranged)
            {
                float perShot = w.Damage * s.Get(StatType.Damage) * s.Get(StatType.RangedDamage) * crit;
                float burstsPerSecond = w.AttacksPerSecond * s.Get(StatType.FireRate);
                int burst = Mathf.Max(1, w.BurstCount);
                float sustained;
                if (w.MagazineSize <= 0)
                    sustained = burstsPerSecond * burst * perShot;
                else
                {
                    float emptyTime = w.MagazineSize / (float)burst / Mathf.Max(0.01f, burstsPerSecond);
                    sustained = w.MagazineSize * perShot / (emptyTime + w.ReloadTime * s.Get(StatType.ReloadTime));
                }
                float accuracy = Mathf.Clamp01(Accuracy + AccuracyPerHoming * s.Get(StatType.ProjectileHoming));
                main = sustained * accuracy * UptimeRanged;
            }
            else
            {
                int hits = Mathf.Max(1, w.ComboHits);
                float combo = hits > 1 ? (hits - 1 + input.FinisherMultiplier) / hits : 1f;
                float perSwing = w.Damage * s.Get(StatType.Damage) * s.Get(StatType.MeleeDamage) * crit * combo;
                main = perSwing * w.AttacksPerSecond * s.Get(StatType.FireRate) * UptimeMelee;
            }
            float special = w.SpecialCooldown > 0f
                ? w.SpecialDamage * s.Get(StatType.Damage) * s.Get(StatType.SpecialDamage) * crit / w.SpecialCooldown * UptimeSpecial
                : 0f;
            return main + special;
        }
    }
}
