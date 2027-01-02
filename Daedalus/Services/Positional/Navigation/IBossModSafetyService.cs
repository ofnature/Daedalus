using System.Numerics;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>Mechanics-engine safety queries. Every member fails open when the engine is unavailable.</summary>
public interface IBossModSafetyService
{
    bool IsAvailable { get; }

    /// <summary>Captures mechanic timers at the start of a movement tick for <see cref="ShouldAbortMovement"/>.</summary>
    void BeginUpdateSnapshot();

    /// <summary>True when a new telegraph appeared since <see cref="BeginUpdateSnapshot"/>.</summary>
    bool ShouldAbortMovement();

    PositionSafety QueryPositionSafety(Vector3 destination, float imminentWindowSeconds = PositionalMovementConstants.DefaultImminentWindowSeconds);

    /// <summary><c>BossMod.Hints.IsDashSafe</c>.</summary>
    bool IsSegmentSafe(Vector3 from, Vector3 to);

    /// <summary>Seconds; <see cref="float.MaxValue"/> when unavailable.</summary>
    float NextDamageInSeconds { get; }

    /// <summary>Seconds; <see cref="float.MaxValue"/> when unavailable.</summary>
    float ForbiddenZoneActivationInSeconds { get; }

    int ForbiddenZonesCount { get; }

    /// <summary><c>BossMod.AI.IsNavigating</c>: the AI has a nav target.</summary>
    bool IsBmrNavigating { get; }

    /// <summary><c>BossMod.AI.NaviTargetPos</c>; for display only.</summary>
    Vector3? BmrNaviTarget { get; }

    /// <summary>Minerva's <c>Minerva.Hints.SecondsUntilRaidwide</c>; <see cref="float.MaxValue"/> when none, always under BossMod.</summary>
    float NextRaidwideInSeconds => float.MaxValue;

    /// <summary>Enemies the fight says never to attack. BossMod publishes none.</summary>
    ulong[] ForbiddenTargets => [];

    /// <summary>Enemies to attack first, best first.</summary>
    ulong[] PriorityTargets => [];

    /// <summary>Minerva's <c>Minerva.ActiveModule</c> type name; always empty under BossMod.</summary>
    string FightModuleName => "";

    /// <summary>Minerva's <c>Minerva.Hints.PullTarget</c>: the boss this toon must pull; 0 for none.</summary>
    ulong PullTargetId => 0;

    /// <summary>
    /// Minerva's <c>Minerva.RequestHold</c>: stop steering for uptime for this many seconds (danger still moves;
    /// 0 releases). False when the engine has no such call.
    /// </summary>
    bool RequestHold(double seconds) => false;

    /// <summary>Minerva's <c>Minerva.Hints.RoleplayActions</c> for quest battles, best first.</summary>
    Daedalus.Rotation.Roleplay.RoleplayRequest[] RoleplayActions => [];
}
