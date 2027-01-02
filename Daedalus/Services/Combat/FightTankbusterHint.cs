namespace Daedalus.Services.Combat;

/// <summary>
/// Minerva's "Minerva.Hints.SecondsUntilTankbusterOnMe" (NaN when none or aimed at someone else), written each frame
/// and read by the tanks' proactive mitigation.
/// </summary>
public static class FightTankbusterHint
{
    /// <summary>Seconds-before-hit window for a timeline buster.</summary>
    public const float TimelineLatest = 1.5f, TimelineEarliest = 4f;

    /// <summary>Wider at the front: the engine's buster is certain to hit this character and each press waits for a weave slot.</summary>
    public const float EngineLatest = 1f, EngineEarliest = 6f;

    /// <summary>Seconds until the hit; <see cref="float.MaxValue"/> when none is known.</summary>
    public static float SecondsUntil { get; set; } = float.MaxValue;

    /// <summary>
    /// Minerva's "Minerva.Hints.TankCooldownsOnCall": the fight announces every hit that needs a long cooldown, so the
    /// tank keeps them for those hits.
    /// </summary>
    public static bool CooldownsOnCall { get; set; }

    /// <summary>NaN and negative values become MaxValue.</summary>
    public static float FromEngine(float seconds) => float.IsNaN(seconds) || seconds < 0f ? float.MaxValue : seconds;

    /// <summary>Seconds to the buster to mitigate now, or null.</summary>
    /// <param name="timelineSeconds">The timeline's next buster when it is soon and sure, else null.</param>
    /// <param name="invulnerabilityDue">When true the cooldowns are left alone.</param>
    public static float? Pick(float? timelineSeconds, float engineSeconds, bool invulnerabilityDue)
    {
        if (timelineSeconds is { } t && t >= TimelineLatest && t <= TimelineEarliest)
            return t;
        if (!invulnerabilityDue && !float.IsNaN(engineSeconds) && engineSeconds >= EngineLatest && engineSeconds <= EngineEarliest)
            return engineSeconds;
        return null;
    }

    /// <param name="invulnerabilityUsable">False when the invulnerability is on cooldown, so a hit that wants it is
    /// met with the cooldowns instead.</param>
    public static float? Due(float? timelineSeconds, bool invulnerabilityUsable = true)
        => Pick(timelineSeconds, SecondsUntil, FightInvulnerabilityHint.Due && invulnerabilityUsable);

    /// <summary>Would <see cref="Pick"/> answer with the engine's buster rather than the timeline's.</summary>
    public static bool IsEnginesCall(float? timelineSeconds, float engineSeconds, bool invulnerabilityDue)
        => !(timelineSeconds is { } t && t >= TimelineLatest && t <= TimelineEarliest) && Pick(null, engineSeconds, invulnerabilityDue) != null;

    public static bool EnginesCall(float? timelineSeconds, bool invulnerabilityUsable = true)
        => IsEnginesCall(timelineSeconds, SecondsUntil, FightInvulnerabilityHint.Due && invulnerabilityUsable);
}
