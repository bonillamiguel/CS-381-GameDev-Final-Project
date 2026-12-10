using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.Combat;
using Game.Core;
using Game.Enemies;
using Game.Hub;
using Game.Meta;
using UnityEngine;

namespace Game.Tools
{
    /// <summary>
    /// The smoke test's Heat checks (stretch #9). In the Hub, before the full run: the desk's heat.config() lists every
    /// modifier, toggling one is saved and shows its credits bonus on the desk, and the multipliers add up. Bloated Weights
    /// and Strict Mode stay on for Level 1's first floor: the player's damage filter, the enemies' HP and the credits paid
    /// are checked there, then every modifier is switched off so the rest of the run plays as before.
    /// </summary>
    public class HeatSmokeChecks
    {
        public const string BloatedWeightsId = "heat-bloated-weights";
        public const string StrictModeId = "heat-strict-mode";
        public const string MemoryLeakId = "heat-memory-leak";

        private readonly Action<bool, string> check;
        private readonly Action<string> log;

        public HeatSmokeChecks(Action<bool, string> check, Action<string> log)
        {
            this.check = check;
            this.log = log;
        }

        private static HeatModifierData Find(HeatData heat, string id) =>
            heat != null ? heat.Modifiers.FirstOrDefault(m => m != null && m.Id == id) : null;

        private static int IndexOf(HeatData heat, string id)
        {
            for (int i = 0; heat != null && i < heat.Modifiers.Count; i++)
                if (heat.Modifiers[i] != null && heat.Modifiers[i].Id == id)
                    return i;
            return -1;
        }

        private static bool SavedOnDisk(string id) =>
            File.Exists(SaveSystem.FilePath) && File.ReadAllText(SaveSystem.FilePath).Contains($"\"{id}\"");

        /// <summary>Hub desk: heat.config() toggles modifiers (saved), the desk shows the bonus. Leaves two on for Level 1.</summary>
        public IEnumerator Hub(HubDirector hub)
        {
            DeskMenu desk = hub != null ? hub.DeskMenu : null;
            if (desk == null || !desk.Open())
            {
                check(false, "heat: the desk menu opens");
                yield break;
            }
            HeatScreen screen = desk.Heat;
            HeatData heat = screen != null ? screen.Heat : null;
            check(heat != null && heat.Modifiers.Count == 5 && heat.Modifiers.All(m => m != null && m.CreditsBonus > 0f),
                $"heat: 5 modifiers, each with a credits bonus ({heat?.Modifiers.Count})");
            if (heat == null)
            {
                desk.Close();
                yield break;
            }
            check(heat.ActiveCount == 0 && desk.HeatLabel.Contains("0 on"), $"heat: nothing on in a new game ('{desk.HeatLabel}')");

            desk.OpenHeat();
            check(desk.HeatOpen && !desk.IsOpen, "desk: heat.config() opens over the desk menu");
            for (int i = 0; i < heat.Modifiers.Count; i++)
            {
                string row = screen.RowText(i);
                check(row.Contains(heat.Modifiers[i].CodeLine) && row.Contains($"+{heat.Modifiers[i].CreditsBonus * 100f:0}%"),
                    $"heat row {i}: its code line and bonus ('{row}')");
            }

            int bloated = IndexOf(heat, BloatedWeightsId);
            bool on = screen.Toggle(bloated);
            check(on && heat.ActiveCount == 1 && Mathf.Approximately(heat.EnemyHealthMultiplier, 1.3f) &&
                  Mathf.Approximately(heat.CreditsBonus, 0.2f) && SaveSystem.Data.HasHeat(BloatedWeightsId) && SavedOnDisk(BloatedWeightsId),
                $"heat: Bloated Weights on, saved, enemies x{heat.EnemyHealthMultiplier}, credits +{heat.CreditsBonus:P0} ('{screen.TotalShown}')");
            check(screen.TotalShown.Contains("+20%"), $"heat: the screen shows the total bonus ('{screen.TotalShown}')");

            int leak = IndexOf(heat, MemoryLeakId);
            screen.Toggle(leak);
            bool leakOn = SaveSystem.Data.HasHeat(MemoryLeakId);
            screen.Toggle(leak);
            check(leakOn && !SaveSystem.Data.HasHeat(MemoryLeakId) && !SavedOnDisk(MemoryLeakId),
                "heat: toggling a modifier twice switches it back off (saved)");

            int strict = IndexOf(heat, StrictModeId);
            screen.Toggle(strict);
            check(heat.ActiveCount == 2 && Mathf.Approximately(heat.DamageTakenMultiplier, 1.25f) &&
                  Mathf.Approximately(heat.CreditsBonus, 0.4f) && heat.WithBonus(10) == 14,
                $"heat: Strict Mode on too, damage taken x{heat.DamageTakenMultiplier}, credits +{heat.CreditsBonus:P0} (10 -> {heat.WithBonus(10)})");

            desk.CloseHeat();
            check(desk.IsOpen && !desk.HeatOpen && desk.HeatLabel.Contains("2 on") && desk.HeatLabel.Contains("+40%"),
                $"desk: back from heat.config(), the desk shows it ('{desk.HeatLabel}')");
            desk.Close();
            log("heat: Bloated Weights and Strict Mode stay on for Level 1's first floor");
            yield return null;
        }

        /// <summary>Level 1, before any upgrade: Strict Mode's damage filter is on the player.</summary>
        public void PlayerFilter(string tag)
        {
            Health health = PlayerLocator.PlayerHealth;
            var filter = health != null ? health.IncomingDamageFilter : null;
            float taken = filter != null ? filter(new DamageInfo(10f, Team.Enemy, null)).Amount : 10f;
            check(Mathf.Approximately(taken, 12.5f), $"{tag} Strict Mode: a 10 damage hit lands as {taken}");
        }

        /// <summary>Level 1's first combat room, first wave: every enemy the spawner placed has Bloated Weights' extra HP.</summary>
        public void EnemyHealth(string tag)
        {
            var spawner = UnityEngine.Object.FindAnyObjectByType<WaveSpawner>();
            HeatData heat = spawner != null ? spawner.Heat : null;
            float mix = spawner != null && spawner.Mix != null ? spawner.Mix.HealthMultiplier : 1f;
            float expected = mix * (heat != null ? heat.EnemyHealthMultiplier : 1f);
            int scaled = 0, total = 0;
            foreach (EnemyBase enemy in UnityEngine.Object.FindObjectsByType<EnemyBase>())
            {
                if (enemy.Data == null || !enemy.TryGetComponent(out Health health) || health.IsDead || enemy.Data.MaxHealth <= 0f)
                    continue;
                total++;
                if (Mathf.Abs(health.Max / enemy.Data.MaxHealth - expected) < 0.01f)
                    scaled++;
            }
            check(spawner != null && Mathf.Abs(spawner.LastHealthMultiplier - expected) < 0.001f && expected > mix && scaled > 0,
                $"{tag} Bloated Weights: enemies spawn with x{expected:0.##} HP (mix x{mix:0.##}; {scaled}/{total} scaled)");
        }

        /// <summary>After a normal combat room: the credits paid include the Heat bonus.</summary>
        public void Paid(string tag)
        {
            var awarder = UnityEngine.Object.FindAnyObjectByType<CreditsAwarder>();
            int basePay = awarder != null && awarder.Progression != null ? awarder.Progression.CreditsPerRoomCleared : 0;
            int expected = awarder != null && awarder.Heat != null ? awarder.Heat.WithBonus(basePay) : basePay;
            check(awarder != null && expected > basePay && awarder.LastPaid == expected,
                $"{tag} the room paid {awarder?.LastPaid} credits ({basePay} + the Heat bonus = {expected})");
        }

        /// <summary>Switches every modifier off (saved), so the rest of the run is unchanged by the Heat checks.</summary>
        public void AllOff(string tag)
        {
            var awarder = UnityEngine.Object.FindAnyObjectByType<CreditsAwarder>();
            HeatData heat = awarder != null ? awarder.Heat : null;
            if (heat == null)
                return;
            foreach (HeatModifierData m in heat.Modifiers)
                if (HeatData.IsOn(m))
                    HeatData.Toggle(m);
            check(heat.ActiveCount == 0 && SaveSystem.Data.heat.Count == 0 && !SavedOnDisk(BloatedWeightsId),
                $"{tag} heat switched off again for the rest of the run");
        }
    }
}
