namespace Daedalus.Services.Combat;

/// <summary>
/// The boss engine's forecast of the next tankbuster aimed at this character: Minerva's
/// "Minerva.Hints.SecondsUntilTankbusterOnMe" (NaN when none, or when it is aimed at someone else). Written by the
/// plugin each frame; read by the four tanks' proactive mitigation.
///
/// <para>That mitigation knew one source, a fight timeline, so in a fight without one the cooldowns waited for health
/// to drop. The Final Verse (Quantum)'s Spinelash does several times a tank's health to the character in front and
/// has to be met with mitigation already up: the invulnerability is kept for Manifold Lashings 36 seconds later.</para>
/// </summary>
public static class FightTankbusterHint
{
    /// <summary>The window for a timeline's buster, as the tanks have always used it.</summary>
    public const float TimelineLatest = 1.5f, TimelineEarliest = 4f;

    /// <summary>The window for the engine's. Wider at the front: the engine's buster is aimed at this character for
    /// certain, the long cooldowns outlast six seconds, and each press waits for a weave slot.</summary>
    public const float EngineLatest = 1f, EngineEarliest = 6f;

    /// <summary>Seconds until the hit; <see cref="float.MaxValue"/> when none is known.</summary>
    public static float SecondsUntil { get; set; } = float.MaxValue;

    /// <summary>
    /// The engine's "Minerva.Hints.TankCooldownsOnCall": the fight in progress announces every hit that needs a long
    /// cooldown, so the tank keeps them for those and spends none on damage already taken or on a pack.
    /// <para>The Final Verse (Quantum) asks for three in 62 seconds (Spinelash, then two sets of lashes). The Warrior
    /// spent Damnation four seconds into the pull, on two bosses read as a pack, and Rampart at forty; the second
    /// lashes met Rampart alone, and killed him (2026-11-28 17:15).</para>
    /// </summary>
    public static bool CooldownsOnCall { get; set; }

    /// <summary>The engine's answer as stored here: no hit (NaN) and nonsense (negative) are both MaxValue.</summary>
    public static float FromEngine(float seconds) => float.IsNaN(seconds) || seconds < 0f ? float.MaxValue : seconds;

    /// <summary>
    /// The buster to mitigate now, in seconds, or null when there is none to act on yet.
    /// </summary>
    /// <param name="timelineSeconds">The timeline's next buster when it is soon and sure, else null.</param>
    /// <param name="engineSeconds">The engine's, as stored in <see cref="SecondsUntil"/>.</param>
    /// <param name="invulnerabilityDue">The fight wants the invulnerability now: the cooldowns are left alone.</param>
    public static float? Pick(float? timelineSeconds, float engineSeconds, bool invulnerabilityDue)
    {
        if (timelineSeconds is { } t && t >= TimelineLatest && t <= TimelineEarliest)
            return t;
        if (!invulnerabilityDue && !float.IsNaN(engineSeconds) && engineSeconds >= EngineLatest && engineSeconds <= EngineEarliest)
            return engineSeconds;
        return null;
    }

    /// <summary><see cref="Pick"/> with what the plugin has written.</summary>
    /// <param name="timelineSeconds">The timeline's next buster when it is soon and sure, else null.</param>
    /// <param name="invulnerabilityUsable">False when this tank's invulnerability is on cooldown: a hit the fight
    /// wants it for is then met with the cooldowns instead of with nothing.</param>
    public static float? Due(float? timelineSeconds, bool invulnerabilityUsable = true)
        => Pick(timelineSeconds, SecondsUntil, FightInvulnerabilityHint.Due && invulnerabilityUsable);

    /// <summary>Would <see cref="Pick"/> answer with the engine's buster rather than the timeline's?</summary>
    public static bool IsEnginesCall(float? timelineSeconds, float engineSeconds, bool invulnerabilityDue)
        => !(timelineSeconds is { } t && t >= TimelineLatest && t <= TimelineEarliest) && Pick(null, engineSeconds, invulnerabilityDue) != null;

    /// <summary><see cref="IsEnginesCall"/> with what the plugin has written.</summary>
    public static bool EnginesCall(float? timelineSeconds, bool invulnerabilityUsable = true)
        => IsEnginesCall(timelineSeconds, SecondsUntil, FightInvulnerabilityHint.Due && invulnerabilityUsable);
}
