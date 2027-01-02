using Daedalus.Config;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>
/// Maps the Raise Priority setting to the in-combat hardcast decision. RaiseFirst waits for Swiftcast
/// only when it is faster than the 8s hardcast, Balanced waits up to 10s, HealFirst never hardcasts in combat.
/// </summary>
public static class RaiseModePolicy
{
    /// <summary>Hardcast raise cast time, the break-even point for waiting on Swiftcast.</summary>
    public const float HardcastSeconds = 8f;

    public const float BalancedWaitSeconds = 10f;

    /// <summary>
    /// Longest Swiftcast cooldown to wait out instead of hardcasting, in combat. Out of combat the
    /// caller must not wait: oGCDs never dispatch there.
    /// </summary>
    public static float SwiftcastWaitThresholdSeconds(RaiseExecutionMode mode) => mode switch
    {
        RaiseExecutionMode.RaiseFirst => HardcastSeconds,
        RaiseExecutionMode.HealFirst => float.PositiveInfinity,
        _ => BalancedWaitSeconds,
    };
}
