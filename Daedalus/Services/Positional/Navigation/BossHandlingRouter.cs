using System;
using System.Numerics;
using Daedalus.Config;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>Sends every safety question to the mechanics engine the user picked.</summary>
public sealed class BossHandlingRouter : IBossModSafetyService
{
    private readonly IBossModSafetyService _bossMod;
    private readonly IBossModSafetyService _minerva;
    private readonly Func<BossHandling> _selection;
    private readonly Func<MovementPolling> _movementSelection;

    /// <param name="movementSelection">Which plugin the movement reads go to; null follows the mechanics engine.</param>
    public BossHandlingRouter(
        IBossModSafetyService bossMod, IBossModSafetyService minerva, Func<BossHandling> selection,
        Func<MovementPolling>? movementSelection = null)
    {
        _bossMod = bossMod;
        _minerva = minerva;
        _selection = selection;
        _movementSelection = movementSelection ?? (() => MovementPolling.MechanicsEngine);
    }

    /// <summary>The plugin polled for movement, or null for vnavmesh only.</summary>
    private IBossModSafetyService? Mover => _movementSelection() switch
    {
        MovementPolling.BossMod => _bossMod,
        MovementPolling.Minerva => _minerva,
        MovementPolling.VnavmeshOnly => null,
        _ => Active,
    };

    public string MovementPolledFrom => _movementSelection() switch
    {
        MovementPolling.BossMod => "BossMod Reborn AI",
        MovementPolling.Minerva => "Minerva",
        MovementPolling.VnavmeshOnly => "vnavmesh only",
        _ => Selected == BossHandling.Minerva ? "Minerva (mechanics engine)" : "BossMod Reborn AI (mechanics engine)",
    };

    /// <summary>Read per call: the user may switch mid-session.</summary>
    public BossHandling Selected => _selection();

    /// <summary>
    /// The selected engine even when it is not loaded: it then reports unavailable and consumers fail open,
    /// rather than silently falling back to BossMod.
    /// </summary>
    private IBossModSafetyService Active => Selected == BossHandling.Minerva ? _minerva : _bossMod;

    public bool IsAvailable => Active.IsAvailable;

    public void BeginUpdateSnapshot() => Active.BeginUpdateSnapshot();

    public bool ShouldAbortMovement() => Active.ShouldAbortMovement();

    public PositionSafety QueryPositionSafety(
        Vector3 destination,
        float imminentWindowSeconds = PositionalMovementConstants.DefaultImminentWindowSeconds)
        => Active.QueryPositionSafety(destination, imminentWindowSeconds);

    public bool IsSegmentSafe(Vector3 from, Vector3 to) => Active.IsSegmentSafe(from, to);

    public float NextDamageInSeconds => Active.NextDamageInSeconds;

    public float ForbiddenZoneActivationInSeconds => Active.ForbiddenZoneActivationInSeconds;

    public int ForbiddenZonesCount => Active.ForbiddenZonesCount;

    public float NextRaidwideInSeconds => Active.NextRaidwideInSeconds;

    // Movement reads go to Mover, not the mechanics engine.
    public bool IsBmrNavigating => Mover?.IsBmrNavigating ?? false;

    public Vector3? BmrNaviTarget => Mover?.BmrNaviTarget;

    public ulong[] ForbiddenTargets => Active.ForbiddenTargets;

    public ulong[] PriorityTargets => Active.PriorityTargets;

    public string FightModuleName => Active.FightModuleName;

    public ulong PullTargetId => Active.PullTargetId;

    public bool RequestHold(double seconds) => Active.RequestHold(seconds);

    public Daedalus.Rotation.Roleplay.RoleplayRequest[] RoleplayActions => Active.RoleplayActions;
}
