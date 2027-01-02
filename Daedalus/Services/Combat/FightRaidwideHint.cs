namespace Daedalus.Services.Combat;

/// <summary>
/// Minerva's "Minerva.Hints.SecondsUntilRaidwide" (NaN when none), written each frame and read by the healers'
/// raidwide-imminent check.
/// </summary>
public static class FightRaidwideHint
{
    /// <summary>Seconds until the hit; <see cref="float.MaxValue"/> when none is known.</summary>
    public static float SecondsUntil { get; set; } = float.MaxValue;

    /// <summary>NaN and negative values become MaxValue.</summary>
    public static float FromEngine(float seconds) => float.IsNaN(seconds) || seconds < 0f ? float.MaxValue : seconds;

    /// <summary>A hit landing this instant (0) is too late to prepare for.</summary>
    public static bool IsWithin(float secondsUntil, float windowSeconds)
        => !float.IsNaN(secondsUntil) && secondsUntil > 0f && secondsUntil <= windowSeconds;
}
