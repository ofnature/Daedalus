using System;

namespace Daedalus.Services.Positional;

/// <summary>
/// Positional anchor gate chain, written by the melee rotation each frame for the Nav Control window.
/// Static because rotations read a configuration copy, so instance state would not reach the window.
/// </summary>
public static class PositionalAnchorDiagnostics
{
    public static string JobName = "";
    public static DateTime UpdatedUtc;

    // Gate chain, in evaluation order.
    public static bool CampingSwitchOn;
    public static bool RolloutEnabled;
    public static bool JobToggleOn;
    public static bool AutoMovementOn;
    public static bool HasParty;
    public static bool SingleTargetOk;
    public static int EngagedEnemies;
    public static bool HasTarget;

    public static float BiasDegrees;
    public static string Anticipation = "";
    public static string ServiceState = "";

    public static bool IsFresh => (DateTime.UtcNow - UpdatedUtc).TotalSeconds < 2.0;

    public static bool AnchorLive =>
        CampingSwitchOn && RolloutEnabled && JobToggleOn
        && AutoMovementOn && HasParty && SingleTargetOk && HasTarget;

    /// <summary>First failing gate; null when the anchor is live.</summary>
    public static string? BlockedBy =>
        !CampingSwitchOn ? "boundary camping switch is OFF"
        : !RolloutEnabled ? "job not in the anchor rollout yet (NIN/SAM only)"
        : !JobToggleOn ? "job's positional movement toggle is OFF"
        : !AutoMovementOn ? "auto movement master toggle is OFF"
        : !HasParty ? "solo — needs a party or trust allies (by design)"
        : !SingleTargetOk ? $"multi-enemy pull ({EngagedEnemies} engaged)"
        : !HasTarget ? "no target"
        : null;
}
