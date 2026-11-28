namespace Daedalus.Services.Combat;

/// <summary>
/// The boss engine's forecast of the next party-wide hit: Minerva's "Minerva.Hints.SecondsUntilRaidwide" (NaN when
/// none). Written by the plugin each frame; read by the healers' "is a raidwide imminent" check.
///
/// <para>That check knew two sources, a fight timeline and a pattern learned from damage already taken. A fight with
/// neither left the healers reacting after the hit: in the Final Verse (Quantum) the Sage cast nothing before Searing
/// Chains in the pull where two of the party died to it, and shielded by chance in the pull where all four lived
/// (2026-11-28). Minerva announces that hit 9.7 seconds ahead.</para>
/// </summary>
public static class FightRaidwideHint
{
    /// <summary>Seconds until the hit; <see cref="float.MaxValue"/> when none is known.</summary>
    public static float SecondsUntil { get; set; } = float.MaxValue;

    /// <summary>The engine's answer as stored here: no hit (NaN) and nonsense (negative) are both MaxValue.</summary>
    public static float FromEngine(float seconds) => float.IsNaN(seconds) || seconds < 0f ? float.MaxValue : seconds;

    /// <summary>Is a hit that far away inside the preparation window? A hit landing this instant is too late to prepare for.</summary>
    public static bool IsWithin(float secondsUntil, float windowSeconds)
        => !float.IsNaN(secondsUntil) && secondsUntil > 0f && secondsUntil <= windowSeconds;
}
