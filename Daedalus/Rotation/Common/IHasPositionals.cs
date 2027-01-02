using Daedalus.Services.Positional;

namespace Daedalus.Rotation.Common;

/// <summary>Player's positional state relative to the target, updated once per frame.</summary>
public readonly struct PositionalSnapshot
{
    /// <summary>135 to 225 degrees.</summary>
    public bool IsAtRear { get; init; }

    /// <summary>45 to 135 or 225 to 315 degrees.</summary>
    public bool IsAtFlank { get; init; }

    public bool IsAtFront => !IsAtRear && !IsAtFlank;

    public bool TargetHasImmunity { get; init; }

    /// <summary>Player has a target within melee range.</summary>
    public bool HasTarget { get; init; }

    /// <summary>Positional of the next planned melee action, null when none is required.</summary>
    public PositionalType? RequiredPositional { get; init; }

    /// <summary>
    /// Boundary-camping movement is live for this job. When true, Auto-Manage BMR AI pushes
    /// DesiredPositional=Any so BMR keeps range while Daedalus owns the standing angle.
    /// </summary>
    public bool BoundaryCampingActive { get; init; }
}

/// <summary>Lets UI read a melee rotation's positional without the job-specific context.</summary>
public interface IHasPositionals
{
    PositionalSnapshot Positionals { get; }

    /// <summary>
    /// Side the next positional GCD will want, single-target only. Known before the combo reaches it,
    /// so a mechanics engine can move the character there ahead of the GCD.
    /// </summary>
    PositionalType? AnticipatedPositional => null;
}
