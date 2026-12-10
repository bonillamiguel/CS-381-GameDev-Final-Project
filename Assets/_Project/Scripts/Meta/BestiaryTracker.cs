using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene: unlocks archive.index entries (BestiaryData) the first time the run meets them, through
    /// GameEvents only: an enemy, elite or boss when the player hits it, it hits the player, or it dies; a fragment when
    /// it's taken. Unlocks are saved straight away.
    /// </summary>
    public class BestiaryTracker : MonoBehaviour
    {
        [SerializeField] private BestiaryData bestiary;

        private readonly List<string> unlockedHere = new List<string>();

        /// <summary>Entries this scene unlocked (ids), for the smoke test.</summary>
        public IReadOnlyList<string> UnlockedHere => unlockedHere;
        public BestiaryData Bestiary => bestiary;

        private void OnEnable()
        {
            GameEvents.EnemyKilled += HandleKilled;
            GameEvents.EnemyDamaged += HandleEnemyDamaged;
            GameEvents.PlayerDamaged += HandlePlayerDamaged;
            GameEvents.BossDefeated += HandleObject;
            GameEvents.FragmentCollected += HandleFragment;
        }

        private void OnDisable()
        {
            GameEvents.EnemyKilled -= HandleKilled;
            GameEvents.EnemyDamaged -= HandleEnemyDamaged;
            GameEvents.PlayerDamaged -= HandlePlayerDamaged;
            GameEvents.BossDefeated -= HandleObject;
            GameEvents.FragmentCollected -= HandleFragment;
        }

        private void HandleKilled(GameObject enemy, EnemyData data) => Unlock(data != null ? data.DisplayName : null);

        private void HandleEnemyDamaged(GameObject enemy, DamageInfo info) => HandleObject(enemy);

        private void HandlePlayerDamaged(DamageInfo info, float current, float max) => HandleObject(info.Source);

        private void HandleFragment(UpgradeData upgrade) => Unlock(upgrade != null ? upgrade.DisplayName : null);

        private void HandleObject(GameObject go)
        {
            if (go == null)
                return;
            var enemy = go.GetComponentInParent<Game.Enemies.EnemyBase>(); // as RunManager names a damage source
            Unlock(enemy != null && enemy.Data != null ? enemy.Data.DisplayName : null);
        }

        /// <summary>Unlocks the entry for this name. True if it was new.</summary>
        public bool Unlock(string key)
        {
            if (bestiary == null || string.IsNullOrEmpty(key))
                return false;
            BestiaryEntryData entry = bestiary.FindByKey(key);
            if (entry == null || !bestiary.Unlock(key))
                return false;
            unlockedHere.Add(entry.Id);
            return true;
        }
    }
}
