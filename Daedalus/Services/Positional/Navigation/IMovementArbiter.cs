namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Single gate in front of vNav. Stops two services fighting over the path in one frame, and yields to BMR
/// while it is dodging or danger is near: BMR steers by input injection and defers to a running vNav path.
/// </summary>
public interface IMovementArbiter : IVNavService
{
    /// <summary>Once per framework tick, before the rotation runs: samples BMR and vNav state and runs the yield state machine.</summary>
    void BeginFrame();

    /// <summary>
    /// BMR AI has a nav target. Its input-injection movement is invisible to <see cref="IVNavService.IsPathRunning"/>,
    /// so casters hold hard-casts on this. Danger without a nav target does not count.
    /// </summary>
    bool IsExternalMovementActive { get; }

    MovementArbiterSnapshot Snapshot { get; }

    /// <summary>
    /// <see cref="MovementIntent.PositionalArc"/> bypasses the steering-only yield but never real danger. The plain
    /// <see cref="IVNavService"/> methods use <see cref="MovementIntent.MaxMelee"/>.
    /// </summary>
    VNavMoveResult PathfindAndMoveCloseTo(System.Numerics.Vector3 destination, float toleranceYalms, MovementIntent intent, bool fly = false);
}
