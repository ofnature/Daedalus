using Daedalus.Config;
using Daedalus.Services.Combat;

namespace Daedalus.Services.Targeting;

/// <summary>Skips DoT targets that die before the DoT pays for its GCD. Fails open: an unknown TTK never skips.</summary>
public static class DotTtkGate
{
    /// <summary>Configured cutoff, raised to <paramref name="minTimeToKillSeconds"/>; null when nothing gates.</summary>
    public static float? Cutoff(ITimeToKillService? timeToKill, TargetingConfig config, float minTimeToKillSeconds = 0f)
    {
        if (timeToKill == null)
            return null;
        var configured = config.EnableDotTimeToKillCheck ? config.DotTimeToKillThresholdSeconds : 0f;
        var cutoff = System.Math.Max(configured, minTimeToKillSeconds);
        return cutoff > 0f ? cutoff : null;
    }

    public static bool ShouldSkip(ITimeToKillService? timeToKill, TargetingConfig config, ulong targetGameObjectId,
        float minTimeToKillSeconds)
        => Cutoff(timeToKill, config, minTimeToKillSeconds) is { } cutoff
           && timeToKill!.GetTtkSeconds(targetGameObjectId) < cutoff;

    public static bool ShouldSkip(ITimeToKillService? timeToKill, TargetingConfig config, ulong targetGameObjectId)
    {
        if (timeToKill == null || !config.EnableDotTimeToKillCheck)
            return false;

        return timeToKill.GetTtkSeconds(targetGameObjectId) < config.DotTimeToKillThresholdSeconds;
    }
}
