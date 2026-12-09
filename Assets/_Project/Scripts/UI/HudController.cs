using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The in-game HUD, driven by GameEvents (no scene references to the player or weapons):
    ///   PlayerHealthChanged -> HP bar + "hp = 87/100"
    ///   PlayerDashCooldownChanged -> "dash = 1/2" + recharge bar
    ///   PlayerAmmoChanged -> "ammo = 9/12", "reloading...", or the melee text
    ///   PlayerWeaponChanged -> weapon name
    ///   PlayerSpawned -> the player's PlayerLoadout, for the weapons line: every weapon carried, the one in hand
    ///                    marked, e.g. "[Debugger]  Mantis Butter Knives  // [Q] swap" (PlayerLoadout.LoadoutChanged)
    ///   PlayerAbilityChanged -> cooldowns, charges and timers (PlayerAbilityStatus):
    ///       "special"  -> "special = ready" (bright) / "special = 2.4s" (dim) + a bar that fills, next to the weapon
    ///       "reload"   -> "reloading... 0.6s" on the ammo line + a bar that fills under it
    ///       any other  -> a row under dash, e.g. "flask = 1/1 [E]" (dim at 0), "sandwichvistan = active 1.2s",
    ///                     "bloodhoundsShuffle = ready [Space]"; rows are given out in the order abilities appear
    ///   FloorStarted -> "level 1 // Cyberjunk 2177"
    ///   VitalsTimerChanged -> "vitals = 2:59" at the top centre during the final fight (danger colour + blinking
    ///                         under the warning time); hidden when the timer stops
    ///   BossCopiedUpgrades -> a toast line for a few seconds, e.g. "// ASSIST copied: Ruin Arc, Hot-Swap Holster"
    ///   DialogueStarted / DialogueEnded -> the whole HUD hides while a conversation is open (Hide During Dialogue), so
    ///                    the dialogue box never sits on top of the weapon panel
    /// Bars are RectTransforms whose right anchor is set to the fraction, so they need no sprite.
    /// Every text group sits on a dark see-through panel that sizes itself (built by PlaytestUiBuilder); the vitals
    /// and toast panels are hidden together with their text.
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
        [Tooltip("Shown for melee weapons; {0} = the weapon's name in lower case.")]
        [SerializeField] private string meleeText = "ammo = null; // {0}";
        [SerializeField] private Color normalAmmoColor = Color.white;
        [SerializeField] private Color lowAmmoColor = new Color(1f, 0.35f, 0.35f);

        [Header("Weapons carried")]
        [Tooltip("Every weapon carried, the one in hand marked. Optional.")]
        [SerializeField] private Text weaponsText;
        [Tooltip("{0} = the weapon in hand's name.")]
        [SerializeField] private string currentWeaponFormat = "[{0}]";
        [SerializeField] private string weaponSeparator = "  ";
        [Tooltip("Added when more than one weapon is carried.")]
        [SerializeField] private string swapHint = "  // [Q] swap";
        [SerializeField] private Color otherWeaponColor = new Color(0.55f, 0.55f, 0.55f);

        [Header("Special (weapon in hand)")]
        [SerializeField] private Text specialText;
        [SerializeField] private RectTransform specialFill;
        [SerializeField] private string specialReadyText = "special = ready";
        [Tooltip("{0} = seconds left.")]
        [SerializeField] private string specialCoolingFormat = "special = {0:0.0}s";

        [Header("Reload")]
        [SerializeField] private RectTransform reloadFill;
        [Tooltip("{0} = seconds left.")]
        [SerializeField] private string reloadingFormat = "reloading... {0:0.0}s";

        [Header("Ability rows under dash (flask, upgrade timers)")]
        [Tooltip("One label per row, top to bottom. Rows without an ability are hidden.")]
        [SerializeField] private List<Text> abilityTexts = new List<Text>();
        [Tooltip("The bar fill of each row (same order as the labels).")]
        [SerializeField] private List<RectTransform> abilityFills = new List<RectTransform>();
        [Tooltip("{0} = name, {1} = charges, {2} = max charges.")]
        [SerializeField] private string chargesFormat = "{0} = {1}/{2}";
        [SerializeField] private string readyFormat = "{0} = ready";
        [Tooltip("{0} = name, {1} = seconds left.")]
        [SerializeField] private string coolingFormat = "{0} = {1:0.0}s";
        [Tooltip("{0} = name, {1} = seconds left on the running effect.")]
        [SerializeField] private string activeFormat = "{0} = active {1:0.0}s";
        [Tooltip("Added after a row when the ability has a key, {0} = key.")]
        [SerializeField] private string keyHintFormat = " [{0}]";

        [Header("Cooldown colours")]
        [SerializeField] private Color readyColor = new Color(0.86f, 0.86f, 0.67f);
        [SerializeField] private Color coolingColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Color activeColor = new Color(0.3f, 0.85f, 1f);

        [Header("Level")]
        [SerializeField] private Text levelText;
        [SerializeField] private string levelFormat = "level {0} // {1}";
        /// <summary>What the level line shows (for the smoke test).</summary>
        public string LevelShown { get; private set; } = "";
        [Tooltip("For a floor of a level: {0} level, {1} floor number, {2} level name, {3} floor name.")]
        [SerializeField] private string floorFormat = "level {0}-{1} // {2}: {3}";

        [Header("Suspicion (#36)")]
        [SerializeField] private Text suspicionText;
        [SerializeField] private Game.Meta.SuspicionData suspicion;
        [SerializeField] private string suspicionFormat = "suspicion = {0};";
        [SerializeField] private string suspicionTierFormat = "suspicion = {0};  // tier {1}";

        [Header("Credits (meta currency, kept on death)")]
        [SerializeField] private Text creditsText;
        [SerializeField] private string creditsFormat = "credits = {0};";

        [Header("Vitals timer (final fight)")]
        [SerializeField] private Text vitalsText;
        [Tooltip("The backing panel around the vitals timer; hidden with it. Optional.")]
        [SerializeField] private GameObject vitalsPanel;
        [SerializeField] private string vitalsFormat = "vitals = {0};  // heart rate: stable-ish";
        [SerializeField] private string vitalsExpiredText = "vitals = 0:00;  // flatline";
        [Tooltip("Below this many seconds the timer turns the danger colour and blinks.")]
        [SerializeField, Min(0f)] private float vitalsWarningSeconds = 30f;
        [SerializeField] private Color vitalsColor = Color.white;
        [SerializeField] private Color vitalsWarningColor = new Color(1f, 0.35f, 0.35f);

        [Header("Dialogue")]
        [Tooltip("Hide the whole HUD (this canvas) while a conversation is open.")]
        [SerializeField] private bool hideDuringDialogue = true;

        [Header("Toast (short messages, top centre)")]
        [SerializeField] private Text toastText;
        [Tooltip("The backing panel around the toast; hidden with it. Optional.")]
        [SerializeField] private GameObject toastPanel;
        [SerializeField, Min(0.1f)] private float toastSeconds = 4f;
        [SerializeField] private string copiedFormat = "// ASSIST.copy({0});";
        [SerializeField] private string copiedNothingText = "// ASSIST: \"Nothing here worth copying.\"";

        private float toastHideTime;
        private Canvas hudCanvas;
        private Game.Player.PlayerLoadout loadout;
        private readonly Dictionary<string, int> abilityRows = new Dictionary<string, int>();
        private bool reloadShown;
        private float reloadSecondsLeft;

        private void OnEnable()
        {
            GameEvents.PlayerHealthChanged += HandleHealth;
            GameEvents.PlayerDashCooldownChanged += HandleDash;
            GameEvents.PlayerAmmoChanged += HandleAmmo;
            GameEvents.PlayerWeaponChanged += HandleWeapon;
            GameEvents.FloorStarted += HandleFloor;
            GameEvents.BossCopiedUpgrades += HandleBossCopied;
            GameEvents.VitalsTimerChanged += HandleVitals;
            GameEvents.PlayerAbilityChanged += HandleAbility;
            GameEvents.PlayerSpawned += HandlePlayerSpawned;
            GameEvents.DialogueStarted += HandleDialogueStarted;
            GameEvents.DialogueEnded += HandleDialogueEnded;
            GameEvents.CreditsChanged += HandleCredits;
            GameEvents.SuspicionChanged += HandleSuspicion;
            HandleSuspicion(Game.Meta.RunStats.Current.Suspicion);
            HandleCredits(Game.Meta.SaveSystem.Data.credits, 0);
            SetHudShown(true);
            if (toastText != null)
                toastText.text = "";
            SetToastVisible(false);
            SetVitalsVisible(false);
            SetBarVisible(reloadFill, false);
            SetSpecialVisible(false);
            for (int i = 0; i < abilityTexts.Count; i++)
                SetRowVisible(i, false);
            abilityRows.Clear();
        }

        private void OnDisable()
        {
            GameEvents.PlayerHealthChanged -= HandleHealth;
            GameEvents.PlayerDashCooldownChanged -= HandleDash;
            GameEvents.PlayerAmmoChanged -= HandleAmmo;
            GameEvents.PlayerWeaponChanged -= HandleWeapon;
            GameEvents.FloorStarted -= HandleFloor;
            GameEvents.BossCopiedUpgrades -= HandleBossCopied;
            GameEvents.VitalsTimerChanged -= HandleVitals;
            GameEvents.PlayerAbilityChanged -= HandleAbility;
            GameEvents.PlayerSpawned -= HandlePlayerSpawned;
            GameEvents.DialogueStarted -= HandleDialogueStarted;
            GameEvents.DialogueEnded -= HandleDialogueEnded;
            GameEvents.CreditsChanged -= HandleCredits;
            GameEvents.SuspicionChanged -= HandleSuspicion;
            SetLoadout(null);
        }

        private void HandleSuspicion(int level)
        {
            if (suspicionText == null)
                return;
            int tier = suspicion != null ? suspicion.TierOf(level) : 0;
            suspicionText.text = tier > 0 ? string.Format(suspicionTierFormat, level, tier) : string.Format(suspicionFormat, level);
            suspicionText.color = tier >= 2 ? vitalsWarningColor : readyColor;
        }

        /// <summary>The suspicion line as shown (smoke test).</summary>
        public string SuspicionShown => suspicionText != null ? suspicionText.text : "";

        private void HandleCredits(int total, int delta)
        {
            if (creditsText != null)
                creditsText.text = string.Format(creditsFormat, total);
        }

        // ---------- Dialogue ----------

        private void HandleDialogueStarted(DialogueData _)
        {
            if (hideDuringDialogue)
                SetHudShown(false);
        }

        private void HandleDialogueEnded(DialogueData _) => SetHudShown(true);

        /// <summary>Shows or hides the HUD canvas. The component stays enabled, so it keeps following every event.</summary>
        private void SetHudShown(bool shown)
        {
            if (hudCanvas == null)
                hudCanvas = GetComponent<Canvas>();
            if (hudCanvas != null)
                hudCanvas.enabled = shown;
        }

        /// <summary>True while the HUD is drawn (false during dialogue).</summary>
        public bool IsShown
        {
            get
            {
                Canvas canvas = hudCanvas != null ? hudCanvas : GetComponent<Canvas>();
                return canvas == null || canvas.enabled;
            }
        }

        // ---------- Weapons carried ----------

        private void HandlePlayerSpawned(GameObject player) =>
            SetLoadout(player != null ? player.GetComponent<Game.Player.PlayerLoadout>() : null);

        private void SetLoadout(Game.Player.PlayerLoadout newLoadout)
        {
            if (loadout != null)
                loadout.LoadoutChanged -= RefreshWeapons;
            loadout = newLoadout;
            if (loadout != null)
                loadout.LoadoutChanged += RefreshWeapons;
            RefreshWeapons();
        }

        private void RefreshWeapons()
        {
            if (weaponsText == null)
                return;
            if (loadout == null || loadout.Weapons.Count == 0)
            {
                weaponsText.text = "";
                return;
            }
            var sb = new System.Text.StringBuilder();
            string other = UiTheme.Hex(otherWeaponColor);
            foreach (WeaponData w in loadout.Weapons)
            {
                if (w == null)
                    continue;
                if (sb.Length > 0)
                    sb.Append(weaponSeparator);
                if (w == loadout.CurrentWeapon)
                    sb.Append(string.Format(currentWeaponFormat, w.DisplayName));
                else
                    sb.Append($"<color={other}>{w.DisplayName}</color>");
            }
            if (loadout.Weapons.Count > 1)
                sb.Append($"<color={other}>{swapHint}</color>");
            weaponsText.text = sb.ToString();
        }

        // ---------- Cooldowns, charges, timers ----------

        private void HandleAbility(PlayerAbilityStatus status)
        {
            switch (status.Id)
            {
                case PlayerAbilityStatus.SpecialId: ShowSpecial(status); break;
                case PlayerAbilityStatus.ReloadId: ShowReload(status); break;
                default: ShowRow(status); break;
            }
        }

        private void ShowSpecial(PlayerAbilityStatus status)
        {
            SetSpecialVisible(status.Visible);
            if (!status.Visible)
                return;
            bool ready = status.SecondsLeft <= 0f;
            Color color = ready ? readyColor : coolingColor;
            SetText(specialText, ready ? specialReadyText : string.Format(specialCoolingFormat, status.SecondsLeft), color);
            SetFill(specialFill, ready ? 1f : FilledFraction(status), color);
        }

        private void ShowReload(PlayerAbilityStatus status)
        {
            reloadShown = status.Visible && status.SecondsLeft > 0f;
            reloadSecondsLeft = status.SecondsLeft;
            SetBarVisible(reloadFill, reloadShown);
            if (!reloadShown)
                return;
            SetFill(reloadFill, FilledFraction(status), lowAmmoColor);
            if (ammoText != null)
            {
                ammoText.text = string.Format(reloadingFormat, reloadSecondsLeft);
                ammoText.color = lowAmmoColor;
            }
        }

        private void ShowRow(PlayerAbilityStatus status)
        {
            if (string.IsNullOrEmpty(status.Id))
                return;
            if (!abilityRows.TryGetValue(status.Id, out int row))
            {
                if (!status.Visible || abilityRows.Count >= abilityTexts.Count)
                    return; // never shown, or no free row
                row = abilityRows.Count;
                abilityRows.Add(status.Id, row);
            }
            SetRowVisible(row, status.Visible);
            if (!status.Visible)
                return;

            string text;
            float fill;
            Color color;
            if (status.MaxCharges > 0)
            {
                text = string.Format(chargesFormat, status.Id, status.Charges, status.MaxCharges);
                fill = (float)status.Charges / status.MaxCharges;
                color = status.Charges > 0 ? readyColor : coolingColor;
            }
            else if (status.Active)
            {
                text = string.Format(activeFormat, status.Id, status.SecondsLeft);
                fill = status.TotalSeconds > 0f ? Mathf.Clamp01(status.SecondsLeft / status.TotalSeconds) : 1f; // drains
                color = activeColor;
            }
            else if (status.SecondsLeft > 0f)
            {
                text = string.Format(coolingFormat, status.Id, status.SecondsLeft);
                fill = FilledFraction(status);
                color = coolingColor;
            }
            else
            {
                text = string.Format(readyFormat, status.Id);
                fill = 1f;
                color = readyColor;
            }
            if (!string.IsNullOrEmpty(status.KeyHint))
                text += string.Format(keyHintFormat, status.KeyHint);
            SetText(row < abilityTexts.Count ? abilityTexts[row] : null, text, color);
            SetFill(row < abilityFills.Count ? abilityFills[row] : null, fill, color);
        }

        /// <summary>0 right after use, 1 when ready.</summary>
        private static float FilledFraction(PlayerAbilityStatus status) =>
            status.TotalSeconds > 0f ? Mathf.Clamp01(1f - status.SecondsLeft / status.TotalSeconds) : 1f;

        private void SetSpecialVisible(bool on)
        {
            if (specialText != null)
                specialText.gameObject.SetActive(on);
            SetBarVisible(specialFill, on);
        }

        private void SetRowVisible(int row, bool on)
        {
            if (row < abilityTexts.Count && abilityTexts[row] != null)
                abilityTexts[row].gameObject.SetActive(on);
            if (row < abilityFills.Count)
                SetBarVisible(abilityFills[row], on);
        }

        private void SetToastVisible(bool on)
        {
            if (toastPanel != null)
                toastPanel.SetActive(on);
        }

        private void SetVitalsVisible(bool on)
        {
            if (vitalsText != null)
                vitalsText.gameObject.SetActive(on);
            if (vitalsPanel != null)
                vitalsPanel.SetActive(on);
        }

        /// <summary>Shows or hides a whole bar (the fill's parent is the bar's back).</summary>
        private static void SetBarVisible(RectTransform fill, bool on)
        {
            if (fill == null)
                return;
            GameObject bar = fill.parent != null ? fill.parent.gameObject : fill.gameObject;
            if (bar.activeSelf != on)
                bar.SetActive(on);
        }

        private void HandleVitals(float secondsLeft, float totalSeconds, bool running)
        {
            if (vitalsText == null)
                return;
            SetVitalsVisible(running || secondsLeft <= 0f);
            if (secondsLeft <= 0f)
            {
                vitalsText.text = vitalsExpiredText;
                vitalsText.color = vitalsWarningColor;
                return;
            }
            int total = Mathf.CeilToInt(secondsLeft);
            vitalsText.text = string.Format(vitalsFormat, $"{total / 60}:{total % 60:00}");
            bool warning = secondsLeft <= vitalsWarningSeconds;
            bool blinkOff = warning && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.25f;
            vitalsText.color = warning ? (blinkOff ? vitalsColor : vitalsWarningColor) : vitalsColor;
        }

        private void Update()
        {
            // Unscaled, so a toast still goes away during hit-stop.
            if (toastText != null && toastText.text.Length > 0 && Time.unscaledTime >= toastHideTime)
            {
                toastText.text = "";
                SetToastVisible(false);
            }
        }

        /// <summary>Shows a line at the top of the screen for Toast Seconds.</summary>
        public void ShowToast(string message)
        {
            if (toastText == null)
                return;
            toastText.text = message;
            SetToastVisible(true);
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

        private WeaponData currentWeapon;

        private void HandleAmmo(int current, int magazineSize, bool reloading)
        {
            if (ammoText == null)
                return;
            if (magazineSize <= 0)
            {
                string weaponName = currentWeapon != null ? currentWeapon.DisplayName.ToLowerInvariant() : "melee";
                ammoText.text = string.Format(meleeText, weaponName);
                ammoText.color = normalAmmoColor;
                return;
            }
            if (reloading && reloadShown)
                ammoText.text = string.Format(reloadingFormat, reloadSecondsLeft);
            else
                ammoText.text = reloading ? reloadingText : string.Format(ammoFormat, current, magazineSize);
            ammoText.color = reloading || current <= magazineSize / 4 ? lowAmmoColor : normalAmmoColor;
        }

        private void HandleWeapon(WeaponData weapon)
        {
            if (weapon == null)
                return;
            currentWeapon = weapon;
            if (weapon.Kind == WeaponKind.Melee)
                HandleAmmo(0, 0, false); // the ammo event came first; redo it with the weapon's name
            string special = string.IsNullOrEmpty(weapon.SpecialName) ? "" : $"   [RMB] {weapon.SpecialName}";
            SetText(weaponText, weapon.DisplayName + special);
            RefreshWeapons();
        }

        private void HandleFloor(FloorData floor)
        {
            if (floor == null)
                return;
            LevelShown = floor.FloorNumber > 0 && !string.IsNullOrEmpty(floor.FloorName)
                ? string.Format(floorFormat, floor.LevelNumber, floor.FloorNumber, floor.DisplayName, floor.FloorName)
                : string.Format(levelFormat, floor.LevelNumber, floor.DisplayName);
            SetText(levelText, LevelShown);
        }

        private static void SetFill(RectTransform fill, float fraction)
        {
            if (fill != null)
                fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), fill.anchorMax.y);
        }

        private static void SetFill(RectTransform fill, float fraction, Color color)
        {
            SetFill(fill, fraction);
            if (fill != null && fill.TryGetComponent(out Image image))
                image.color = color;
        }

        private static void SetText(Text text, string value)
        {
            if (text != null)
                text.text = value;
        }

        private static void SetText(Text text, string value, Color color)
        {
            if (text == null)
                return;
            text.text = value;
            text.color = color;
        }
    }
}
