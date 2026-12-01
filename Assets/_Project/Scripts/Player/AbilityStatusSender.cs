using Game.Core;

namespace Game.Player
{
    /// <summary>
    /// Sends one ability's PlayerAbilityStatus on GameEvents.PlayerAbilityChanged, only when what the HUD shows
    /// changes (so calling Send every frame is cheap). Nothing is sent for an ability that was never visible.
    /// One per ability: new AbilityStatusSender(), then sender.Send(status) from Update.
    /// </summary>
    public sealed class AbilityStatusSender
    {
        private PlayerAbilityStatus last;
        private bool sent;

        public void Send(PlayerAbilityStatus status, bool force = false)
        {
            if (!force && (sent ? status.LooksLike(last) : !status.Visible))
                return;
            last = status;
            sent = true;
            GameEvents.RaisePlayerAbilityChanged(status);
        }

        /// <summary>Hides the ability in the HUD (if it was shown).</summary>
        public void Hide(string id)
        {
            if (sent && last.Visible)
                Send(new PlayerAbilityStatus { Id = id, Visible = false });
        }
    }
}
