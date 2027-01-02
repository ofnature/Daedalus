using System.Numerics;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// A switched-off mechanics engine that reports unavailable. Handed to <see cref="BmrAiConfigService"/> when BossMod
/// is not the selected engine, since that service gates every action on <c>IsAvailable</c>.
/// </summary>
public sealed class InactiveSafetyService : IBossModSafetyService
{
    public static readonly InactiveSafetyService Instance = new();

    public bool IsAvailable => false;

    public void BeginUpdateSnapshot() { }

    public bool ShouldAbortMovement() => false;

    public PositionSafety QueryPositionSafety(
        Vector3 destination,
        float imminentWindowSeconds = PositionalMovementConstants.DefaultImminentWindowSeconds)
        => PositionSafety.Safe;

    public bool IsSegmentSafe(Vector3 from, Vector3 to) => true;

    public float NextDamageInSeconds => float.MaxValue;

    public float ForbiddenZoneActivationInSeconds => float.MaxValue;

    public int ForbiddenZonesCount => 0;

    public bool IsBmrNavigating => false;

    public Vector3? BmrNaviTarget => null;
}
