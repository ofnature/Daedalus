using Daedalus.Rotation.AstraeaCore.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Services.Astrologian;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AstraeaCore.Context;

public interface IAstraeaContext : IHealerRotationContext
{
    ICardTrackingService CardService { get; }
    IEarthlyStarService EarthlyStarService { get; }

    Data.ASTActions.CardType CurrentCard { get; }
    Data.ASTActions.CardType MinorArcana { get; }
    bool HasCard { get; }
    bool HasBalance { get; }
    bool HasSpear { get; }
    bool HasTheBalance { get; }
    bool HasTheSpear { get; }
    bool HasTheBole { get; }
    bool HasTheArrow { get; }
    bool HasTheEwer { get; }
    bool HasTheSpire { get; }
    bool HasMinorArcana { get; }
    int SealCount { get; }
    int UniqueSealCount { get; }
    int BalanceCount { get; }
    int SpearCount { get; }
    int TotalCardsInHand { get; }
    bool CanUseAstrodyne { get; }

    bool IsStarPlaced { get; }
    bool IsStarMature { get; }
    float StarTimeRemaining { get; }

    bool HasLightspeed { get; }
    bool HasNeutralSect { get; }
    bool HasDivining { get; }
    bool HasDivination { get; }
    bool HasHoroscope { get; }
    bool HasHoroscopeHelios { get; }
    bool HasMacrocosmos { get; }
    bool HasSynastry { get; }

    AstraeaDebugState Debug { get; }

    ICoHealerDetectionService? CoHealerDetectionService { get; }
    IBossMechanicDetector? BossMechanicDetector { get; }
    IShieldTrackingService? ShieldTrackingService { get; }

    AstraeaStatusHelper StatusHelper { get; }
    AstraeaPartyHelper PartyHelper { get; }

    ITrainingService? TrainingService { get; }

    HealingCoordinationState HealingCoordination { get; }

    void LogHealDecision(string targetName, float hpPercent, string spellName, int predictedHeal, string reason);
    void LogCardDecision(string cardName, string targetName, string reason);
    void LogEarthlyStarDecision(string action, string reason);
    void LogBuffDecision(string buffName, string targetName, string reason);
}
