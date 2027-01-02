using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using Dalamud.Game.ClientState.Objects;
using Daedalus.Services.Targeting;

namespace Daedalus.Ipc;

/// <summary>
/// Questionable kill-step bridge. Without a combat module Questionable never targets kill mobs and
/// waits at the Combat step. This reads <c>Questionable.IsRunning</c> and
/// <c>Questionable.GetCurrentStepData</c>; while a Combat step runs it holds the external-combat override
/// and targets enemies fighting us first, then the nearest mob with the game's gold quest nameplate icon.
/// </summary>
/// <remarks>
/// Step data has no kill-target data ids, so the quest icon is the filter. A missing Questionable or an
/// IPC error reads as no combat step.
/// </remarks>
public sealed class QuestionableIpc : IDisposable
{
    private const string PluginInternalName = "Questionable";
    private const float KillTargetScanRangeYalms = 30f;
    // Wider than the kill scan so a mob lagging behind during navigation does not flap cleanup at the boundary.
    private const float CleanupScanRangeYalms = 40f;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly Configuration _configuration;
    private readonly IPluginLog _log;
    private readonly ITargetManager _targetManager;
    private readonly ITargetingService _targetingService;
    private readonly IObjectTable _objectTable;
    private readonly AutomationOverrideTracker _tracker = new();
    private readonly FreshPullSettleGate _pullGate = new();
    private readonly Stopwatch _pollClock = Stopwatch.StartNew();

    private ICallGateSubscriber<bool>? _isRunning;
    private ICallGateSubscriber<StepData?>? _getStepData;
    private bool? _lastLoggedActive;
    private bool _questionableRunning;
    private string _currentQuestId = "";

    /// <summary>Quest id of the active combat step, or "".</summary>
    public string CurrentQuestId => _currentQuestId;

    public event Action<bool>? OverrideChanged;

    public QuestionableIpc(
        IDalamudPluginInterface pluginInterface,
        Configuration configuration,
        IPluginLog log,
        ITargetManager targetManager,
        ITargetingService targetingService,
        IObjectTable objectTable)
    {
        _pluginInterface = pluginInterface;
        _configuration = configuration;
        _log = log;
        _targetManager = targetManager;
        _targetingService = targetingService;
        _objectTable = objectTable;
    }

    /// <summary>Framework thread; throttled to once per second.</summary>
    public void Update()
    {
        if (_pollClock.Elapsed < PollInterval)
            return;
        _pollClock.Restart();

        var combatStep = ReadCombatStepActive();

        // While Questionable runs, anything engaged on us is killed before the override is released.
        var cleanup = !combatStep && IsAggroCleanupNeeded();

        // Flagged mobs do not always line up with a Combat step (Questionable can sit at a Wait step
        // with objective mobs still flagged), so any flagged mob in range is a kill order while it runs.
        var flaggedHunt = !combatStep && !cleanup && HasQuestFlaggedMobNearby();
        var active = combatStep || cleanup || flaggedHunt;

        if (active != _lastLoggedActive)
        {
            _log.Debug("[AutomationBridge:Questionable] active={0} (combatStep={1}, cleanup={2}, flaggedHunt={3}, quest {4})",
                active, combatStep, cleanup, flaggedHunt, _currentQuestId);
            _lastLoggedActive = active;
        }

        switch (_tracker.Observe(active))
        {
            case AutomationOverrideTracker.OverrideAction.Assert:
                if (!_configuration.ExternalCombatOverride)
                {
                    _configuration.ExternalCombatOverride = true;
                    ExternalCombatOverrideState.Source = "Questionable";
                    _log.Info("Questionable {0} — external-combat override on.",
                        combatStep ? "combat step" : cleanup ? "aggro cleanup" : "flagged objective mobs");
                    OverrideChanged?.Invoke(true);
                }
                break;

            case AutomationOverrideTracker.OverrideAction.Clear:
                if (_configuration.ExternalCombatOverride)
                {
                    _configuration.ExternalCombatOverride = false;
                    ExternalCombatOverrideState.Source = "";
                    _log.Info("Questionable combat done — external-combat override off.");
                    OverrideChanged?.Invoke(false);
                }
                break;
        }

        if (MayAcquireKillTarget(active, _configuration.EffectiveEnabled))
            TryAcquireKillTarget(allowQuestFlagged: combatStep || flaggedHunt);
    }

    /// <summary>
    /// Targets only while Daedalus is on: otherwise every poll would put an enemy back as the hard
    /// target and the player could not target anything else.
    /// </summary>
    internal static bool MayAcquireKillTarget(bool bridgeActive, bool daedalusEffectivelyEnabled)
        => bridgeActive && daedalusEffectivelyEnabled;

    private bool HasQuestFlaggedMobNearby()
    {
        if (!_questionableRunning)
            return false;

        var player = _objectTable.LocalPlayer;
        if (player == null || player.CurrentHp == 0)
            return false;

        return _targetingService.FindNearestQuestFlaggedEnemy(KillTargetScanRangeYalms, player) != null;
    }

    private bool IsAggroCleanupNeeded()
    {
        if (!_questionableRunning)
            return false;

        var player = _objectTable.LocalPlayer;
        if (player == null || player.CurrentHp == 0)
            return false;

        if ((player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) == 0)
            return false;

        return _targetingService.FindNearestAggroedEnemy(CleanupScanRangeYalms, player) != null;
    }

    /// <summary>
    /// With no enemy targeted, targets the nearest enemy aggroed on us, else (when allowed) the nearest
    /// quest-flagged mob once the settle gate allows a fresh pull. Idle unflagged mobs are never pulled.
    /// </summary>
    private void TryAcquireKillTarget(bool allowQuestFlagged)
    {
        var player = _objectTable.LocalPlayer;
        if (player == null || player.CurrentHp == 0)
            return;

        if ((player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0)
            _pullGate.ReportCombatContact();

        if (_targetingService.GetUserEnemyTarget() != null)
            return;

        var candidate = _targetingService.FindNearestAggroedEnemy(CleanupScanRangeYalms, player);
        if (candidate != null)
        {
            // Counts as contact even in the frames before the InCombat flag catches up.
            _pullGate.ReportCombatContact();
        }
        else if (allowQuestFlagged && _pullGate.CanFreshPull())
        {
            candidate = _targetingService.FindNearestQuestFlaggedEnemy(KillTargetScanRangeYalms, player);
        }

        if (candidate == null)
            return;

        Daedalus.Services.Targeting.ManualControlGrace.RecordOwnWrite(candidate.GameObjectId);
        _targetManager.Target = candidate;
        _log.Debug("[AutomationBridge:Questionable] targeted kill candidate {0} (NameId {1})",
            candidate.Name, candidate.NameId);
    }

    private bool ReadCombatStepActive()
    {
        _currentQuestId = "";
        _questionableRunning = false;

        if (!IsQuestionableLoaded())
            return false;

        try
        {
            _isRunning ??= _pluginInterface.GetIpcSubscriber<bool>("Questionable.IsRunning");
            if (!_isRunning.InvokeFunc())
                return false;
            _questionableRunning = true;

            _getStepData ??= _pluginInterface.GetIpcSubscriber<StepData?>("Questionable.GetCurrentStepData");
            var step = _getStepData.InvokeFunc();
            var combat = string.Equals(step?.InteractionType, "Combat", StringComparison.OrdinalIgnoreCase);
            _currentQuestId = combat ? step!.QuestId : "";
            return combat;
        }
        catch (Exception ex)
        {
            if (_lastLoggedActive != false)
                _log.Debug("[AutomationBridge:Questionable] IPC unavailable ({0}) — reading idle.", ex.GetType().Name);
            return false;
        }
    }

    private bool IsQuestionableLoaded()
    {
        try
        {
            return _pluginInterface.InstalledPlugins.Any(p =>
                p.InternalName.Equals(PluginInternalName, StringComparison.OrdinalIgnoreCase) && p.IsLoaded);
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        // Release the override only if this bridge was active.
        if (_tracker.Observe(false) == AutomationOverrideTracker.OverrideAction.Clear)
        {
            _configuration.ExternalCombatOverride = false;
            ExternalCombatOverrideState.Source = "";
        }
    }

    /// <summary>
    /// Allows a fresh (not yet aggroed) pull only after a calm window with no combat contact, so the
    /// next flagged mob is not pulled the moment the last one dies.
    /// </summary>
    public sealed class FreshPullSettleGate
    {
        public const float SettleSeconds = 3f;

        internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

        private DateTime _lastCombatContactUtc = DateTime.MinValue;

        public void ReportCombatContact() => _lastCombatContactUtc = UtcNow();

        public bool CanFreshPull() => (UtcNow() - _lastCombatContactUtc).TotalSeconds >= SettleSeconds;
    }

    /// <summary>
    /// Copy of Questionable's IPC StepData. Dalamud converts IPC types by serialization, so names and
    /// types must match Questionable's.
    /// </summary>
    public sealed class StepData
    {
        public string QuestId { get; set; } = "";
        public byte Sequence { get; set; }
        public int Step { get; set; }
        public string InteractionType { get; set; } = "";
        public Vector3? Position { get; set; }
        public uint TerritoryId { get; set; }
    }
}
