using Daedalus.Services.Prediction;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;

namespace Daedalus.Rotation.ApolloCore.Helpers;

/// <summary>Mechanic forecasts: the timeline when it is confident, else BossMechanicDetector.</summary>
public static class TimelineHelper
{
    /// <summary>
    /// Sources in order: boss engine, timeline, pattern detector. windowSeconds defaults to
    /// Healing.RaidwidePreparationWindow and does not apply to the pattern detector.
    /// </summary>
    public static bool IsRaidwideImminent(
        ITimelineService? timelineService,
        IBossMechanicDetector? bossMechanicDetector,
        Configuration config,
        out string source,
        float? windowSeconds = null)
    {
        source = "None";
        var window = windowSeconds ?? config.Healing.RaidwidePreparationWindow;

        // Minerva's live forecast: covers fights with no timeline and before any pattern is learned.
        if (config.Healing.EnableMechanicAwareness &&
            Daedalus.Services.Combat.FightRaidwideHint.IsWithin(Daedalus.Services.Combat.FightRaidwideHint.SecondsUntil, window))
        {
            source = "BossEngine";
            return true;
        }

        if (config.Timeline.EnableTimelinePredictions &&
            timelineService is not null &&
            timelineService.IsActive &&
            timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold)
        {
            var nextRaidwide = timelineService.NextRaidwide;
            if (nextRaidwide.HasValue &&
                nextRaidwide.Value.SecondsUntil <= window &&
                nextRaidwide.Value.SecondsUntil > 0)
            {
                source = "Timeline";
                return true;
            }
        }

        if (config.Healing.EnableMechanicAwareness && bossMechanicDetector is not null)
        {
            if (bossMechanicDetector.IsRaidwideImminent)
            {
                source = "Pattern";
                return true;
            }
        }

        return false;
    }

    public static bool IsTankBusterImminent(
        ITimelineService? timelineService,
        IBossMechanicDetector? bossMechanicDetector,
        Configuration config,
        out string source)
    {
        source = "None";

        if (config.Timeline.EnableTimelinePredictions &&
            timelineService is not null &&
            timelineService.IsActive &&
            timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold)
        {
            var nextTankBuster = timelineService.NextTankBuster;
            if (nextTankBuster.HasValue &&
                nextTankBuster.Value.SecondsUntil <= config.Healing.TankBusterPreparationWindow &&
                nextTankBuster.Value.SecondsUntil > 0)
            {
                source = "Timeline";
                return true;
            }
        }

        if (config.Healing.EnableMechanicAwareness && bossMechanicDetector is not null)
        {
            if (bossMechanicDetector.IsTankBusterImminent)
            {
                source = "Pattern";
                return true;
            }
        }

        return false;
    }

    public static (float secondsUntil, float confidence, string name, string source)? GetNextRaidwide(
        ITimelineService? timelineService,
        IBossMechanicDetector? bossMechanicDetector,
        Configuration config)
    {
        if (config.Timeline.EnableTimelinePredictions &&
            timelineService is not null &&
            timelineService.IsActive &&
            timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold)
        {
            var nextRaidwide = timelineService.NextRaidwide;
            if (nextRaidwide.HasValue && nextRaidwide.Value.SecondsUntil > 0)
            {
                return (nextRaidwide.Value.SecondsUntil,
                        nextRaidwide.Value.Confidence,
                        nextRaidwide.Value.Name,
                        "Timeline");
            }
        }

        if (config.Healing.EnableMechanicAwareness && bossMechanicDetector is not null)
        {
            var prediction = bossMechanicDetector.PredictedRaidwide;
            if (prediction is not null && prediction.SecondsUntil > 0)
            {
                return (prediction.SecondsUntil,
                        prediction.Confidence,
                        "Raidwide (pattern)",
                        "Pattern");
            }
        }

        return null;
    }

    public static (float secondsUntil, float confidence, string name, string source)? GetNextTankBuster(
        ITimelineService? timelineService,
        IBossMechanicDetector? bossMechanicDetector,
        Configuration config)
    {
        if (config.Timeline.EnableTimelinePredictions &&
            timelineService is not null &&
            timelineService.IsActive &&
            timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold)
        {
            var nextTankBuster = timelineService.NextTankBuster;
            if (nextTankBuster.HasValue && nextTankBuster.Value.SecondsUntil > 0)
            {
                return (nextTankBuster.Value.SecondsUntil,
                        nextTankBuster.Value.Confidence,
                        nextTankBuster.Value.Name,
                        "Timeline");
            }
        }

        if (config.Healing.EnableMechanicAwareness && bossMechanicDetector is not null)
        {
            var prediction = bossMechanicDetector.PredictedTankBuster;
            if (prediction is not null && prediction.SecondsUntil > 0)
            {
                return (prediction.SecondsUntil,
                        prediction.Confidence,
                        "Tank Buster (pattern)",
                        "Pattern");
            }
        }

        return null;
    }

    public static bool IsTimelineHighConfidence(
        ITimelineService? timelineService,
        Configuration config)
    {
        return config.Timeline.EnableTimelinePredictions &&
               timelineService is not null &&
               timelineService.IsActive &&
               timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold;
    }

    public static string GetTimelineStatus(
        ITimelineService? timelineService,
        Configuration config)
    {
        if (!config.Timeline.EnableTimelinePredictions)
            return "Disabled";

        if (timelineService is null)
            return "Not initialized";

        if (!timelineService.IsActive)
            return "No timeline";

        var confidencePercent = timelineService.Confidence * 100f;
        var fightName = timelineService.FightName;

        if (timelineService.Confidence >= config.Timeline.TimelineConfidenceThreshold)
            return $"{fightName} [{confidencePercent:F0}%]";

        return $"{fightName} [Low: {confidencePercent:F0}%]";
    }
}
