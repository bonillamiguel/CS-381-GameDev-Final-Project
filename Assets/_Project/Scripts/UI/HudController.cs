using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The in-game HUD, driven only by GameEvents (no references to the player or weapons):
    ///   PlayerHealthChanged -> HP bar + "hp = 87/100"
    ///   PlayerDashCooldownChanged -> "dash = 1/2" + recharge bar
    ///   PlayerAmmoChanged -> "ammo = 9/12", "reloading...", or the melee text
    ///   PlayerWeaponChanged -> weapon name
    ///   FloorStarted -> "level 1 // Cyberjunk 2177"
    ///   BossCopiedUpgrades -> a toast line for a few seconds, e.g. "// ASSIST copied: Ruin Arc, Hot-Swap Holster"
    /// Bars are RectTransforms whose right anchor is set to the fraction, so they need no sprite.
    /// Text formats are serialized so they can be changed without code.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private Text healthText;
        [SerializeField] private string healthFormat = "hp = {0}/{1}";

        [Header("Dash")]
        [SerializeField] private RectTransform dashFill;
        [SerializeField] private Text dashText;
        [SerializeField] private string dashFormat = "dash = {0}/{1}";

        [Header("Weapon")]
        [SerializeField] private Text weaponText;
        [SerializeField] private Text ammoText;
        [SerializeField] private string ammoFormat = "ammo = {0}/{1}";
        [SerializeField] private string reloadingText = "reloading...";
        [SerializeField] private string meleeText = "ammo = null; // knives";
        [SerializeField] private Color normalAmmoColor = Color.white;
        [SerializeField] private Color lowAmmoColor = new Color(1f, 0.35f, 0.35f);

        [Header("Level")]
        [SerializeField] private Text levelText;
        [SerializeField] private string levelFormat = "level {0} // {1}";

        [Header("Toast (short messages, top centre)")]
        [SerializeField] private Text toastText;
        [SerializeField, Min(0.1f)] private float toastSeconds = 4f;
        [SerializeField] private string copiedFormat = "// ASSIST.copy({0});";
        [SerializeField] private string copiedNothingText = "// ASSIST: \"Nothing here worth copying.\"";

        private float toastHideTime;

        private void OnEnable()
        {
            GameEvents.PlayerHealthChanged += HandleHealth;
            GameEvents.PlayerDashCooldownChanged += HandleDash;
            GameEvents.PlayerAmmoChanged += HandleAmmo;
            GameEvents.PlayerWeaponChanged += HandleWeapon;
            GameEvents.FloorStarted += HandleFloor;
            GameEvents.BossCopiedUpgrades += HandleBossCopied;
            if (toastText != null)
                toastText.text = "";
        }

        private void OnDisable()
        {
            GameEvents.PlayerHealthChanged -= HandleHealth;
            GameEvents.PlayerDashCooldownChanged -= HandleDash;
            GameEvents.PlayerAmmoChanged -= HandleAmmo;
            GameEvents.PlayerWeaponChanged -= HandleWeapon;
            GameEvents.FloorStarted -= HandleFloor;
            GameEvents.BossCopiedUpgrades -= HandleBossCopied;
        }

        private void Update()
        {
            // Unscaled, so a toast still goes away during hit-stop.
            if (toastText != null && toastText.text.Length > 0 && Time.unscaledTime >= toastHideTime)
                toastText.text = "";
        }

        /// <summary>Shows a line at the top of the screen for Toast Seconds.</summary>
        public void ShowToast(string message)
        {
            if (toastText == null)
                return;
            toastText.text = message;
            toastHideTime = Time.unscaledTime + toastSeconds;
        }

        private void HandleBossCopied(GameObject boss, System.Collections.Generic.IReadOnlyList<UpgradeData> copied)
        {
            if (copied == null || copied.Count == 0)
            {
                ShowToast(copiedNothingText);
                return;
            }
            var names = new System.Text.StringBuilder();
            foreach (UpgradeData u in copied)
            {
                if (names.Length > 0)
                    names.Append(", ");
                names.Append('"').Append(u.DisplayName).Append('"');
            }
            ShowToast(string.Format(copiedFormat, names));
        }

        private void HandleHealth(float current, float max)
        {
            SetFill(healthFill, max > 0f ? current / max : 0f);
            SetText(healthText, string.Format(healthFormat, Mathf.CeilToInt(current), Mathf.CeilToInt(max)));
        }

        private void HandleDash(int ready, int max, float progress)
        {
            SetFill(dashFill, ready >= max ? 1f : progress);
            SetText(dashText, string.Format(dashFormat, ready, max));
        }

        private void HandleAmmo(int current, int magazineSize, bool reloading)
        {
            if (ammoText == null)
                return;
            if (magazineSize <= 0)
            {
                ammoText.text = meleeText;
                ammoText.color = normalAmmoColor;
                return;
            }
            ammoText.text = reloading ? reloadingText : string.Format(ammoFormat, current, magazineSize);
            ammoText.color = reloading || current <= magazineSize / 4 ? lowAmmoColor : normalAmmoColor;
        }

        private void HandleWeapon(WeaponData weapon)
        {
            if (weapon == null)
                return;
            string special = string.IsNullOrEmpty(weapon.SpecialName) ? "" : $"   [RMB] {weapon.SpecialName}";
            SetText(weaponText, weapon.DisplayName + special);
        }

        private void HandleFloor(FloorData floor)
        {
            if (floor != null)
                SetText(levelText, string.Format(levelFormat, floor.LevelNumber, floor.DisplayName));
        }

        private static void SetFill(RectTransform fill, float fraction)
        {
            if (fill != null)
                fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), fill.anchorMax.y);
        }

        private static void SetText(Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
