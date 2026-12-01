using System;
using System.Collections.Generic;
using Game.Core;
using Game.Meta;
using Game.Player;
using UnityEngine;

namespace Game.Upgrades
{
    /// <summary>
    /// One per level scene. Makes pick-1-of-3 offers and applies the pick. See docs/upgrades.md.
    ///
    ///   IReadOnlyList&lt;UpgradeData&gt; choices = manager.CreateOffer(); // 3 weighted by rarity, rerolls reset
    ///   manager.Reroll();                                          // new choices, if RerollsLeft > 0
    ///   manager.Pick(choices[1]);                                  // apply + GameEvents.UpgradePicked
    ///
    /// Picking adds the upgrade's StatModifiers to the player's PlayerStats, then raises
    /// GameEvents.UpgradePicked, and also GameEvents.FragmentCollected for Imagination upgrades.
    /// The pool is the floor's TechUpgrades (+ FragmentUpgrades if includeImagination), from FloorStarted.
    /// Stacking: an upgrade is never offered (and Apply refuses it) once the run holds its MaxStacks copies;
    /// MaxStacks 1 = unique.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        [Tooltip("Used until GameEvents.FloorStarted says which floor this is.")]
        [SerializeField] private FloorData floor;
        [Tooltip("Used when the floor has no upgrades (test scenes).")]
        [SerializeField] private List<UpgradeData> fallbackPool = new List<UpgradeData>();

        [Header("Offers")]
        [SerializeField, Min(1)] private int choicesPerOffer = 3;
        [SerializeField, Min(0)] private int rerollsPerOffer = 1;
        [SerializeField] private RarityWeights rarityWeights = RarityWeights.Default;
        [Tooltip("Playtest: also offer the floor's Imagination upgrades after combat rooms (normally only fragment rooms do).")]
        [SerializeField] private bool includeImagination = true;
        [Tooltip("Imagination upgrades are this much less likely than their rarity alone.")]
        [SerializeField, Range(0f, 1f)] private float imaginationWeightMultiplier = 0.5f;
        [Tooltip("Can a Tech upgrade be offered again after it was taken, up to its Max Stacks? Off = every upgrade is " +
                 "offered once. Imagination ones follow their Max Stacks (1).")]
        [SerializeField] private bool techCanRepeat = true;

        private readonly List<UpgradeData> currentOffer = new List<UpgradeData>();
        private readonly System.Random rng = new System.Random();
        private PlayerStatsHolder player;

        public IReadOnlyList<UpgradeData> CurrentOffer => currentOffer;
        public bool HasOffer => currentOffer.Count > 0;
        public int RerollsLeft { get; private set; }

        /// <summary>Raised whenever the offer changes (new offer, reroll, cleared after a pick).</summary>
        public event Action<IReadOnlyList<UpgradeData>> OfferChanged;

        private void OnEnable()
        {
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
            GameEvents.FloorStarted += HandleFloorStarted;
        }

        private void OnDisable()
        {
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            GameEvents.FloorStarted -= HandleFloorStarted;
        }

        private void HandlePlayerSpawned(GameObject spawned) =>
            player = spawned != null ? spawned.GetComponent<PlayerStatsHolder>() : null;

        private void HandleFloorStarted(FloorData newFloor) => floor = newFloor;

        // ---------- API ----------

        /// <summary>Rolls a new offer (rerolls reset). Returns the choices; empty if the pool is empty.</summary>
        public IReadOnlyList<UpgradeData> CreateOffer()
        {
            RerollsLeft = rerollsPerOffer;
            SetOffer(UpgradeRoller.Roll(Pool(), choicesPerOffer, rarityWeights, rng, Weight));
            return currentOffer;
        }

        /// <summary>Replaces the offer, avoiding the current choices when the pool allows. False if no rerolls left.</summary>
        public bool Reroll()
        {
            if (RerollsLeft <= 0 || !HasOffer)
                return false;
            RerollsLeft--;
            var previous = new HashSet<UpgradeData>(currentOffer);
            List<UpgradeData> fresh = UpgradeRoller.Roll(Pool(), choicesPerOffer, rarityWeights, rng,
                u => previous.Contains(u) ? 0f : Weight(u));
            if (fresh.Count < choicesPerOffer) // small pool: top up with old choices
                fresh.AddRange(UpgradeRoller.Roll(new List<UpgradeData>(previous), choicesPerOffer - fresh.Count, rarityWeights, rng));
            SetOffer(fresh);
            return true;
        }

        /// <summary>Takes one of the current choices: applies it and clears the offer. False if it isn't offered.</summary>
        public bool Pick(UpgradeData upgrade)
        {
            if (upgrade == null || !currentOffer.Contains(upgrade))
                return false;
            Apply(upgrade);
            SetOffer(new List<UpgradeData>());
            return true;
        }

        /// <summary>
        /// Applies an upgrade directly (rewards, debug). Raises the same events as Pick. False (nothing happens) when the
        /// run already holds its Max Stacks copies.
        /// </summary>
        public bool Apply(UpgradeData upgrade)
        {
            if (upgrade == null)
                return false;
            if (RunStats.Current.CountOf(upgrade) >= upgrade.MaxStacks)
            {
                Debug.LogWarning($"[UpgradeManager] '{upgrade.DisplayName}' is already at its max ({upgrade.MaxStacks}).", this);
                return false;
            }
            if (player != null)
                player.Stats.ApplyUpgrade(upgrade);
            else
                Debug.LogWarning($"[UpgradeManager] No player to apply '{upgrade.DisplayName}' to.", this);

            GameEvents.RaiseUpgradePicked(upgrade);
            if (upgrade.Pool == UpgradePool.Imagination)
                GameEvents.RaiseFragmentCollected(upgrade);
            return true;
        }

        /// <summary>Drops the current offer without picking (e.g. the screen was closed).</summary>
        public void ClearOffer() => SetOffer(new List<UpgradeData>());

        // ---------- Testing from the Inspector (right-click the component in Play mode) ----------

        [ContextMenu("Test: Create Offer (logs it)")]
        private void TestCreateOffer()
        {
            CreateOffer();
            LogOffer("Offer");
        }

        [ContextMenu("Test: Reroll (logs it)")]
        private void TestReroll()
        {
            Debug.Log(Reroll() ? "[UpgradeManager] Rerolled." : "[UpgradeManager] No rerolls left (or no offer).", this);
            LogOffer("Offer");
        }

        [ContextMenu("Test: Pick First Choice")]
        private void TestPickFirst()
        {
            if (!HasOffer)
                CreateOffer();
            UpgradeData first = currentOffer[0];
            Pick(first);
            Debug.Log($"[UpgradeManager] Picked {first.DisplayName}.", this);
        }

        private void LogOffer(string label)
        {
            var lines = new List<string>();
            foreach (UpgradeData u in currentOffer)
                lines.Add($"{u.DisplayName} [{u.Rarity}, {u.Pool}]  {u.CodeLine}");
            Debug.Log($"[UpgradeManager] {label} (rerolls left {RerollsLeft}):\n" + string.Join("\n", lines), this);
        }

        // ---------- Pool ----------

        private List<UpgradeData> Pool()
        {
            var pool = new List<UpgradeData>();
            if (floor != null)
            {
                pool.AddRange(floor.TechUpgrades);
                if (includeImagination)
                    pool.AddRange(floor.FragmentUpgrades);
            }
            if (pool.Count == 0)
                pool.AddRange(fallbackPool);
            return pool;
        }

        private float Weight(UpgradeData upgrade)
        {
            int owned = RunStats.Current.CountOf(upgrade);
            if (owned >= upgrade.MaxStacks)
                return 0f; // unique and owned, or at its max
            if (upgrade.Pool == UpgradePool.Imagination)
                return owned > 0 ? 0f : rarityWeights.For(upgrade.Rarity) * imaginationWeightMultiplier;
            if (owned > 0 && !techCanRepeat)
                return 0f;
            return rarityWeights.For(upgrade.Rarity);
        }

        private void SetOffer(List<UpgradeData> offer)
        {
            currentOffer.Clear();
            currentOffer.AddRange(offer);
            OfferChanged?.Invoke(currentOffer);
        }
    }
}
