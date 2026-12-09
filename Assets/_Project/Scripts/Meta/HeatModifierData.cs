using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>What a Heat modifier changes.</summary>
    public enum HeatEffect
    {
        EnemyHealth = 0,  // spawned enemies (and bosses) get (1 + Value) x max HP
        DamageTaken = 1,  // the player takes (1 + Value) x damage
        ExtraWaves = 2,   // every combat room has Value more waves (rounded)
        PlayerStat = 3,   // a stat modifier on the player (Stat, Modifier Type, Value)
    }

    /// <summary>
    /// One Heat modifier (stretch #9): a harder rule the player can switch on at the Hub desk for a credits bonus.
    /// Listed in a HeatData (Data/Meta/Heat). Create with Create > Unprompted > Heat Modifier.
    /// </summary>
    [CreateAssetMenu(fileName = "Heat_", menuName = "Unprompted/Heat Modifier")]
    public class HeatModifierData : ScriptableObject
    {
        [Tooltip("Stable id for the save, e.g. heat-bloated-weights.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [Tooltip("How the desk shows it, as code, e.g. enemies.hp *= 1.3;")]
        [SerializeField] private string codeLine;
        [SerializeField, TextArea(1, 3)] private string description;
        [Tooltip("Credits bonus while it's on: 0.2 = +20% credits earned in runs.")]
        [SerializeField, Min(0f)] private float creditsBonus = 0.1f;
        [SerializeField] private HeatEffect effect;
        [Tooltip("EnemyHealth / DamageTaken: the extra fraction (0.3 = +30%). ExtraWaves: how many. PlayerStat: the modifier's value.")]
        [SerializeField] private float value = 0.25f;
        [Tooltip("PlayerStat only.")]
        [SerializeField] private StatType stat = StatType.HealCharges;
        [Tooltip("PlayerStat only.")]
        [SerializeField] private ModifierType modifierType = ModifierType.Flat;

        public string Id => id;
        public string DisplayName => displayName;
        public string CodeLine => codeLine;
        public string Description => description;
        public float CreditsBonus => creditsBonus;
        public HeatEffect Effect => effect;
        public float Value => value;
        public StatType Stat => stat;
        public ModifierType ModifierType => modifierType;
    }
}
