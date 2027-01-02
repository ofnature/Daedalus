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
    // Gates the positional flank and rear arcs only.
    bool EnableMovement = true,
    // For instant-GCD jobs (NIN): do not defer movement for animation lock.
    bool AllowMovementDuringActionLock = false,
    // Walk back in to max melee; independent of EnableMovement, so it works solo.
    bool MaintainMaxMelee = false,
    // The player's hard target for range-keeping; null falls back to Target.
    PositionalMovementTarget? MaxMeleeTarget = null,
    bool MaxMeleeTargetFollowsPlayer = false,
    // Dead-band in yalms around the max-melee stand distance.
    float VNavFlex = PositionalMovementConstants.DefaultVNavFlexYalms,
    // When above 0, stand points sit this far inside the flank/rear boundary instead of the arc centre.
    float PositionalBoundaryBiasRadians = 0f,
    // Ground-targeted dash used instead of walking for a long return; null always walks.
    Daedalus.Models.Action.ActionDefinition? ReturnGapCloser = null);
