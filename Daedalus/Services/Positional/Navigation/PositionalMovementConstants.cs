namespace Daedalus.Services.Positional.Navigation;

public static class PositionalMovementConstants
{
    /// <summary>Conservative on-foot speed for move-duration budgeting; vNav paths run slower than straight-line speed.</summary>
    public const float MoveSpeedYalmsPerSecond = 5f;

    /// <summary>Move cap when no GCD time is supplied; covers front to rear on a typical boss in one GCD.</summary>
    public const float MaxMoveYalmsPerGcdWindow = 10f;

    /// <summary>Stand-ring offset from target centre.</summary>
    public const float DefaultStandRadiusOffset = 3.5f;

    /// <summary>Melee weaponskill reach between the two hitbox edges.</summary>
    public const float MeleeActionRangeYalms = 3f;

    /// <summary>Margin inside max melee so arrival tolerance and target jitter never drift out of range.</summary>
    public const float MaxMeleeSafetyBufferYalms = 0.5f;

    /// <summary>
    /// Dead-band around the max-melee stand distance when a request supplies no <c>VNavFlex</c>.
    /// Matches the default of <see cref="Daedalus.Config.NavConfig.VNavFlex"/>.
    /// </summary>
    public const float DefaultVNavFlexYalms = 0.5f;

    /// <summary>Distance past the max-melee ring before the return gap closer fires instead of walking.</summary>
    public const float GapCloserMinDistanceYalms = 10f;

    /// <summary>Margin subtracted from <c>GcdRemaining</c> when deciding whether a path finishes before the next GCD.</summary>
    public const float GcdClipBufferSeconds = 0.10f;

    /// <summary>No new positional path starts while animation lock exceeds this.</summary>
    public const float MovementStartMaxAnimationLockSeconds = 0.20f;

    /// <summary>Damage or a zone activating within this many seconds makes a position Imminent.</summary>
    public const float DefaultImminentWindowSeconds = 3f;

    public const float TelegraphAbortEpsilonSeconds = 0.05f;

    /// <summary>Arrival tolerance for positional rear and flank arcs.</summary>
    public const float PositionalArrivalToleranceYalms = 0.35f;

    /// <summary>
    /// Inside the correct arc with boundary camping, drift back to the anchor only past this distance:
    /// above arrival slop, below the 3-4y a knockback leaves at arc centre.
    /// </summary>
    public const float AnchorDriftToleranceYalms = 1.5f;

    /// <summary>
    /// Minimum interval between drift-back moves, so a turning target does not make the toon chase the anchor.
    /// Real flank and rear hops are not gated.
    /// </summary>
    public const float AnchorDriftMinIntervalSeconds = 2.5f;

    /// <summary>
    /// How far a running arc path's destination may move before it is re-issued. Must stay above
    /// <see cref="MinDestinationDeltaYalms"/>, or the arbiter suppresses the replacement and the toon halts mid-hop.
    /// </summary>
    public const float PositionalHoldDestinationToleranceYalms = 1.0f;

    /// <summary>
    /// Danger horizon at which movement yields to BMR. Tighter than <see cref="DefaultImminentWindowSeconds"/>:
    /// it covers BMR's pathfind and reaction latency.
    /// </summary>
    public const float BmrYieldWindowSeconds = 1.5f;

    /// <summary>Base wait after BMR danger clears; BMR needs a few hundred ms to reach its safe spot.</summary>
    public const float BmrRegrabCooldownSeconds = 0.75f;

    /// <summary>Danger returning this soon after a grant doubles the regrab cooldown.</summary>
    public const float BmrRegrabBackoffTriggerSeconds = 2f;

    public const float BmrRegrabCooldownMaxSeconds = 3f;

    /// <summary>BMR counts as steering this long after its AI last had a nav target; the raw signal flickers within ~300ms.</summary>
    public const float BmrSteeringStickySeconds = 3f;

    /// <summary>
    /// Quiet time on BMR's raw nav signal before a max-melee walk-in may go, sticky window or not:
    /// a BMR following nobody never walks the player back in.
    /// </summary>
    public const float BmrWalkInSettleSeconds = 1f;

    /// <summary>Sticky for the cast-hold signal: bridges the ~300ms flicker so a hard cast does not queue mid-dodge.</summary>
    public const float BmrCastHoldStickySeconds = 0.75f;

    /// <summary>Calm after which the escalated regrab cooldown resets to base.</summary>
    public const float BmrRegrabResetCalmSeconds = 5f;

    public const float MinRepathIntervalSeconds = 0.30f;

    /// <summary>An owned path younger than this cannot be replaced; <c>Stop()</c> is never gated.</summary>
    public const float PathCommitmentSeconds = 0.50f;

    /// <summary>Smallest destination change that replaces a running path; above the arrival tolerances.</summary>
    public const float MinDestinationDeltaYalms = 0.75f;

    /// <summary>How long after a grant the destination-delta rule still applies once the path completed.</summary>
    public const float DestinationMemorySeconds = 1.0f;
}
