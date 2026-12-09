using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// The Heat modifiers (stretch #9), chosen at the Hub desk (HeatScreen) and saved (SaveData.heat). Every modifier
    /// that's on makes runs harder and adds its credits bonus. Read by the WaveSpawner (enemy HP, extra waves), the
    /// RunManager (damage taken, player stats) and the CreditsAwarder (the bonus). Data/Meta/Heat.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "Heat", menuName = "Unprompted/Heat")]
    public class HeatData : ScriptableObject
    {
        [SerializeField] private List<HeatModifierData> modifiers = new List<HeatModifierData>();
        [Tooltip("The most the bonuses can add up to (1 = +100%).")]
        [SerializeField, Min(0f)] private float maxCreditsBonus = 1f;

        public IReadOnlyList<HeatModifierData> Modifiers => modifiers;

        public static bool IsOn(HeatModifierData m) => m != null && SaveSystem.Data.HasHeat(m.Id);

        /// <summary>Switches a modifier on or off and saves. Returns whether it is on now.</summary>
        public static bool Toggle(HeatModifierData m)
        {
            if (m == null || string.IsNullOrEmpty(m.Id))
                return false;
            bool on = !IsOn(m);
            SaveSystem.Data.SetHeat(m.Id, on);
            SaveSystem.Save();
            return on;
        }

        public IEnumerable<HeatModifierData> Active()
        {
            foreach (HeatModifierData m in modifiers)
                if (IsOn(m))
                    yield return m;
        }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                foreach (HeatModifierData _ in Active())
                    n++;
                return n;
            }
        }

        /// <summary>The total credits bonus of the modifiers that are on (0.35 = +35%), capped.</summary>
        public float CreditsBonus
        {
            get
            {
                float sum = 0f;
                foreach (HeatModifierData m in Active())
                    sum += m.CreditsBonus;
                return Mathf.Min(sum, maxCreditsBonus);
            }
        }

        /// <summary>Credits after the bonus (rounded).</summary>
        public int WithBonus(int credits) => Mathf.RoundToInt(credits * (1f + CreditsBonus));

        public float EnemyHealthMultiplier => Product(HeatEffect.EnemyHealth);
        public float DamageTakenMultiplier => Product(HeatEffect.DamageTaken);

        public int ExtraWaves
        {
            get
            {
                float sum = 0f;
                foreach (HeatModifierData m in Active())
                    if (m.Effect == HeatEffect.ExtraWaves)
                        sum += m.Value;
                return Mathf.Max(0, Mathf.RoundToInt(sum));
            }
        }

        /// <summary>Adds the PlayerStat modifiers that are on to the player's stats (tagged with the modifier).</summary>
        public void ApplyTo(PlayerStats stats)
        {
            if (stats == null)
                return;
            foreach (HeatModifierData m in Active())
                if (m.Effect == HeatEffect.PlayerStat)
                    stats.AddModifier(new StatModifier(m.Stat, m.ModifierType, m.Value, m));
        }

        private float Product(HeatEffect effect)
        {
            float x = 1f;
            foreach (HeatModifierData m in Active())
                if (m.Effect == effect)
                    x *= 1f + m.Value;
            return x;
        }
    }
}
