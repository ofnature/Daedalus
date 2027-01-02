using System.Numerics;

namespace Daedalus.Services.Positional.Navigation;

public enum PositionalMovementPhase
{
    Idle,
    Moving,
    Skipped,
    Aborted,
}

public readonly record struct PositionalMovementState(
    PositionalMovementPhase Phase,
    PositionalType? TargetZone = null,
    Vector3? Destination = null,
    string? SkipReason = null);
