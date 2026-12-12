namespace Game.Bosses
{
    /// <summary>
    /// A boss with a second phase. Lets tools (the smoke test, a boss health bar) ask any boss about its
    /// phase without knowing which boss it is.
    /// </summary>
    public interface IPhasedBoss
    {
        bool InPhase2 { get; }
        /// <summary>Fraction of max HP at which phase 2 starts (0..1).</summary>
        float Phase2Threshold { get; }
        /// <summary>S12: what keeps phase 2 from being skipped (the threshold clamp and the invulnerable transition).</summary>
        PhaseGate Gate { get; }
        /// <summary>S12: game seconds the boss stays invulnerable after its phase-2 line ends.</summary>
        float PhaseTransitionSeconds { get; }
    }
}
