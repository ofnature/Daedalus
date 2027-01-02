using System.Numerics;

namespace Daedalus.Services.Positional.Navigation;

public enum MovementIntent
{
    /// <summary>Range-keeping, approach or roam; fully yields to BMR.</summary>
    MaxMelee,

    /// <summary>Flank or rear hop; allowed while BMR only steers, denied in real danger and its regrab cooldown.</summary>
    PositionalArc,
}

public enum MovementOwner
{
    None,
    Daedalus,
    BossMod,
}

public enum MovementSuppression
{
    None,

    BmrDanger,

    BmrNavigating,

    RegrabCooldown,

    RepathInterval,

    PathCommitment,

    DestinationDelta,
}

public readonly record struct MovementArbiterSnapshot(
    MovementOwner Owner,
    MovementSuppression Suppression,
    int ForbiddenZonesCount,
    bool BmrNavigating,
    float NextDamageInSeconds,
    float ForbiddenZoneInSeconds,
    double RegrabCooldownRemainingSeconds,
    double SecondsSinceLastGrant,
    Vector3? BmrNaviTarget,
    MovementIntent LastGrantIntent);
