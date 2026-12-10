using System;
using Game.Core;
using Game.Meta;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// Healing flask (the Flask of Mild Sadness upgrade). Charges = the HealCharges stat (0 without the upgrade).
    /// Press Interact (E / gamepad north) to drink one: heals healFraction of max HP. Charges refill when a level
    /// starts (a new player spawns with them full) and when the stat goes up.
    /// Charges go out on GameEvents.PlayerAbilityChanged (Id "flask") once the player has the upgrade.
    /// </summary>
    [RequireComponent(typeof(PlayerStatsHolder), typeof(Health))]
    public class PlayerFlask : MonoBehaviour
    {
        [Tooltip("Player/Interact from the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionReference drinkAction;
        [SerializeField, Range(0f, 1f)] private float healFraction = 0.35f;
        [Tooltip("Seconds between drinks, so one key press can't use two charges.")]
        [SerializeField, Min(0f)] private float drinkCooldown = 0.5f;
        [Tooltip("HUD label.")]
        [SerializeField] private string hudLabel = "flask";
        [SerializeField] private string keyHint = "E";

        private PlayerStatsHolder statsHolder;
        private Health health;
        private InputAction drink;
        private int lastMax;
        private float nextDrinkTime;
        private readonly AbilityStatusSender status = new AbilityStatusSender();

        public int Charges { get; private set; }
        public int MaxCharges => statsHolder != null ? Mathf.Max(0, statsHolder.Stats.GetInt(StatType.HealCharges)) : 0;

        /// <summary>Raised after a drink, with the charges left.</summary>
        public event Action<int> Drank;

        private void Awake()
        {
            statsHolder = GetComponent<PlayerStatsHolder>();
            health = GetComponent<Health>();
            drink = InputLookup.Resolve(drinkAction, "Player/Interact");
        }

        private void OnEnable()
        {
            InputLookup.EnableIfNeeded(drink);
            statsHolder.Stats.Changed += HandleStatsChanged;
        }

        private void OnDisable() => statsHolder.Stats.Changed -= HandleStatsChanged;

        private void Start() => HandleStatsChanged();

        private void HandleStatsChanged()
        {
            int max = MaxCharges;
            if (max > lastMax)
                Charges += max - lastMax; // a new charge comes full
            Charges = Mathf.Clamp(Charges, 0, max);
            lastMax = max;
            SendStatus();
        }

        private void SendStatus() => status.Send(new PlayerAbilityStatus
        {
            Id = hudLabel,
            KeyHint = keyHint,
            Visible = MaxCharges > 0,
            Charges = Charges,
            MaxCharges = MaxCharges,
        });

        private void Update()
        {
            if (InputLookup.Pressed(drink) && !InteractFocus.Taken) // E reads a message or note when one is in range
                TryDrink();
        }

        /// <summary>Drinks a charge if there is one and HP isn't full. Returns true if it did.</summary>
        public bool TryDrink()
        {
            if (Charges <= 0 || health.IsDead || health.Current >= health.Max || PlayerClock.Time < nextDrinkTime)
                return false;
            Charges--;
            nextDrinkTime = PlayerClock.Time + drinkCooldown;
            health.Heal(health.Max * healFraction);
            Drank?.Invoke(Charges);
            SendStatus();
            return true;
        }
    }
}
