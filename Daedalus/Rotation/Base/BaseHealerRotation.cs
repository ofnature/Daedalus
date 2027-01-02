using System;
using System.Collections.Generic;
using System.Diagnostics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Targeting;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;

namespace Daedalus.Rotation.Base;

public abstract class BaseHealerRotation<TContext, TModule> : BaseRotation<TContext, TModule>
    where TContext : IHealerRotationContext
    where TModule : IRotationModule<TContext>
{
    #region Healer-Specific Services

    protected readonly HealingSpellSelector HealingSpellSelector;
    protected readonly ICooldownPlanner CooldownPlanner;
    protected readonly CoHealerDetectionService CoHealerDetectionService;
    protected readonly BossMechanicDetector BossMechanicDetector;
    protected readonly ShieldTrackingService ShieldTrackingService;
    protected readonly IPartyCoordinationService? PartyCoordinationService;

    private readonly Stopwatch _gaugeBroadcastTimer = Stopwatch.StartNew();

    private readonly List<IBattleChara> _allMembersBuffer = new(8);
    private readonly List<IBattleChara> _aliveMembersBuffer = new(8);
    private readonly List<uint> _entityIdBuffer = new(8);

    #endregion

    #region Constructor

    protected BaseHealerRotation(
        IPluginLog log,
        IActionTracker actionTracker,
        ICombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IDamageTrendService damageTrendService,
        Configuration configuration,
        IObjectTable objectTable,
        IPartyList partyList,
        ITargetingService targetingService,
        IHpPredictionService hpPredictionService,
        ActionService actionService,
        IPlayerStatsService playerStatsService,
        IDebuffDetectionService debuffDetectionService,
        HealingSpellSelector healingSpellSelector,
        ICooldownPlanner cooldownPlanner,
        ShieldTrackingService shieldTrackingService,
        IPartyCoordinationService? partyCoordinationService = null,
        IErrorMetricsService? errorMetrics = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
        IBurstWindowService? burstWindowService = null)
        : base(
            log,
            actionTracker,
            combatEventService,
            damageIntakeService,
            damageTrendService,
            configuration,
            objectTable,
            partyList,
            targetingService,
            hpPredictionService,
            actionService,
            playerStatsService,
            debuffDetectionService,
            errorMetrics,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService,
            burstWindowService: burstWindowService)
    {
        HealingSpellSelector = healingSpellSelector;
        CooldownPlanner = cooldownPlanner;
        ShieldTrackingService = shieldTrackingService;
        PartyCoordinationService = partyCoordinationService;

        // Owned by this rotation and disposed with it.
        CoHealerDetectionService = new CoHealerDetectionService(
            combatEventService, partyList, objectTable, configuration.Healing, partyCoordinationService);
        BossMechanicDetector = new BossMechanicDetector(
            configuration.Healing, combatEventService, damageIntakeService, partyList, objectTable);
    }

    #endregion

    #region Healer-Specific Updates

    protected virtual void UpdateHealerServices(IPlayerCharacter player, bool inCombat)
    {
        CoHealerDetectionService.Update(player.EntityId);
        BossMechanicDetector.Update();
    }

    protected virtual void UpdateDamageTrend(IPlayerCharacter player, IEnumerable<uint> partyEntityIds)
    {
        DamageTrendService.Update(1f / 60f, partyEntityIds);
    }

    protected virtual void UpdateCooldownPlanner(float avgHpPercent, float lowestHpPercent, int injuredCount)
    {
        var criticalCount = lowestHpPercent < 0.30f ? Math.Max(1, injuredCount / 2) : 0;
        CooldownPlanner.Update(avgHpPercent, lowestHpPercent, injuredCount, criticalCount);
    }

    protected abstract HealerPartyHelper HealerParty { get; }

    protected virtual IEnumerable<uint> GetPartyEntityIds(IPlayerCharacter player)
    {
        foreach (var member in HealerParty.GetAllPartyMembers(player))
            yield return member.EntityId;
    }

    protected virtual (float avgHpPercent, float lowestHpPercent, int injuredCount) GetPartyHealthMetrics(IPlayerCharacter player)
    {
        return HealerParty.CalculatePartyHealthMetrics(player);
    }

    #endregion

    #region IDisposable

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CoHealerDetectionService.Dispose();
            BossMechanicDetector.Dispose();
        }
        base.Dispose(disposing);
    }

    #endregion

    #region Override Base Methods

    protected override void UpdateModuleDebugStates(TContext context)
    {
        base.UpdateModuleDebugStates(context);

        if (Configuration.IsDebugWindowOpen)
        {
            DebugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
        }
    }

    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        UpdateHealerServices(player, inCombat);

        if (inCombat)
        {
            _allMembersBuffer.Clear();
            _aliveMembersBuffer.Clear();
            _entityIdBuffer.Clear();

            foreach (var member in HealerParty.GetAllPartyMembers(player, includeDead: true))
            {
                _allMembersBuffer.Add(member);
                if (!member.IsDead)
                {
                    _aliveMembersBuffer.Add(member);
                    _entityIdBuffer.Add(member.EntityId);
                }
            }

            UpdateDamageTrend(player, _entityIdBuffer);

            var (avgHpPercent, lowestHpPercent, injuredCount) = HealerPartyHelper.CalculatePartyHealthMetrics(_aliveMembersBuffer);
            UpdateCooldownPlanner(avgHpPercent, lowestHpPercent, injuredCount);

            DebugState.PartyListCount = _allMembersBuffer.Count;
            DebugState.PartyValidCount = _aliveMembersBuffer.Count;
        }

        if (PartyCoordinationService != null &&
            PartyCoordinationService.IsPartyCoordinationEnabled &&
            _gaugeBroadcastTimer.ElapsedMilliseconds >= 1000)
        {
            BroadcastHealerGaugeState(player);
            _gaugeBroadcastTimer.Restart();
        }
    }

    /// <summary>Called once per second while party coordination is enabled.</summary>
    protected virtual void BroadcastHealerGaugeState(IPlayerCharacter player)
    {
    }

    #endregion
}
