using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    public enum MetaUpgradeKind
    {
        Stat,        // adds Value Per Level x level to Stat (as a StatModifier) at the start of every run
        FreeRerolls  // Value Per Level x level extra rerolls for the whole run (used when an offer's own rerolls run out)
    }

    /// <summary>
    /// A permanent upgrade sold at the Hub terminal (Create > Unprompted > Permanent Upgrade, Data/Meta/).
    /// Levels are bought one at a time; Costs has one entry per level (its length is the max level).
    /// The level owned is in the save (SaveData.upgradeLevels, by Id).
    /// </summary>
    [CreateAssetMenu(fileName = "Meta_", menuName = "Unprompted/Permanent Upgrade")]
    public class MetaUpgradeData : ScriptableObject
    {
        [Tooltip("Stable id for the save file. Never change it once players have saves.")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [Tooltip("Shown on the terminal, e.g. maxHP += 10;")]
        [SerializeField] private string codeLine;
        [SerializeField, TextArea(2, 4)] private string description;

        [Header("Effect")]
        [SerializeField] private MetaUpgradeKind kind = MetaUpgradeKind.Stat;
        [SerializeField] private StatType stat = StatType.MaxHealth;
        [SerializeField] private ModifierType modifierType = ModifierType.Flat;
        [Tooltip("Per level owned. E.g. 10 (max HP), 0.05 (+5% damage as PercentAdd), -0.1 (dash cooldown seconds), 1 (reroll).")]
        [SerializeField] private float valuePerLevel = 1f;

        [Header("Cost")]
        [Tooltip("Credits for each level, in order. Its length is the max level.")]
        [SerializeField] private List<int> costs = new List<int> { 50, 100, 200 };

        public string Id => id;
        public string DisplayName => displayName;
        public string CodeLine => codeLine;
        public string Description => description;
        public MetaUpgradeKind Kind => kind;
        public StatType Stat => stat;
        public ModifierType ModifierType => modifierType;
        public float ValuePerLevel => valuePerLevel;
        public int MaxLevel => costs.Count;

        /// <summary>Cost of the next level after 'owned', or -1 when maxed.</summary>
        public int CostOfNext(int owned) => owned >= 0 && owned < costs.Count ? costs[owned] : -1;
    }
}
