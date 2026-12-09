using System;
using UnityEngine;

namespace Game.Core
{
    public enum RunResult
    {
        Died,
        Won,
        Quit
    }

    /// <summary>
    /// What the HUD shows for one player ability with a cooldown, charges or a running effect
    /// (GameEvents.PlayerAbilityChanged). Raised by the thing that owns the timer, only when what's shown changes.
    /// Id is the row's key and its label in the HUD ("special", "reload", "flask", "sandwichvistan", ...).
    /// </summary>
    public struct PlayerAbilityStatus
    {
        /// <summary>The weapon special in hand (HUD: next to the weapon name).</summary>
        public const string SpecialId = "special";
        /// <summary>The ranged weapon's reload (HUD: the ammo line and a bar under it).</summary>
        public const string ReloadId = "reload";

        public string Id;
        /// <summary>Key to press, shown as "[E]"; empty for none.</summary>
        public string KeyHint;
        /// <summary>False = hide it (no special on this weapon, upgrade not owned, not reloading).</summary>
        public bool Visible;
        /// <summary>Charge-based abilities (the flask). MaxCharges 0 = it has no charges, only a timer.</summary>
        public int Charges, MaxCharges;
        /// <summary>Seconds until ready (or, when Active, until the running effect ends). 0 = ready.</summary>
        public float SecondsLeft, TotalSeconds;
        /// <summary>The effect is running right now (e.g. slow motion); SecondsLeft is the time it has left.</summary>
        public bool Active;

        /// <summary>True if the HUD would show the same thing (times compared to a tenth of a second).</summary>
        public bool LooksLike(PlayerAbilityStatus other) =>
            Id == other.Id && KeyHint == other.KeyHint && Visible == other.Visible && Charges == other.Charges &&
            MaxCharges == other.MaxCharges && Active == other.Active &&
            Mathf.CeilToInt(SecondsLeft * 10f) == Mathf.CeilToInt(other.SecondsLeft * 10f) &&
            Mathf.Approximately(TotalSeconds, other.TotalSeconds);
    }

    /// <summary>
    /// Global events so systems never need references to each other.
    ///
    /// Listen:  void OnEnable()  { GameEvents.RoomCleared += HandleRoomCleared; }
    ///          void OnDisable() { GameEvents.RoomCleared -= HandleRoomCleared; }
    /// Raise:   GameEvents.RaiseRoomCleared(gameObject);
    ///
    /// Always unsubscribe in OnDisable, or a destroyed object keeps getting called.
    /// </summary>
    public static class GameEvents
    {
        // Player
        public static event Action<GameObject> PlayerSpawned;             // player root; RunManager re-applies upgrades here
        public static event Action<DamageInfo, float, float> PlayerDamaged; // hit, current HP, max HP
        public static event Action<float, float> PlayerHealthChanged;     // current HP, max HP (damage, heals, max changes)
        public static event Action PlayerDied;
        public static event Action<int, int, float> PlayerDashCooldownChanged; // charges ready, max charges, next charge progress 0..1 (1 = full)
        public static event Action<int, int, bool> PlayerAmmoChanged;     // rounds in magazine, magazine size (0 = infinite), is reloading
        public static event Action<WeaponData> PlayerWeaponChanged;       // the weapon now in hand (weapon swap)
        public static event Action<WeaponData> PlayerAttacked;            // a shot fired or a melee swing started (SFX, recoil)
        public static event Action<Vector2> PlayerDashed;                 // dash direction (SFX, trails)
        public static event Action<PlayerAbilityStatus> PlayerAbilityChanged; // special cooldown, reload, flask charges, upgrade timers (HUD)

        // Combat
        public static event Action<GameObject, EnemyData> EnemyKilled;    // enemy object (about to be destroyed), its data
        public static event Action<GameObject, DamageInfo> EnemyDamaged;  // enemy object, the hit (hit sounds, hit-stop, shake)

        // Dungeon
        public static event Action<GameObject> RoomEntered;               // room root
        public static event Action<GameObject> RoomCleared;               // room root
        public static event Action<FloorData> FloorStarted;
        public static event Action<FloorData> FloorCompleted;             // the floor is done: its boss is dead, or its exit was taken
        public static event Action<GameObject> FloorExitReached;          // the player stepped on a room floor's exit (the exit object)
        public static event Action<GameObject> BossDefeated;              // boss object (about to be destroyed)
        public static event Action<GameObject, System.Collections.Generic.IReadOnlyList<UpgradeData>> BossCopiedUpgrades; // boss, the player's upgrades it copied (ASSIST phase 2)
        public static event Action<float, float, bool> VitalsTimerChanged; // seconds left, total seconds, running (false = stopped: hide it)
        public static event Action VitalsExpired;                          // the final fight's timer ran out

        // Upgrades and suspicion
        public static event Action<UpgradeData> UpgradePicked;            // tech or imagination
        public static event Action<UpgradeData> FragmentCollected;        // an imagination fragment was taken
        public static event Action<int> SuspicionChanged;                 // new suspicion level for this run

        // Meta
        public static event Action<int, int> CreditsChanged;               // total credits now, change (+ earned, - spent); saved right away

        // Run
        public static event Action<RunResult> RunEnded;

        // Story
        public static event Action<DialogueData> DialogueStarted;          // a conversation opened (gameplay paused)
        public static event Action<DialogueData> DialogueEnded;            // it closed after its last line (gameplay resumes)

        public static void RaisePlayerSpawned(GameObject player) => PlayerSpawned?.Invoke(player);
        public static void RaisePlayerDamaged(DamageInfo info, float current, float max) => PlayerDamaged?.Invoke(info, current, max);
        public static void RaisePlayerHealthChanged(float current, float max) => PlayerHealthChanged?.Invoke(current, max);
        public static void RaisePlayerDied() => PlayerDied?.Invoke();
        public static void RaisePlayerDashCooldownChanged(int ready, int max, float progress) => PlayerDashCooldownChanged?.Invoke(ready, max, progress);
        public static void RaisePlayerAmmoChanged(int current, int magazineSize, bool reloading) => PlayerAmmoChanged?.Invoke(current, magazineSize, reloading);
        public static void RaisePlayerWeaponChanged(WeaponData weapon) => PlayerWeaponChanged?.Invoke(weapon);
        public static void RaisePlayerAttacked(WeaponData weapon) => PlayerAttacked?.Invoke(weapon);
        public static void RaisePlayerDashed(Vector2 direction) => PlayerDashed?.Invoke(direction);
        public static void RaisePlayerAbilityChanged(PlayerAbilityStatus status) => PlayerAbilityChanged?.Invoke(status);
        public static void RaiseEnemyKilled(GameObject enemy, EnemyData data) => EnemyKilled?.Invoke(enemy, data);
        public static void RaiseEnemyDamaged(GameObject enemy, DamageInfo info) => EnemyDamaged?.Invoke(enemy, info);
        public static void RaiseRoomEntered(GameObject room) => RoomEntered?.Invoke(room);
        public static void RaiseRoomCleared(GameObject room) => RoomCleared?.Invoke(room);
        public static void RaiseFloorStarted(FloorData floor) => FloorStarted?.Invoke(floor);
        public static void RaiseFloorCompleted(FloorData floor) => FloorCompleted?.Invoke(floor);
        public static void RaiseFloorExitReached(GameObject exit) => FloorExitReached?.Invoke(exit);
        public static void RaiseBossDefeated(GameObject boss) => BossDefeated?.Invoke(boss);
        public static void RaiseVitalsTimerChanged(float secondsLeft, float totalSeconds, bool running) => VitalsTimerChanged?.Invoke(secondsLeft, totalSeconds, running);
        public static void RaiseVitalsExpired() => VitalsExpired?.Invoke();
        public static void RaiseBossCopiedUpgrades(GameObject boss, System.Collections.Generic.IReadOnlyList<UpgradeData> copied) => BossCopiedUpgrades?.Invoke(boss, copied);
        public static void RaiseUpgradePicked(UpgradeData upgrade) => UpgradePicked?.Invoke(upgrade);
        public static void RaiseFragmentCollected(UpgradeData upgrade) => FragmentCollected?.Invoke(upgrade);
        public static void RaiseSuspicionChanged(int level) => SuspicionChanged?.Invoke(level);
        public static void RaiseCreditsChanged(int total, int delta) => CreditsChanged?.Invoke(total, delta);
        public static void RaiseRunEnded(RunResult result) => RunEnded?.Invoke(result);
        public static void RaiseDialogueStarted(DialogueData dialogue) => DialogueStarted?.Invoke(dialogue);
        public static void RaiseDialogueEnded(DialogueData dialogue) => DialogueEnded?.Invoke(dialogue);

        /// <summary>
        /// Clears every listener when Play starts. Static events survive between Play sessions when
        /// "Enter Play Mode Options" skips the domain reload, which causes calls on destroyed objects.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearAll()
        {
            PlayerSpawned = null;
            PlayerDamaged = null;
            PlayerHealthChanged = null;
            PlayerDied = null;
            PlayerDashCooldownChanged = null;
            PlayerAmmoChanged = null;
            PlayerWeaponChanged = null;
            PlayerAttacked = null;
            PlayerDashed = null;
            PlayerAbilityChanged = null;
            EnemyKilled = null;
            EnemyDamaged = null;
            RoomEntered = null;
            RoomCleared = null;
            FloorStarted = null;
            FloorCompleted = null;
            FloorExitReached = null;
            BossDefeated = null;
            BossCopiedUpgrades = null;
            VitalsTimerChanged = null;
            VitalsExpired = null;
            UpgradePicked = null;
            FragmentCollected = null;
            SuspicionChanged = null;
            CreditsChanged = null;
            RunEnded = null;
            DialogueStarted = null;
            DialogueEnded = null;
        }
    }
}
