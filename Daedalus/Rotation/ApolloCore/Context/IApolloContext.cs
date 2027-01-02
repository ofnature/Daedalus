using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.ApolloCore.Context;

public interface IApolloContext : IHealerRotationContext
{
    StatusHelper StatusHelper { get; }
    IPartyHelper PartyHelper { get; }

    DebugState Debug { get; }

    /// <summary>Frame-scoped; stops two handlers from picking the same target.</summary>
    HealingCoordinationState HealingCoordination { get; }

    /// <summary>Null when co-healer awareness is off.</summary>
    ICoHealerDetectionService? CoHealerDetectionService { get; }

    /// <summary>Null when mechanic awareness is off.</summary>
    IBossMechanicDetector? BossMechanicDetector { get; }

    IShieldTrackingService? ShieldTrackingService { get; }

    ITrainingService? TrainingService { get; }

    bool HasThinAir { get; }

    bool HasFreecure { get; }

    /// <summary>0-3.</summary>
    int LilyCount { get; }

    /// <summary>A Lily is gained every 20s in combat.</summary>
    float SecondsUntilNextLily { get; }

    /// <summary>0-3.</summary>
    int BloodLilyCount { get; }

    /// <summary>Glare IV stacks, 0-3.</summary>
    int SacredSightStacks { get; }

    void LogHealDecision(string targetName, float hpPercent, string spellName, int predictedHeal, string reason);
    void LogOgcdDecision(string targetName, float hpPercent, string spellName, string reason);
    void LogDefensiveDecision(string targetName, float hpPercent, string spellName, float damageRate, string reason);
}
