namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Boss-engine hints for Artemis on a Crucible board. Static because rotations read a copy of the configuration,
/// so a value on an instance they never see would freeze.
/// </summary>
public static class CrucibleHints
{
    /// <summary>
    /// Seconds until the next tankbuster on the beastmaster, <see cref="float.MaxValue"/> when none. From Minerva
    /// ("Minerva.Hints.SecondsUntilTankbuster", NaN when none) or the earlier of BossMod's two buster forecasts.
    /// </summary>
    public static float SecondsUntilTankbuster { get; set; } = float.MaxValue;

    /// <summary>0 Standard, 1-3 First to Third Degree while on a board, else 0.</summary>
    public static int Degree { get; set; }

    /// <summary>Gear that hits back when struck (Briar Armor) is held; on a degree the beastmaster then takes the hits.</summary>
    public static bool CounterArmorHeld { get; set; }

    /// <summary>Pauses the autopilot, walker, loop and horn setter; combat is untouched. Not saved.</summary>
    public static bool AutomationPaused { get; set; }

    /// <summary>
    /// Seconds until the next raidwide Snarl's Cover can take, <see cref="float.MaxValue"/> when none or uncoverable.
    /// From Minerva ("Minerva.Hints.SecondsUntilRaidwide" and "NextRaidwideActionId") or BossMod's raidwide forecast.
    /// </summary>
    public static float SecondsUntilRaidwide { get; set; } = float.MaxValue;

    /// <summary>
    /// Beasts a later battle of this board still plans to use, written by the horn setter. Empty off a degree or with no
    /// plan, and every beast is then treated as needed.
    /// </summary>
    public static System.Collections.Generic.IReadOnlyCollection<int> BeastsNeededLater { get; set; } = [];

    /// <summary>True once <see cref="BeastsNeededLater"/> is written for the battle being fought.</summary>
    public static bool BeastsNeededLaterKnown { get; set; }

    /// <summary>
    /// Action id of a tankbuster being cast at the beastmaster, 0 when none. Written by Artemis each frame; trusted only
    /// while <see cref="BusterCastUtc"/> is under a second old.
    /// </summary>
    public static uint BusterCastOnMe { get; set; }

    public static System.DateTime BusterCastUtc { get; set; }

    public static uint BusterCastNow(System.DateTime now)
        => (now - BusterCastUtc).TotalSeconds < 1.0 ? BusterCastOnMe : 0;

    /// <summary>
    /// Enemies casting something to interrupt, from Minerva's "Minerva.Hints.TargetsToInterrupt". Empty off a board or
    /// with another boss engine.
    /// </summary>
    public static System.Collections.Generic.IReadOnlyList<ulong> TargetsToInterrupt { get; set; } = [];

    /// <summary>
    /// Set by Artemis when the Siren's adds are bunched on the hard target, so a Fang may go out; 0 when not. Trusted only
    /// while <see cref="FangAimUtc"/> is under a second old.
    /// </summary>
    public static ulong FangTargetId { get; set; }

    public static System.DateTime FangAimUtc { get; set; }

    public static bool FangReady(System.DateTime now)
        => FangTargetId != 0 && (now - FangAimUtc).TotalSeconds < 1.0;
}
