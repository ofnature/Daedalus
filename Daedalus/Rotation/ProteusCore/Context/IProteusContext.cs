using Daedalus.Config.DPS;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ProteusCore.Helpers;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.ProteusCore.Context;

public interface IProteusContext : ICasterDpsRotationContext
{
    BluRole Role { get; }

    bool HasMightyGuard { get; }

    /// <summary>Locked in the shell: nothing is castable.</summary>
    bool HasDiamondback { get; }

    /// <summary>Moon Flute's +50% window.</summary>
    bool HasWaxingNocturne { get; }

    /// <summary>Moon Flute hangover: no actions at all until it drops.</summary>
    bool HasWaningNocturne { get; }

    /// <summary>Bristle's +50% is armed for the next damage spell.</summary>
    bool HasBoost { get; }

    /// <summary>White Death is castable while this is up.</summary>
    bool HasTouchOfFrost { get; }

    /// <summary>Mid-Surpanakha dump: any other action drops the stack.</summary>
    bool HasSurpanakhasFury { get; }

    bool HasBasicInstinctBuff { get; }

    bool HasToadOil { get; }

    bool HasGobskin { get; }

    /// <summary>Healer mimicry raises Pom Cure, Gobskin and Exuviation potency.</summary>
    bool HasHealerMimicry { get; }

    /// <summary>The mimicry matching <see cref="Role"/> is active.</summary>
    bool HasCorrectMimicry { get; }

    bool HasAnyMimicry { get; }

    /// <summary>Phantom Flurry is channeling: any other action or a step ends it.</summary>
    bool HasPhantomFlurry { get; }

    /// <summary>Seconds left on the channel, 0 when not up.</summary>
    float PhantomFlurryRemaining { get; }

    /// <summary>Chelonian Gate is up: any action or a step ends it.</summary>
    bool HasChelonianGate { get; }

    /// <summary>Divine Cataract is castable.</summary>
    bool HasAuspiciousTrance { get; }

    /// <summary>Whistle's buff, consumed by the next physical spell.</summary>
    bool HasHarmonized { get; }

    /// <summary>Tingle's buff, consumed by the next physical spell.</summary>
    bool HasTingling { get; }

    /// <summary>Conviction Marcato hits for 440 while this is up.</summary>
    bool HasWingedRedemption { get; }

    /// <summary>Null when unavailable; spell gating then falls back to learned-only.</summary>
    Daedalus.Services.Action.IBluLoadoutService? LoadoutService { get; }

    /// <summary>Null when party coordination is disabled.</summary>
    Daedalus.Services.Party.IPartyCoordinationService? PartyCoordinationService { get; }

    /// <summary>Learned death-immunity ledger for the Missile chain; null when there is no data.</summary>
    Daedalus.Services.Blu.IDeathImmunityLedger? DeathLedger { get; }

    /// <summary>Learned and in the active 24-slot set; learned-only when slot data is unavailable.</summary>
    bool IsSpellUsable(uint actionId);

    ProteusStatusHelper StatusHelper { get; }
    CasterPartyHelper PartyHelper { get; }
    ProteusDebugState Debug { get; }
    ITrainingService? TrainingService { get; }
}
