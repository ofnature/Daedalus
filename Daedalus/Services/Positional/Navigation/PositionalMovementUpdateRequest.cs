using System.Numerics;
using Daedalus.Services.Action;

namespace Daedalus.Services.Positional.Navigation;

public readonly record struct PositionalMovementTarget(
    Vector3 Position,
    float HitboxRadius,
    float RotationRadians,
    bool HasPositionalImmunity);

public readonly record struct PositionalMovementUpdateRequest(
    IPositionalAnticipationProvider? AnticipationProvider,
    PositionalAnticipationContext AnticipationContext,
    Vector3 PlayerPosition,
    float PlayerHitboxRadius,
    PositionalMovementTarget? Target,
    IActionService ActionService,
    bool InCombat,
    /// <summary>Gates the positional flank and rear arcs only.</summary>
    bool EnableMovement = true,
    /// <summary>For instant-GCD jobs (NIN): do not defer movement for animation lock.</summary>
    bool AllowMovementDuringActionLock = false,
    /// <summary>Walk back in to max melee; independent of <see cref="EnableMovement"/>, so it works solo.</summary>
    bool MaintainMaxMelee = false,
    /// <summary>The player's hard target for range-keeping; null falls back to <see cref="Target"/>.</summary>
    PositionalMovementTarget? MaxMeleeTarget = null,
    bool MaxMeleeTargetFollowsPlayer = false,
    /// <summary>Dead-band in yalms around the max-melee stand distance.</summary>
    float VNavFlex = PositionalMovementConstants.DefaultVNavFlexYalms,
    /// <summary>When above 0, stand points sit this far inside the flank/rear boundary instead of the arc centre.</summary>
    float PositionalBoundaryBiasRadians = 0f,
    /// <summary>Ground-targeted dash used instead of walking for a long return; null always walks.</summary>
    Daedalus.Models.Action.ActionDefinition? ReturnGapCloser = null);
