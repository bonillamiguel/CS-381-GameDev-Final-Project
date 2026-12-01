using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene. Pays credits into the save the moment they're earned (so they're kept on death):
    /// ProgressionData.CreditsPerRoomCleared on every RoomCleared, CreditsPerBoss on every BossDefeated.
    /// Adds them to RunStats.CreditsEarned for the end screen. SaveSystem raises GameEvents.CreditsChanged (HUD).
    /// </summary>
    public class CreditsAwarder : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;

        private void OnEnable()
        {
            GameEvents.RoomCleared += HandleRoomCleared;
            GameEvents.BossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.RoomCleared -= HandleRoomCleared;
            GameEvents.BossDefeated -= HandleBossDefeated;
        }

        private void HandleRoomCleared(GameObject room) => Pay(progression != null ? progression.CreditsPerRoomCleared : 0);
        private void HandleBossDefeated(GameObject boss) => Pay(progression != null ? progression.CreditsPerBoss : 0);

        private static void Pay(int amount)
        {
            if (amount <= 0)
                return;
            RunStats.Current.CreditsEarned += amount;
            SaveSystem.AddCredits(amount);
        }
    }
}
