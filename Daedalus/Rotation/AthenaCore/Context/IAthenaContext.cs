using Daedalus.Rotation.AthenaCore.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Scholar;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AthenaCore.Context;

public interface IAthenaContext : IHealerRotationContext
{
    IAetherflowTrackingService AetherflowService { get; }
    IFairyGaugeService FairyGaugeService { get; }
    IFairyStateManager FairyStateManager { get; }

    int AetherflowStacks { get; }
    int FairyGauge { get; }

    bool HasRecitation { get; }
    bool HasEmergencyTactics { get; }
    bool HasDissipation { get; }
    bool HasSeraphism { get; }
    bool HasImpactImminent { get; }

    AthenaDebugState Debug { get; }

    ICoHealerDetectionService? CoHealerDetectionService { get; }
    IBossMechanicDetector? BossMechanicDetector { get; }
    IShieldTrackingService? ShieldTrackingService { get; }

    AthenaStatusHelper StatusHelper { get; }
    AthenaPartyHelper PartyHelper { get; }

    ITrainingService? TrainingService { get; }

    HealingCoordinationState HealingCoordination { get; }

    void LogHealDecision(string targetName, float hpPercent, string spellName, int predictedHeal, string reason);
    void LogAetherflowDecision(string spellName, int stacksRemaining, string reason);
    void LogFairyDecision(string abilityName, FairyState fairyState, string reason);
    void LogShieldDecision(string targetName, string spellName, int shieldAmount, string reason);
}
