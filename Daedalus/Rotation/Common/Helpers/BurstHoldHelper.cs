using Daedalus.Services;
using Daedalus.Services.Input;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;

namespace Daedalus.Rotation.Common.Helpers;

public static class BurstHoldHelper
{
    /// <summary>Player override keys for every burst decision. Set once at plugin startup.</summary>
    public static IModifierKeyService? ModifierKeys { get; set; }

    /// <summary>The burst key forces true and the conservative key forces false.</summary>
    public static bool IsInBurst(IBurstWindowService? burstWindowService)
        => IsInBurstWith(ModifierKeys, burstWindowService);

    // The *With overloads are for tests: ModifierKeys is process-wide and xUnit runs test classes in parallel.
    internal static bool IsInBurstWith(IModifierKeyService? modifierKeys, IBurstWindowService? burstWindowService)
    {
        if (modifierKeys?.IsBurstOverride == true) return true;
        if (modifierKeys?.IsConservativeOverride == true) return false;
        return burstWindowService?.IsInBurstWindow == true;
    }

    /// <summary>True when burst starts within the threshold and is not active. The burst key forces false, the conservative key true.</summary>
    public static bool ShouldHoldForBurst(IBurstWindowService? burstWindowService, float thresholdSeconds = 8f)
        => ShouldHoldForBurstWith(ModifierKeys, burstWindowService, thresholdSeconds);

    internal static bool ShouldHoldForBurstWith(
        IModifierKeyService? modifierKeys, IBurstWindowService? burstWindowService, float thresholdSeconds = 8f)
    {
        if (modifierKeys?.IsBurstOverride == true) return false;
        if (modifierKeys?.IsConservativeOverride == true) return true;
        return burstWindowService?.IsBurstImminent(thresholdSeconds) == true &&
               burstWindowService?.IsInBurstWindow != true;
    }

    /// <summary>True when a high-confidence phase change is within the window. The burst key forces false, the conservative key true.</summary>
    public static bool ShouldHoldForPhaseTransition(ITimelineService? timelineService, float windowSeconds = 8f)
        => ShouldHoldForPhaseTransitionWith(ModifierKeys, timelineService, windowSeconds);

    internal static bool ShouldHoldForPhaseTransitionWith(
        IModifierKeyService? modifierKeys, ITimelineService? timelineService, float windowSeconds = 8f)
    {
        if (modifierKeys?.IsBurstOverride == true) return false;
        if (modifierKeys?.IsConservativeOverride == true) return true;
        var nextPhase = timelineService?.GetNextMechanic(TimelineEntryType.Phase);
        if (nextPhase?.IsSoon != true || !nextPhase.Value.IsHighConfidence)
            return false;
        return nextPhase.Value.SecondsUntil <= windowSeconds;
    }
}
