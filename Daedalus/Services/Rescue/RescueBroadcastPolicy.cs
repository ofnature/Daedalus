namespace Daedalus.Services.Rescue;

/// <summary>
/// Sender-side state, read each frame from the toon's own BossMod hints. Only its own hints leave out
/// a tower it is assigned to soak, so a deliberate soaker never broadcasts.
/// </summary>
/// <param name="UnsafeStreakFrames">Consecutive unsafe frames including this one.</param>
/// <param name="ActivationInSeconds">Soonest forbidden-zone activation; MaxValue when none.</param>
/// <param name="DashActive">Mid-dash or forced movement, which settles the position before a pull could.</param>
public readonly record struct RescueBroadcastSituation(
    bool BroadcastEnabled,
    bool SelfAlive,
    bool InCombat,
    bool BossModAvailable,
    bool PositionSafe,
    int UnsafeStreakFrames,
    float ActivationInSeconds,
    bool DashActive);

/// <summary>
/// The "I won't make it" broadcast: BMR normally clears a zone with seconds to spare, so still standing in it
/// inside the panic window is the signal. The reason names the first check that failed.
/// </summary>
public static class RescueBroadcastPolicy
{
    /// <summary>Still unsafe with this long or less to activation means broadcast.</summary>
    public const float PanicSeconds = 2.0f;

    /// <summary>Debounces single-frame hint flicker.</summary>
    public const int MinUnsafeSamples = 3;

    /// <summary>Receivers expire requests by age, so the sender repeats while the condition holds.</summary>
    public const float RebroadcastIntervalSeconds = 0.25f;

    public static (bool Broadcast, string Reason) Decide(in RescueBroadcastSituation s)
    {
        if (!s.BroadcastEnabled)
            return (false, "broadcast disabled for this toon");
        if (!s.SelfAlive)
            return (false, "self dead — raise territory, not rescue");
        if (!s.InCombat)
            return (false, "not in combat");
        if (!s.BossModAvailable)
            return (false, "BossMod unavailable — no timing source");
        if (s.PositionSafe)
            return (false, "position safe");
        if (s.UnsafeStreakFrames < MinUnsafeSamples)
            return (false, $"debouncing ({s.UnsafeStreakFrames}/{MinUnsafeSamples} unsafe frames)");
        if (s.ActivationInSeconds > PanicSeconds)
            return (false, $"{s.ActivationInSeconds:F1}s left — still time to walk out");
        if (s.DashActive)
            return (false, "dashing — the dash resolves the position first");

        return (true, "won't make it — broadcasting");
    }
}
