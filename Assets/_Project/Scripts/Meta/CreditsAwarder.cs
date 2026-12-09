using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// One per level scene. Pays credits into the save the moment they're earned (so they're kept on death):
    /// ProgressionData.CreditsPerRoomCleared on every RoomCleared, CreditsPerBoss on every BossDefeated.
    /// Adds them to RunStats.CreditsEarned for the end screen. SaveSystem raises GameEvents.CreditsChanged (HUD).
    /// Stretch #9: an elite room pays its Bonus Credits on top, and every payment gets the Heat bonus
    /// (HeatData.CreditsBonus of the modifiers chosen at the Hub desk).
    /// </summary>
    public class CreditsAwarder : MonoBehaviour
    {
        [SerializeField] private ProgressionData progression;
        [Tooltip("The Heat modifiers (Data/Meta/Heat): their credits bonus applies to everything paid here.")]
        [SerializeField] private HeatData heat;

        /// <summary>What the last payment came to, after the Heat bonus (smoke test).</summary>
        public int LastPaid { get; private set; }
        public HeatData Heat => heat;
        public ProgressionData Progression => progression;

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

        private void HandleRoomCleared(GameObject room)
        {
            int amount = progression != null ? progression.CreditsPerRoomCleared : 0;
            if (room != null && room.TryGetComponent(out Game.Dungeon.EliteRoom elite))
                amount += elite.BonusCredits;
            Pay(amount);
        }

        private void HandleBossDefeated(GameObject boss) => Pay(progression != null ? progression.CreditsPerBoss : 0);

        private void Pay(int amount)
        {
            if (amount <= 0)
                return;
            if (heat != null)
                amount = heat.WithBonus(amount);
            LastPaid = amount;
            RunStats.Current.CreditsEarned += amount;
            SaveSystem.AddCredits(amount);
        }
    }
}
