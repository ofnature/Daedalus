using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Combat;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Common;

public interface IRotationContext
{
    #region Player State

    IPlayerCharacter Player { get; }

    bool InCombat { get; }

    bool IsMoving { get; }

    bool CanExecuteGcd { get; }

    bool CanExecuteOgcd { get; }

    #endregion

    #region Core Services

    IActionService ActionService { get; }

    IActionTracker ActionTracker { get; }

    ICombatEventService CombatEventService { get; }

    IDamageIntakeService DamageIntakeService { get; }

    IDamageTrendService DamageTrendService { get; }

    IFrameScopedCache FrameCache { get; }

    Configuration Configuration { get; }

    IDebuffDetectionService DebuffDetectionService { get; }

    IHpPredictionService HpPredictionService { get; }

    IMpForecastService MpForecastService { get; }

    IPlayerStatsService PlayerStatsService { get; }

    ITargetingService TargetingService { get; }

    /// <summary>Null when no timeline is loaded for the current zone.</summary>
    ITimelineService? TimelineService { get; }

    /// <summary>The plugin-wide estimator, sampled every frame by Plugin.</summary>
    ITimeToKillService? TimeToKillService => Daedalus.Rotation.Base.RotationServices.TimeToKill;

    #endregion

    #region Dalamud Services

    IObjectTable ObjectTable { get; }

    IPartyList PartyList { get; }

    IPluginLog? Log { get; }

    #endregion

    #region Party Health

    /// <summary>Computed once per frame.</summary>
    (float avgHpPercent, float lowestHpPercent, int injuredCount) PartyHealthMetrics { get; }

    #endregion

    #region Role Actions

    bool HasSwiftcast { get; }

    #endregion
}

public interface IHealerRotationContext : IRotationContext
{
    IHealingSpellSelector HealingSpellSelector { get; }

    IPartyAnalyzer? PartyAnalyzer { get; }

    ICooldownPlanner CooldownPlanner { get; }

    /// <summary>Null when party coordination is disabled or unavailable.</summary>
    IPartyCoordinationService? PartyCoordinationService { get; }
}
