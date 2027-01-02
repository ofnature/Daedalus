using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Models;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Rotation;
using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using CommonDebugState = Daedalus.Rotation.Common.DebugState;
using Daedalus.Rotation.AresCore.Context;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.AstraeaCore.Context;
using Daedalus.Rotation.AthenaCore.Context;
using Daedalus.Rotation.HephaestusCore.Context;
using Daedalus.Rotation.NyxCore.Context;
using Daedalus.Rotation.ThemisCore.Context;
using Daedalus.Rotation.CalliopeCore.Context;
using Daedalus.Rotation.CirceCore.Context;
using Daedalus.Rotation.EchidnaCore.Context;
using Daedalus.Rotation.HecateCore.Context;
using Daedalus.Rotation.HermesCore.Context;
using Daedalus.Rotation.IrisCore.Context;
using Daedalus.Rotation.KratosCore.Context;
using Daedalus.Rotation.NikeCore.Context;
using Daedalus.Rotation.PersephoneCore.Context;
using Daedalus.Rotation.PrometheusCore.Context;
using Daedalus.Rotation.TerpsichoreCore.Context;
using Daedalus.Rotation.ThanatosCore.Context;
using Daedalus.Rotation.ZeusCore.Context;
using Daedalus.Services.Action;
using Daedalus.Services.Healing;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;

using LuminaAction = Lumina.Excel.Sheets.Action;

namespace Daedalus.Services.Debug;

/// <summary>Builds the debug window's per-frame snapshot.</summary>
public sealed class DebugService
{
    private readonly IActionTracker _actionTracker;
    private readonly ActionService _actionService;
    private readonly CombatEventService _combatEventService;
    private readonly HpPredictionService _hpPredictionService;
    private readonly PlayerStatsService _playerStatsService;
    private readonly HealingSpellSelector _healingSpellSelector;
    private readonly SpellStatusService _spellStatusService;
    private readonly RotationManager _rotationManager;
    private readonly ITargetingService _targetingService;
    private readonly IObjectTable _objectTable;
    private readonly IDataManager _dataManager;
    private readonly Configuration _configuration;
    private readonly Daedalus.Services.Positional.Navigation.IVNavService _vNav;
    private readonly Daedalus.Services.Positional.Navigation.IMovementArbiter? _movementArbiter;
    private readonly DebugLogService? _debugLog;

    private DebugSnapshot? _cachedSnapshot;
    private int _lastSnapshotFrame;
    private int _currentFrame;

    public DebugService(
        IActionTracker actionTracker,
        ActionService actionService,
        CombatEventService combatEventService,
        HpPredictionService hpPredictionService,
        PlayerStatsService playerStatsService,
        HealingSpellSelector healingSpellSelector,
        SpellStatusService spellStatusService,
        RotationManager rotationManager,
        ITargetingService targetingService,
        IObjectTable objectTable,
        IDataManager dataManager,
        Configuration configuration,
        Daedalus.Services.Positional.Navigation.IVNavService vNav,
        DebugLogService? debugLog = null,
        Daedalus.Services.Positional.Navigation.IMovementArbiter? movementArbiter = null)
    {
        _actionTracker = actionTracker;
        _actionService = actionService;
        _combatEventService = combatEventService;
        _hpPredictionService = hpPredictionService;
        _playerStatsService = playerStatsService;
        _healingSpellSelector = healingSpellSelector;
        _spellStatusService = spellStatusService;
        _rotationManager = rotationManager;
        _targetingService = targetingService;
        _objectTable = objectTable;
        _dataManager = dataManager;
        _configuration = configuration;
        _vNav = vNav;
        _movementArbiter = movementArbiter;
        _debugLog = debugLog;
    }

    /// <summary>Path state, plus the movement arbiter's verdict when it is suppressing movement.</summary>
    private string FormatVNavState()
    {
        var baseState = _vNav.IsPathRunning ? "Pathing (moving)"
            : _vNav.IsPathfindInProgress ? "Finding path"
            : "Idle (not moving)";

        if (_movementArbiter?.Snapshot is not { } snap)
            return baseState;

        return snap.Suppression switch
        {
            MovementSuppression.BmrDanger =>
                $"{baseState} — yielded to BossMod ({snap.ForbiddenZonesCount} zones, damage {FormatSeconds(snap.NextDamageInSeconds)}, zone {FormatSeconds(snap.ForbiddenZoneInSeconds)})",
            MovementSuppression.BmrNavigating =>
                $"{baseState} — yielded to BossMod (AI steering)",
            MovementSuppression.RegrabCooldown =>
                $"{baseState} — regrab cooldown {snap.RegrabCooldownRemainingSeconds:0.0}s",
            MovementSuppression.RepathInterval or MovementSuppression.PathCommitment or MovementSuppression.DestinationDelta =>
                $"{baseState} — repath held ({snap.Suppression})",
            _ => baseState,
        };
    }

    private static string FormatSeconds(float seconds)
        => seconds >= float.MaxValue * 0.5f ? "—" : $"{seconds:0.0}s";

    /// <summary>Idle seconds with enemies engaged before a stall is logged.</summary>
    private const double StallLogThresholdSeconds = 4.0;

    /// <summary>Once per frame.</summary>
    public void Update()
    {
        _currentFrame++;
        DetectAndLogStall();
    }

    /// <summary>
    /// Logs gaps where nothing was even tried while enemies are engaged, which leave no UseAction refusal. The
    /// message is fixed so the log coalesces a whole stall into one line.
    /// </summary>
    private void DetectAndLogStall()
    {
        if (_debugLog is null)
            return;
        var player = _objectTable.LocalPlayer;
        if (player == null)
            return;

        // Pathing to the next pack is not a stall, though a mob ahead counts as engaged below.
        if (_vNav.IsPathRunning)
            return;

        var cfg = _configuration.Targeting;
        if (cfg.PauseAllOnStandStillPunisher && PlayerSafetyHelper.IsStandStillPunisherActive(player))
            return;
        if (cfg.PauseOnPlayerChannel && PlayerSafetyHelper.IsPlayerIntentChannelActive(player))
            return;

        var idle = _actionService.SecondsSinceLastAction;
        if (idle <= StallLogThresholdSeconds || idle >= 600.0)
            return;
        if (_targetingService.CountEnemyPack(5f, player).Engaged <= 0)
            return;

        var inCombat = (Daedalus.Rotation.Base.RotationServices.Condition?[
                            Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] ?? false)
                       || (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;

        var reason = inCombat
            ? "stalled — no castable action while enemies are engaged (in combat)"
            : "stalled — enemies engaged but rotation idle (not flagged in combat)";

        _debugLog.Log(DebugLogCategory.Targeting, DebugLogSeverity.Warning, reason);
    }

    /// <summary>Cached per frame.</summary>
    public DebugSnapshot GetSnapshot()
    {
        if (_cachedSnapshot != null && _lastSnapshotFrame == _currentFrame)
            return _cachedSnapshot;

        _cachedSnapshot = BuildSnapshot();
        _lastSnapshotFrame = _currentFrame;
        return _cachedSnapshot;
    }

    private DebugSnapshot BuildSnapshot()
    {
        var jobId = SpellChecklistRegistry.NormalizeJobId(GetJobId());
        return new DebugSnapshot
        {
            ActiveJobId = jobId,
            Statistics = BuildStatistics(),
            GcdState = BuildGcdState(),
            Rotation = BuildRotationState(),
            Tank = BuildTankState(jobId),
            Healing = BuildHealingState(),
            Actions = BuildActionState(),
            OverhealStats = BuildOverhealStats()
        };
    }

    private DebugStatistics BuildStatistics()
    {
        var (total, success, successRate, gcdUptime, avgCastGap) = _actionTracker.GetStatistics();
        var topFailure = _actionTracker.GetMostCommonFailure();

        return new DebugStatistics
        {
            TotalAttempts = total,
            SuccessCount = success,
            SuccessRate = successRate,
            GcdUptime = gcdUptime,
            AverageCastGap = avgCastGap,
            TopFailureReason = topFailure?.reason.ToString(),
            TopFailureCount = topFailure?.count ?? 0,
            DowntimeEventCount = _actionTracker.DowntimeEventCount,
            LastDowntimeTime = _actionTracker.LastDowntimeTime,
            LastDowntimeReason = _actionTracker.LastDowntimeReason
        };
    }

    private DebugGcdState BuildGcdState()
    {
        return new DebugGcdState
        {
            State = _actionService.CurrentGcdState,
            GcdRemaining = _actionService.GcdRemaining,
            AnimationLockRemaining = _actionService.AnimationLockRemaining,
            IsCasting = _actionService.IsCasting,
            CanExecuteGcd = _actionService.CanExecuteGcd,
            CanExecuteOgcd = _actionService.CanExecuteOgcd,
            WeaveSlots = _actionService.GetAvailableWeaveSlots(),
            LastActionName = _actionService.LastExecutedAction?.Name ?? "None",
            DebugGcdReady = _actionTracker.DebugGcdReady,
            DebugIsActive = _actionTracker.DebugIsActive
        };
    }

    /// <summary>
    /// The Why Stuck PAUSED banner; mirrors the gates every rotation's ExecuteModules applies. "Not in combat" only
    /// counts when enemies are engaged nearby.
    /// </summary>
    private string ComputeGlobalPauseReason(IPlayerCharacter? player)
    {
        if (player == null)
            return "";

        var cfg = _configuration.Targeting;
        if (cfg.PauseAllOnStandStillPunisher && PlayerSafetyHelper.IsStandStillPunisherActive(player))
            return "Stand-still punisher (Pyretic) — all actions paused";
        if (cfg.PauseOnPlayerChannel && PlayerSafetyHelper.IsPlayerIntentChannelActive(player))
            return "Player channel/stance active — all actions paused";

        var inCombat = (Daedalus.Rotation.Base.RotationServices.Condition?[
                            Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] ?? false)
                       || (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
        if (!inCombat)
        {
            if (_targetingService.CountEnemyPack(5f, player).Engaged > 0)
                return "Not in combat but enemies engaged nearby (rotation idle)";
            return "";
        }

        // 5s is well past normal GCD pacing.
        var idle = _actionService.SecondsSinceLastAction;
        if (idle is > 5.0 and < 600.0)
            return $"No action for {idle:F0}s in combat — no castable target in range?";

        return "";
    }

    private DebugRotationState BuildRotationState()
    {
        var activeRotation = _rotationManager.ActiveRotation;
        var debug = activeRotation?.DebugState;

        if (debug == null)
        {
            return new DebugRotationState
            {
                PlanningState = "No rotation active",
                PlannedAction = "N/A"
            };
        }

        var player = _objectTable.LocalPlayer;
        var combatTarget = player != null
            ? TargetingDebugHelper.ResolveCombatTarget(null, _targetingService, player)
            : null;
        var (losCount, facingCount) = player != null
            ? _targetingService.CountEngagedLineOfSightAndFacing(25f, player)
            : (0, 0);

        return new DebugRotationState
        {
            PlanningState = debug.PlanningState,
            PlannedAction = debug.PlannedAction,
            DpsState = debug.DpsState,
            TargetInfo = debug.TargetInfo,
            TargetDistanceInfo = TargetingDebugHelper.FormatTargetDistance(player, combatTarget),
            PauseReason = ComputeGlobalPauseReason(player),
            AutomationState = debug.AutomationState,
            SecondsSinceLastAction = _actionService.SecondsSinceLastAction,
            VNavState = FormatVNavState(),
            EnemiesInLineOfSight = losCount,
            EnemiesFacing = facingCount,

            RaiseState = debug.RaiseState,
            RaiseTarget = debug.RaiseTarget,

            EsunaState = debug.EsunaState,
            EsunaTarget = debug.EsunaTarget,

            ThinAirState = debug.ThinAirState,
            AsylumState = debug.AsylumState,
            AsylumTarget = debug.AsylumTarget,
            DefensiveState = debug.DefensiveState,
            TemperanceState = debug.TemperanceState,
            SurecastState = debug.SurecastState,

            AoEDpsState = debug.AoEDpsState,
            AoEDpsEnemyCount = debug.AoEDpsEnemyCount,
            AoEDpsEngagedCount = debug.AoEDpsEngagedCount,
            AoEDpsRadiusYalms = debug.AoEDpsRadiusYalms,
            MiseryState = debug.MiseryState,

            LilyCount = debug.LilyCount,
            BloodLilyCount = debug.BloodLilyCount,
            LilyStrategy = debug.LilyStrategy,
            SacredSightStacks = debug.SacredSightStacks
        };
    }

    private DebugTankState? BuildTankState(uint jobId)
    {
        if (!JobRegistry.IsTank(jobId))
            return null;

        if (GetThemisDebugState() is { } themis)
            return MapThemisTankState(themis);
        if (GetAresDebugState() is { } ares)
            return MapAresTankState(ares);
        if (GetNyxDebugState() is { } nyx)
            return MapNyxTankState(nyx);
        if (GetHephaestusDebugState() is { } gnb)
            return MapHephaestusTankState(gnb);

        return null;
    }

    private static DebugTankState MapThemisTankState(ThemisDebugState s)
    {
        var resources = new List<(string, string)>();
        if (s.HasFightOrFlight)
            resources.Add(("Fight or Flight", $"{s.FightOrFlightRemaining:F1}s"));
        if (s.HasRequiescat)
            resources.Add(("Requiescat", $"{s.RequiescatStacks} stacks"));
        if (s.SwordOathStacks > 0)
            resources.Add(("Sword Oath", $"{s.SwordOathStacks}"));
        if (s.AtonementStep > 0)
            resources.Add(("Atonement", $"step {s.AtonementStep}/3"));
        if (s.ConfiteorStep > 0)
            resources.Add(("Confiteor", $"step {s.ConfiteorStep}/4"));
        if (s.GoringBladeRemaining > 0f)
            resources.Add(("Goring Blade DoT", $"{s.GoringBladeRemaining:F1}s"));
        if (s.HasActiveMitigation && !string.IsNullOrEmpty(s.ActiveMitigations))
            resources.Add(("Mitigations", s.ActiveMitigations));

        return new DebugTankState
        {
            EnmityState = NullIfEmpty(s.EnmityState),
            MitigationState = NullIfEmpty(s.MitigationState),
            BuffState = NullIfEmpty(s.BuffState),
            DamageState = NullIfEmpty(s.DamageState),
            PlannedAction = NullIfEmpty(s.PlannedAction, "None"),
            CurrentTarget = NullIfEmpty(s.CurrentTarget, "None"),
            IsMainTank = s.IsMainTank,
            GaugeLabel = "Oath Gauge",
            GaugeValue = s.OathGauge,
            ComboStep = s.ComboStep,
            ComboTimeRemaining = s.ComboTimeRemaining,
            PauseReason = s.PauseReason,
            AggroedInRange = s.EngagedEnemies,
            InAoERange = s.AoeRangeEnemies,
            ResourceLines = resources
        };
    }

    private static DebugTankState MapAresTankState(AresDebugState s)
    {
        var resources = new List<(string, string)>();
        if (s.HasSurgingTempest)
            resources.Add(("Surging Tempest", $"{s.SurgingTempestRemaining:F1}s"));
        if (s.HasInnerRelease)
            resources.Add(("Inner Release", $"{s.InnerReleaseStacks} stacks"));
        if (s.HasNascentChaos)
            resources.Add(("Nascent Chaos", "Ready"));
        if (s.HasPrimalRendReady)
            resources.Add(("Primal Rend", "Ready"));
        if (s.HasWrathful)
            resources.Add(("Wrathful", "Active"));
        if (s.HasActiveMitigation && !string.IsNullOrEmpty(s.ActiveMitigations))
            resources.Add(("Mitigations", s.ActiveMitigations));

        return new DebugTankState
        {
            EnmityState = NullIfEmpty(s.EnmityState),
            MitigationState = NullIfEmpty(s.MitigationState),
            BuffState = NullIfEmpty(s.BuffState),
            DamageState = NullIfEmpty(s.DamageState),
            PlannedAction = NullIfEmpty(s.PlannedAction, "None"),
            CurrentTarget = NullIfEmpty(s.CurrentTarget, "None"),
            IsMainTank = s.IsMainTank,
            GaugeLabel = "Beast Gauge",
            GaugeValue = s.BeastGauge,
            ComboStep = s.ComboStep,
            ComboTimeRemaining = s.ComboTimeRemaining,
            PauseReason = s.PauseReason,
            AggroedInRange = s.EngagedEnemies,
            InAoERange = s.AoeRangeEnemies,
            ResourceLines = resources
        };
    }

    private static DebugTankState MapNyxTankState(NyxDebugState s)
    {
        var resources = new List<(string, string)>();
        if (s.HasDarkside)
            resources.Add(("Darkside", $"{s.DarksideRemaining:F1}s"));
        else
            resources.Add(("Darkside", "Inactive"));
        if (s.HasBloodWeapon)
            resources.Add(("Blood Weapon", $"{s.BloodWeaponRemaining:F1}s"));
        if (s.HasDelirium)
            resources.Add(("Delirium", $"{s.DeliriumStacks} stacks"));
        if (s.HasDarkArts)
            resources.Add(("Dark Arts", "Ready (TBN proc)"));
        if (s.HasActiveMitigation && !string.IsNullOrEmpty(s.ActiveMitigations))
            resources.Add(("Mitigations", s.ActiveMitigations));

        return new DebugTankState
        {
            EnmityState = NullIfEmpty(s.EnmityState),
            MitigationState = NullIfEmpty(s.MitigationState),
            BuffState = NullIfEmpty(s.BuffState),
            DamageState = NullIfEmpty(s.DamageState),
            PlannedAction = NullIfEmpty(s.PlannedAction, "None"),
            CurrentTarget = NullIfEmpty(s.CurrentTarget, "None"),
            IsMainTank = s.IsMainTank,
            GaugeLabel = "Blood Gauge",
            GaugeValue = s.BloodGauge,
            ComboStep = s.ComboStep,
            ComboTimeRemaining = s.ComboTimeRemaining,
            PauseReason = s.PauseReason,
            AggroedInRange = s.EngagedEnemies,
            InAoERange = s.AoeRangeEnemies,
            ResourceLines = resources
        };
    }

    private static DebugTankState MapHephaestusTankState(HephaestusDebugState s)
    {
        var resources = new List<(string, string)>();
        resources.Add(("Cartridges", $"{s.Cartridges}/3"));
        if (s.HasNoMercy)
            resources.Add(("No Mercy", $"{s.NoMercyRemaining:F1}s"));
        if (s.IsInGnashingFangCombo)
            resources.Add(("Gnashing Fang", $"step {s.GnashingFangStep}"));
        if (s.IsInReignCombo)
            resources.Add(("Reign of Beasts", $"step {s.ReignComboStep}"));
        if (s.HasActiveMitigation && !string.IsNullOrEmpty(s.ActiveMitigations))
            resources.Add(("Mitigations", s.ActiveMitigations));

        return new DebugTankState
        {
            EnmityState = NullIfEmpty(s.EnmityState),
            MitigationState = NullIfEmpty(s.MitigationState),
            BuffState = NullIfEmpty(s.BuffState),
            DamageState = NullIfEmpty(s.DamageState),
            PlannedAction = NullIfEmpty(s.PlannedAction, "None"),
            CurrentTarget = NullIfEmpty(s.CurrentTarget, "None"),
            IsMainTank = s.IsMainTank,
            GaugeLabel = "Ammo",
            GaugeValue = s.Cartridges,
            GaugeMax = 3,
            ComboStep = s.ComboStep,
            ComboTimeRemaining = s.ComboTimeRemaining,
            PauseReason = s.PauseReason,
            AggroedInRange = s.EngagedEnemies,
            InAoERange = s.AoeRangeEnemies,
            ResourceLines = resources
        };
    }

    private static string NullIfEmpty(string value, string fallback = "Idle")
        => string.IsNullOrEmpty(value) ? fallback : value;

    private DebugHealingState BuildHealingState()
    {
        var pendingHeals = BuildPendingHeals();
        var recentHeals = BuildRecentHeals();
        var shadowHpEntries = BuildShadowHpEntries();
        var healingAbilityLastUsed = BuildHealingAbilityLastUsed();

        var activeRotation = _rotationManager.ActiveRotation;
        var debug = activeRotation?.DebugState;
        var sageDebug = GetAsclepiusDebugState();

        return new DebugHealingState
        {
            AoEStatus = debug?.AoEStatus ?? "N/A",
            AoEInjuredCount = debug?.AoEInjuredCount ?? 0,
            AoESelectedSpell = debug?.AoESelectedSpell ?? 0,
            PlayerHpPercent = debug?.PlayerHpPercent ?? 0,
            PartyListCount = debug?.PartyListCount ?? 0,
            PartyValidCount = debug?.PartyValidCount ?? 0,
            BattleNpcCount = debug?.BattleNpcCount ?? 0,
            NpcInfo = debug?.NpcInfo ?? "N/A",
            PendingHeals = pendingHeals,
            TotalPendingHealAmount = pendingHeals.Sum(h => h.Amount),
            LastHealAmount = debug?.LastHealAmount ?? 0,
            LastHealStats = debug?.LastHealStats ?? "N/A",
            RecentHeals = recentHeals,
            TotalRecentHealAmount = recentHeals.Sum(h => h.Amount),
            HealingAbilityLastUsed = healingAbilityLastUsed,
            HasKardiaInfo = sageDebug != null,
            KardiaState = sageDebug?.KardiaState ?? "N/A",
            KardiaTargetGameObjectId = sageDebug?.KardiaTargetGameObjectId ?? 0,
            KardiaTargetName = sageDebug?.KardiaTargetName ?? "None",
            TankGameObjectId = sageDebug?.TankGameObjectId ?? 0,
            TankTargetName = sageDebug?.TankTargetName ?? "None",
            TankHasKardion = sageDebug?.TankHasKardion ?? false,
            KardiaBlockedThisFrame = sageDebug?.KardiaBlockedThisFrame ?? false,
            KardiaExecutedThisFrame = sageDebug?.KardiaExecutedThisFrame ?? false,
            KardiaLastCastUtc = sageDebug?.KardiaLastCastUtc,
            KardiaLastErrorUtc = sageDebug?.KardiaLastErrorUtc,
            KardiaLastError = sageDebug?.KardiaLastError ?? "None",
            ShadowHpEntries = shadowHpEntries
        };
    }

    private List<DebugHealingAbilityLastUsed> BuildHealingAbilityLastUsed()
    {
        var playerLevel = GetPlayerLevel();
        var jobId = SpellChecklistRegistry.NormalizeJobId(GetJobId());
        if (playerLevel == 0 || jobId == 0)
            return [];

        var seen = new HashSet<uint>();
        var result = new List<DebugHealingAbilityLastUsed>();

        foreach (var (category, action) in SpellStatusRegistry.GetActions(jobId, playerLevel, RoleDebugTab.Healing))
        {
            if (!seen.Add(action.ActionId))
                continue;

            DateTime? lastUsed = null;
            if (_combatEventService.TryGetLastLocalAbilityUsedUtc(action.ActionId, out var ts))
                lastUsed = ts;

            result.Add(new DebugHealingAbilityLastUsed
            {
                ActionId = action.ActionId,
                ActionName = action.Name,
                Category = category,
                LastUsedUtc = lastUsed,
            });
        }

        return result
            .OrderBy(a => (int)a.Category)
            .ThenBy(a => a.ActionName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private List<DebugPendingHeal> BuildPendingHeals()
    {
        var result = new List<DebugPendingHeal>();
        var pendingHeals = _hpPredictionService.GetAllPendingHeals();

        foreach (var (targetId, amount) in pendingHeals)
        {
            var targetObj = _objectTable.SearchById(targetId);
            var targetName = targetObj?.Name.TextValue ?? $"ID:{targetId}";

            result.Add(new DebugPendingHeal
            {
                TargetId = targetId,
                TargetName = targetName,
                Amount = amount
            });
        }

        return result;
    }

    private List<DebugRecentHeal> BuildRecentHeals()
    {
        var result = new List<DebugRecentHeal>();
        var recentHeals = _combatEventService.GetRecentHeals();
        var actionSheet = _dataManager.GetExcelSheet<LuminaAction>();

        foreach (var heal in recentHeals.Take(10))
        {
            var actionName = actionSheet?.GetRowOrDefault(heal.ActionId)?.Name.ToString()
                ?? $"Action {heal.ActionId}";

            result.Add(new DebugRecentHeal
            {
                Timestamp = heal.Timestamp,
                ActionId = heal.ActionId,
                ActionName = actionName,
                TargetName = heal.TargetName,
                Amount = heal.Amount
            });
        }

        return result;
    }

    private List<DebugShadowHpEntry> BuildShadowHpEntries()
    {
        var result = new List<DebugShadowHpEntry>();
        var shadowHpData = _combatEventService.GetAllShadowHp().ToList();

        foreach (var (entityId, shadowHp) in shadowHpData)
        {
            var gameObj = _objectTable.SearchById(entityId);
            if (gameObj is not IBattleChara chara)
                continue;

            result.Add(new DebugShadowHpEntry
            {
                EntityId = entityId,
                EntityName = chara.Name.TextValue,
                GameHp = chara.CurrentHp,
                ShadowHp = shadowHp,
                MaxHp = chara.MaxHp
            });
        }

        return result;
    }

    private DebugActionState BuildActionState()
    {
        var spellUsage = _actionTracker.GetSpellUsageCounts()
            .Select(s => new DebugSpellUsage
            {
                Name = s.name,
                ActionId = s.actionId,
                Count = s.count
            })
            .ToList();

        return new DebugActionState
        {
            History = _actionTracker.GetHistory(),
            SpellUsage = spellUsage
        };
    }

    private DebugOverhealStats BuildOverhealStats()
    {
        var stats = _combatEventService.GetOverhealStatistics();
        var actionSheet = _dataManager.GetExcelSheet<LuminaAction>();

        var bySpell = stats.BySpell.Select(s => new DebugSpellOverheal
        {
            ActionId = s.ActionId,
            SpellName = actionSheet?.GetRowOrDefault(s.ActionId)?.Name.ToString() ?? s.SpellName,
            TotalHealing = s.TotalHealing,
            TotalOverheal = s.TotalOverheal,
            CastCount = s.CastCount
        }).OrderByDescending(s => s.TotalHealing).ToList();

        var byTarget = stats.ByTarget.Select(t => new DebugTargetOverheal
        {
            TargetId = t.TargetId,
            TargetName = t.TargetName,
            TotalHealing = t.TotalHealing,
            TotalOverheal = t.TotalOverheal,
            HealCount = t.HealCount
        }).OrderByDescending(t => t.TotalHealing).ToList();

        var recentOverheals = stats.RecentOverhealEvents.Select(e => new DebugOverhealEvent
        {
            Timestamp = e.Timestamp,
            SpellName = ResolveOverhealSpellName(e.SpellName, actionSheet),
            TargetName = e.TargetName,
            HealAmount = e.HealAmount,
            OverhealAmount = e.OverhealAmount
        }).ToList();

        return new DebugOverhealStats
        {
            SessionStartTime = stats.SessionStartTime,
            SessionDuration = stats.SessionDuration,
            TotalHealing = stats.TotalHealing,
            TotalOverheal = stats.TotalOverheal,
            OverhealPercent = stats.OverhealPercent,
            BySpell = bySpell,
            ByTarget = byTarget,
            RecentOverheals = recentOverheals
        };
    }

    private static string ResolveOverhealSpellName(string spellName, Lumina.Excel.ExcelSheet<LuminaAction>? actionSheet)
    {
        // Format is "Action{actionId}".
        if (spellName.StartsWith("Action") && uint.TryParse(spellName.AsSpan(6), out var actionId))
        {
            return actionSheet?.GetRowOrDefault(actionId)?.Name.ToString() ?? spellName;
        }
        return spellName;
    }

    public void ClearHistory()
    {
        _actionTracker.Clear();
    }

    public void ResetOverhealStatistics()
    {
        _combatEventService.ResetOverhealStatistics();
    }

    public string GetActionName(uint actionId)
    {
        var actionSheet = _dataManager.GetExcelSheet<LuminaAction>();
        var row = actionSheet?.GetRowOrDefault(actionId);
        return row?.Name.ToString() ?? $"Action {actionId}";
    }

    public string GetPlayerStatsDebugInfo()
    {
        var player = _objectTable.LocalPlayer;
        if (player == null)
            return "No player";

        return _playerStatsService.GetDebugInfo(player.Level);
    }

    /// <summary>0 when not logged in.</summary>
    public byte GetPlayerLevel()
    {
        return _objectTable.LocalPlayer?.Level ?? 0;
    }

    /// <summary>0 when not logged in.</summary>
    public uint GetJobId()
        => _objectTable.LocalPlayer?.ClassJob.RowId ?? 0;

    /// <summary>
    /// Abilities the job's checklist expects at the current level. Learned == false means level-met but unusable,
    /// usually an unfinished job quest. Empty for jobs with no checklist.
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<AbilityUnlockStatus> GetAbilityUnlockStatus()
    {
        var level = GetPlayerLevel();
        var groups = Data.SpellChecklistRegistry.GetChecklist(GetJobId());
        var seen = new System.Collections.Generic.HashSet<uint>();
        var result = new System.Collections.Generic.List<AbilityUnlockStatus>();
        foreach (var group in groups)
        {
            foreach (var action in group.GetActions(level))
            {
                if (action.ActionId == 0 || !seen.Add(action.ActionId))
                    continue;

                var learned = _actionService.IsActionLearned(action.ActionId);
                var (quest, questDone) = UnlockQuestFor(action.ActionId);

                // Learned through its level-learned upgrade, not its own quest.
                string? upgradeName = null;
                byte upgradeLevel = 0;
                if (learned && quest != null && !questDone)
                {
                    var adjusted = _actionService.GetAdjustedActionId(action.ActionId);
                    if (adjusted != action.ActionId
                        && _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(adjusted) is { } up)
                    {
                        upgradeName = up.Name.ExtractText();
                        upgradeLevel = up.ClassJobLevel;
                    }
                }

                result.Add(new AbilityUnlockStatus(
                    action.Name, action.MinLevel, action.ActionId, learned, quest, upgradeName, upgradeLevel));
            }
        }
        return result;
    }

    /// <summary>Unlock link ids above 0x10000 are quests. (null, true) when no quest gates the action.</summary>
    private (string? Quest, bool Done) UnlockQuestFor(uint actionId)
    {
        try
        {
            var row = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(actionId);
            var link = row?.UnlockLink.RowId ?? 0;
            if (link <= 0x10000)
                return (null, true);

            var name = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Quest>()?.GetRowOrDefault(link)?.Name.ExtractText();
            return (string.IsNullOrWhiteSpace(name) ? $"quest #{link - 0x10000}" : name,
                Daedalus.Services.Action.ActionUnlockHelper.IsUnlockLinkSatisfied(link));
        }
        catch
        {
            return (null, true);
        }
    }

    /// <summary>Leaves history and GCD uptime alone.</summary>
    public void ClearSpellUsageCounts()
        => _actionTracker.ClearSpellUsageCounts();

    public SpellSelectionDebug? GetLastSpellSelection()
    {
        return _healingSpellSelector.LastSelection;
    }

    public SpellStatusSnapshot GetSpellStatus(byte playerLevel, RoleDebugTab tab)
    {
        var jobId = SpellChecklistRegistry.NormalizeJobId(GetJobId());
        return _spellStatusService.GetSnapshot(jobId, playerLevel, tab);
    }

    public AresDebugState? GetAresDebugState()
    {
        return (_rotationManager.ActiveRotation as Ares)?.AresDebug;
    }

    public NyxDebugState? GetNyxDebugState()
    {
        return (_rotationManager.ActiveRotation as Nyx)?.NyxDebug;
    }

    public ThemisDebugState? GetThemisDebugState()
    {
        return (_rotationManager.ActiveRotation as Themis)?.ThemisDebug;
    }

    public HephaestusDebugState? GetHephaestusDebugState()
    {
        return (_rotationManager.ActiveRotation as Hephaestus)?.HephaestusDebug;
    }

    public CommonDebugState? GetApolloDebugState()
    {
        return (_rotationManager.ActiveRotation as Apollo)?.DebugState;
    }

    public AsclepiusDebugState? GetAsclepiusDebugState()
    {
        return (_rotationManager.ActiveRotation as Asclepius)?.AsclepiusDebug;
    }

    public AthenaDebugState? GetAthenaDebugState()
    {
        return (_rotationManager.ActiveRotation as Athena)?.AthenaDebug;
    }

    public AstraeaDebugState? GetAstraeaDebugState()
    {
        return (_rotationManager.ActiveRotation as Astraea)?.AstraeaDebug;
    }

    public ZeusDebugState? GetZeusDebugState()
    {
        return (_rotationManager.ActiveRotation as Zeus)?.ZeusDebug;
    }

    public HermesDebugState? GetHermesDebugState()
    {
        return (_rotationManager.ActiveRotation as Hermes)?.HermesDebug;
    }

    public NikeDebugState? GetNikeDebugState()
    {
        return (_rotationManager.ActiveRotation as Nike)?.NikeDebug;
    }

    public Daedalus.Rotation.ProteusCore.Context.ProteusDebugState? GetProteusDebugState()
    {
        return (_rotationManager.ActiveRotation as Proteus)?.ProteusDebug;
    }

    public KratosDebugState? GetKratosDebugState()
    {
        return (_rotationManager.ActiveRotation as Kratos)?.KratosDebug;
    }

    public ThanatosDebugState? GetThanatosDebugState()
    {
        return (_rotationManager.ActiveRotation as Thanatos)?.ThanatosDebug;
    }

    public EchidnaDebugState? GetEchidnaDebugState()
    {
        return (_rotationManager.ActiveRotation as Echidna)?.EchidnaDebug;
    }

    public PrometheusDebugState? GetPrometheusDebugState()
    {
        return (_rotationManager.ActiveRotation as Prometheus)?.PrometheusDebug;
    }

    public CalliopeDebugState? GetCalliopeDebugState()
    {
        return (_rotationManager.ActiveRotation as Calliope)?.CalliopeDebug;
    }

    public TerpsichoreDebugState? GetTerpsichoreDebugState()
    {
        return (_rotationManager.ActiveRotation as Terpsichore)?.TerpsichoreDebug;
    }

    public HecateDebugState? GetHecateDebugState()
    {
        return (_rotationManager.ActiveRotation as Hecate)?.HecateDebug;
    }

    public PersephoneDebugState? GetPersephoneDebugState()
    {
        return (_rotationManager.ActiveRotation as Persephone)?.PersephoneDebug;
    }

    public CirceDebugState? GetCirceDebugState()
    {
        return (_rotationManager.ActiveRotation as Circe)?.CirceDebug;
    }

    public IrisDebugState? GetIrisDebugState()
    {
        return (_rotationManager.ActiveRotation as Iris)?.IrisDebug;
    }
}
