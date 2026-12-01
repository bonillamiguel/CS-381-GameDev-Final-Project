namespace Game.Meta
{
    /// <summary>
    /// The player's own clock. It runs like game time except during slow motion (GamePause.SetNormalTimeScale,
    /// e.g. the Sandwichvistan upgrade), when it runs faster by 1 / NormalTimeScale, so everything the player does
    /// (movement, dash, fire rate, bursts, swings, reload, special cooldowns, the player's own projectiles, the
    /// camera) keeps its normal real-time speed while enemies, enemy bullets and bosses stay slowed.
    /// Pausing (time scale 0) and hit-stop still stop it, as they stop game time.
    ///
    /// Use it in player scripts instead of UnityEngine.Time:
    ///   PlayerClock.Time           instead of Time.time            (timers: nextFireTime = PlayerClock.Time + interval)
    ///   PlayerClock.DeltaTime      instead of Time.deltaTime
    ///   PlayerClock.FixedDeltaTime instead of Time.fixedDeltaTime
    ///   velocity * PlayerClock.Multiplier for Rigidbody2D velocities (physics steps are in game time)
    /// </summary>
    public static class PlayerClock
    {
        private static float anchorPlayerTime;
        private static float anchorGameTime;

        /// <summary>How much faster than game time the player runs: 1, or 1 / NormalTimeScale in slow motion.</summary>
        public static float Multiplier { get; private set; } = 1f;

        /// <summary>Player time in seconds. Like Time.time, but it doesn't slow down in slow motion.</summary>
        public static float Time => anchorPlayerTime + (UnityEngine.Time.time - anchorGameTime) * Multiplier;

        public static float DeltaTime => UnityEngine.Time.deltaTime * Multiplier;
        public static float FixedDeltaTime => UnityEngine.Time.fixedDeltaTime * Multiplier;

        /// <summary>Called by GamePause when NormalTimeScale changes. Time stays continuous.</summary>
        internal static void SetNormalTimeScale(float normalTimeScale)
        {
            anchorPlayerTime = Time;
            anchorGameTime = UnityEngine.Time.time;
            Multiplier = 1f / UnityEngine.Mathf.Max(0.05f, normalTimeScale);
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            anchorPlayerTime = 0f;
            anchorGameTime = 0f;
            Multiplier = 1f;
        }
    }
}
