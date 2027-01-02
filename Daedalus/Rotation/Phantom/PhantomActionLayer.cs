using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Occult;
using Daedalus.Timeline;
using FFXIVClientStructs.FFXIV.Client.Game.Event;

namespace Daedalus.Rotation.Phantom;

/// <summary>
/// Occult Crescent phantom job actions, run by BaseRotation before and after the job's modules. Each push is also
/// gated on phantom level, the action being on the duty bar, and the rotation-lockout status list.
/// </summary>
public sealed class PhantomActionLayer
{
    // Lower wins. An Oracle card goes first: its offer lasts 3-5s.
    private const int PrioOracleCard = 5;
    private const int PrioEmergencySustain = 10;
    private const int PrioRaise = 15;
    private const int PrioSelfMit = 20;
    private const int PrioInterrupt = 30;
    private const int PrioMpRestore = 40;
    private const int PrioPartyBuff = 50;
    private const int PrioDamage = 300;

    private const float InterruptMeleeRangeYalms = 5f;
    private const float RangeBufferYalms = 0.5f;

    private const ushort RaisePendingStatusId = 148;
    private const float RaiseRangeSquared = 900f; // 30y
    private const int RaiseCastMs = 8000;

    /// <summary>Chemist's Revive, a hard cast at phantom Lv3.</summary>
    private const uint ChemistReviveId = 41634;

    /// <summary>Phantom White Mage's Occult Raise: instant, and works under Resurrection Restricted.</summary>
    private const uint OccultRaiseId = 49070;

    private readonly ActionService _actionService;
    private readonly Configuration _configuration;
    private readonly PhantomJobService _phantomJobs;
    private readonly IBurstWindowService? _burstWindows;
    private readonly RotationScheduler _scheduler;
    private readonly IPluginLog _log;

    private readonly Dictionary<uint, AbilityBehavior> _behaviorCache = [];
    private readonly List<string> _pushRejects = [];

    /// <summary>Cancels the cast in progress (UIState Hotbar.CancelCast, as BossMod does). Null in tests.</summary>
    public Action? CancelCast { get; set; }

    private bool _isHealerThisFrame;
    private bool _healCallThisFrame;
    private DateTime _lastHealCallCancel = DateTime.MinValue;

    private readonly ResistedDebuffMemory _slowgaResisted = new(41621); // Occult Slowga

    private readonly ResistedDebuffMemory _mageMasherResisted = new(41624); // Occult Mage Masher

    /// <summary>Occult Mage Masher's debuff on the enemy (-10% magic attack, 60s).</summary>
    private const uint MageMasherStatusId = 4259;

    private readonly ResistedDebuffMemory _dispelResisted = new(41622); // Occult Dispel

    /// <summary>Keyed by enemy entity id.</summary>
    private readonly Dictionary<uint, DateTime> _lastDispelAt = [];

    /// <summary>An Oracle card or Starfall's Invulnerability is queued: it takes the weave slot before the job's modules.</summary>
    private bool _oracleCardQueuedThisFrame;

    /// <summary>The card whose "should be played but was not queued" line has been logged.</summary>
    private uint _oracleCardRefusalLogged;

    /// <summary>Phantom Doom casts per enemy entity id.</summary>
    private readonly Dictionary<uint, int> _phantomDoomAttempts = [];

    private DateTime _lastTreasuresightUtc = DateTime.MinValue;
    private DateTime _lastResistPrune = DateTime.MinValue;

    /// <summary>
    /// Deliberate reasons an action was not pushed (a buff still up), kept apart from <see cref="_pushRejects"/> so they
    /// never read as blocked. Reported only when nothing is blocked.
    /// </summary>
    private readonly List<string> _pushHolds = [];

    /// <summary>When each body was first seen dead, so the raise can stop deferring to a living healer.</summary>
    private readonly Dictionary<ulong, DateTime> _deadSince = [];

    /// <summary>MinValue when never.</summary>
    private DateTime _lastEngineSteerUtc = DateTime.MinValue;
    private bool _dispatchedThisFrame;

    /// <summary>A queued raise may take a job weave; everything else the layer queues yields to the job.</summary>
    private bool _raiseQueuedThisFrame;

    /// <summary>A buff is up whose GCD should not be spent on a phantom action.</summary>
    private uint? _gcdHoldStatusThisFrame;

    /// <summary>Phantom Red Mage's Dualcast is up: the next phantom spell is instant.</summary>
    private bool _dualcastThisFrame;

    /// <summary>Set per frame, since TryPush is not handed the config.</summary>
    private Config.PhantomConfig? _configThisFrame;

    /// <summary>So the dispatch can face the raise target first.</summary>
    private ulong _raiseTargetIdThisFrame;

    /// <summary>
    /// Consecutive checks where a raise sat queued with the GCD busy. A few is normal; a growing streak means
    /// the layer never sees the GCD open.
    /// </summary>
    private int _raiseGcdBusySamples;
    private bool _framePrepared;
    private bool _isMovingThisFrame;

    public PhantomActionLayer(
        ActionService actionService,
        IJobGauges jobGauges,
        Configuration configuration,
        PhantomJobService phantomJobs,
        ITimelineService? timelineService,
        IErrorMetricsService? errorMetrics,
        IPluginLog log,
        IBurstWindowService? burstWindows = null)
    {
        _actionService = actionService;
        _configuration = configuration;
        _phantomJobs = phantomJobs;
        _burstWindows = burstWindows;
        _log = log;
        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);
    }

    /// <summary>
    /// Runs before the job's modules: collects every band and takes the GCD for phantom GCDs, which would
    /// otherwise never win a window (RSR also checks duty actions first). Never throws.
    /// </summary>
    public void ExecutePreModules(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        try
        {
            _framePrepared = false;
            PreModulesCore(ctx, isMoving, inCombat);
        }
        catch (Exception ex)
        {
            // A throw leaves _framePrepared false, so the post pass would not update the status either.
            ReportFault("pre-modules", ex);
        }
    }

    /// <summary>Runs after the job's modules: queued phantom oGCDs go into leftover weave slots. Never throws.</summary>
    public void ExecutePostModules(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        try
        {
            if (!_framePrepared)
                return;

            // Live ActionService state: the context's CanExecute flags are from before the job's modules ran.
            if (_actionService.CanExecuteOgcd)
                _scheduler.DispatchOgcd(ctx);
            if (_actionService.CanExecuteGcd)
                _scheduler.DispatchGcd(ctx);

            var gcdQueue = _scheduler.InspectGcdQueue();
            var ogcdQueue = _scheduler.InspectOgcdQueue();
            var queued = gcdQueue.Count + ogcdQueue.Count;

            _phantomJobs.LayerLastEvent = _dispatchedThisFrame
                ? "dispatched"
                : queued > 0
                    ? DescribeQueueStall(gcdQueue.Count, ogcdQueue.Count)
                    : _pushRejects.Count > 0
                        ? $"blocked — {_pushRejects[0]}"
                        : _pushHolds.Count > 0
                            ? $"holding — {_pushHolds[0]}"
                            : "idle — nothing eligible";

            // The summary names only the first reason; the Duty tab shows all of them.
            _phantomJobs.LayerBlockedReasons = [.. _pushRejects];
            _phantomJobs.LayerHoldReasons = [.. _pushHolds];
            _phantomJobs.LayerIsMoving = _isMovingThisFrame;
            _phantomJobs.LayerDualcast = _dualcastThisFrame;
        }
        catch (Exception ex)
        {
            ReportFault("post-modules", ex);
        }
    }

    private string DescribeQueueStall(int gcdQueued, int ogcdQueued)
    {
        if (gcdQueued > 0 && !_actionService.CanExecuteGcd)
            return $"waiting — {gcdQueued} GCD queued, GCD not ready";
        if (ogcdQueued > 0 && !_actionService.CanExecuteOgcd)
            return $"waiting — {ogcdQueued} oGCD queued, no weave slot";

        // A slot was free and nothing went out, so the scheduler refused it.
        return $"waiting — {gcdQueued + ogcdQueued} queued, scheduler refused (range/LoS/facing?)";
    }

    private void ReportFault(string stage, Exception ex)
    {
        _log.Warning(ex, $"PhantomActionLayer: {stage} failed");
        _phantomJobs.LayerLastEvent = $"FAULTED in {stage} — {ex.GetType().Name}: {ex.Message}";
    }

    /// <summary>Fed from CombatEventService.OnLocalActionOnTarget.</summary>
    public void NotifyLocalActionOutcome(uint actionId, uint targetEntityId, Daedalus.Services.LocalActionOutcome outcome)
    {
        var before = _slowgaResisted.Count;
        _slowgaResisted.Observe(actionId, targetEntityId, outcome);
        if (_slowgaResisted.Count > before)
            DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"Occult Slowga resisted ({outcome}) — not recasting on that enemy");

        before = _dispelResisted.Count;
        _dispelResisted.Observe(actionId, targetEntityId, outcome);
        if (_dispelResisted.Count > before)
            DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"Occult Dispel had no effect ({outcome}) — not retrying on that enemy");

        before = _mageMasherResisted.Count;
        _mageMasherResisted.Observe(actionId, targetEntityId, outcome);
        if (_mageMasherResisted.Count > before)
            DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"Occult Mage Masher resisted ({outcome}) — not recasting on that enemy");
    }

    private void PreModulesCore(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        var cfg = _configuration.Occult;

        if (_slowgaResisted.Count + _mageMasherResisted.Count + _dispelResisted.Count + _lastDispelAt.Count
                + _phantomDoomAttempts.Count > 0
            && (DateTime.UtcNow - _lastResistPrune).TotalSeconds >= 10)
        {
            _lastResistPrune = DateTime.UtcNow;
            Func<uint, bool> alive = id => ctx.ObjectTable.SearchByEntityId(id) is IBattleChara { IsDead: false };
            _slowgaResisted.Prune(alive);
            _mageMasherResisted.Prune(alive);
            _dispelResisted.Prune(alive);
            foreach (var id in _lastDispelAt.Keys.Where(id => !alive(id)).ToList())
                _lastDispelAt.Remove(id);
            foreach (var id in _phantomDoomAttempts.Keys.Where(id => !alive(id)).ToList())
                _phantomDoomAttempts.Remove(id);
        }

        // The post pass will not run, so the status is set here.
        if (!cfg.EnablePhantomActions)
        {
            _phantomJobs.LayerLastEvent = "off — phantom actions disabled in settings";
            return;
        }

        if (!_phantomJobs.IsInOccultCrescent)
        {
            _phantomJobs.LayerLastEvent = "off — not in the Occult Crescent";
            return;
        }

        var (job, level) = _phantomJobs.GetActiveJob();
        if (job == PhantomJob.None || level == 0)
        {
            _phantomJobs.LayerLastEvent = "held — no phantom job";
            return;
        }

        if (inCombat && FindLockoutStatus() is { } lockoutId)
        {
            _phantomJobs.LayerLastEvent = $"held — lockout status {lockoutId}";
            return;
        }

        // Buff-preservation statuses only hold GCDs; oGCDs such as Occult Libra still fire.
        _gcdHoldStatusThisFrame = inCombat ? FindGcdHoldStatus() : null;

        // Phantom Dualcast makes the next spell instant for 15s but is cancelled by any non-ability action,
        // so the job's next weaponskill would waste it. Not on a Red Mage main job, whose Dualcast is its own.
        _dualcastThisFrame = job == PhantomJob.PhantomRedMage
            && ctx.Player.ClassJob.RowId != Daedalus.Data.JobRegistry.RedMage
            && HasAnyStatus(ctx.Player, PhantomActions.DualcastStatusIds);

        var player = ctx.Player;
        var selfHpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;

        _scheduler.Reset();
        _dispatchedThisFrame = false;
        _raiseQueuedThisFrame = false;
        _oracleCardQueuedThisFrame = false;
        _isMovingThisFrame = isMoving;
        _configThisFrame = cfg;

        // Rage's calm gate reads this.
        if (Daedalus.Rotation.Base.RotationServices.MovementArbiter?.IsExternalMovementActive == true)
            _lastEngineSteerUtc = DateTime.UtcNow;
        _pushRejects.Clear();
        _pushHolds.Clear();
        _framePrepared = true;

        AnswerHealCall(ctx);

        PushSurvival(ctx, cfg, job, level, selfHpPct, inCombat);
        PushSelfMit(ctx, job, level, selfHpPct, inCombat);
        PushInterrupts(ctx, job, level, inCombat);
        PushMpRestore(ctx, cfg, job, level, inCombat);
        PushPhantomRaise(ctx, cfg, job, level);
        PushPartyBuffs(ctx, job, level, inCombat);
        PushOutOfCombat(ctx, cfg, job, level, inCombat);
        PushDamage(ctx, cfg, job, level, inCombat);
        PushStateMachines(ctx, cfg, job, level, selfHpPct, inCombat);

        // A raise takes a weave slot before the job's weaves, which would otherwise use every slot.
        if (_raiseQueuedThisFrame && _actionService.CanExecuteOgcd)
        {
            var prevOgcd = ctx.TargetingService.SwapHardTargetForSubmit(_raiseTargetIdThisFrame);
            _actionService.FaceTarget(_raiseTargetIdThisFrame);
            _scheduler.DispatchOgcd(ctx);
            ctx.TargetingService.RestoreHardTargetAfterSubmit(prevOgcd, _raiseTargetIdThisFrame);
        }

        // An Oracle card's offer lasts 3-5s, longer than a job in burst leaves a weave slot free.
        if (_oracleCardQueuedThisFrame && !_raiseQueuedThisFrame && _actionService.CanExecuteOgcd)
            _scheduler.DispatchOgcd(ctx);

        // Phantom GCDs take the GCD before the job's filler, except while the job has a raise or an urgent heal
        // to cast. Our own raise still goes: Occult Raise is a Spell (ActionCategory 2) and sits in the GCD queue
        // although it is instant.
        if (!_raiseQueuedThisFrame)
            _raiseGcdBusySamples = 0;

        if (_actionService.CanExecuteGcd && (_raiseQueuedThisFrame || (!RaisePendingForJob(ctx) && !_healCallThisFrame)))
        {
            // Auto-face turns toward the hard target (the enemy) and the job's next GCD turns back the same frame,
            // so the raise target is swapped in as the hard target for just this submit. EnsureHardTarget's
            // enemy filters drop a body, so recovery cannot do it.
            var prevTarget = 0ul;
            if (_raiseQueuedThisFrame)
            {
                prevTarget = ctx.TargetingService.SwapHardTargetForSubmit(_raiseTargetIdThisFrame);
                _actionService.FaceTarget(_raiseTargetIdThisFrame);
            }

            var gcdResult = _scheduler.DispatchGcd(ctx);

            if (_raiseQueuedThisFrame)
                ctx.TargetingService.RestoreHardTargetAfterSubmit(prevTarget, _raiseTargetIdThisFrame);

            // This is the raise's real attempt; by the post pass the job has used the window.
            if (_raiseQueuedThisFrame)
                ReportRaiseDispatchOutcome(gcdResult);
        }
        else if (_raiseQueuedThisFrame)
        {
            _raiseGcdBusySamples++;
            _phantomJobs.RaiseState += $" — GCD busy at check ({_raiseGcdBusySamples} in a row)";
        }
    }

    private void PushSurvival(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, float selfHpPct, bool inCombat)
    {
        var potionCount = _phantomJobs.GetItemCount(PhantomJobData.OccultPotionItemId);

        if (job == PhantomJob.Chemist)
        {
            // No reserve check: the reserve is kept back for this action.
            var potionTarget = cfg.ChemistPotionSelfOnly
                ? (PhantomBandRules.ShouldUsePotion(cfg, selfHpPct, potionCount, inCombat) ? ctx.Player : null)
                : (inCombat && potionCount > 0 ? FindPotionTarget(ctx, cfg.ChemistPotionHpPct) : null);

            if (potionTarget is not null)
            {
                if (potionTarget.GameObjectId == ctx.Player.GameObjectId)
                    TryPush(ctx, 41631, job, level, PrioEmergencySustain);
                else
                    TryPush(ctx, 41631, job, level, PrioEmergencySustain, potionTarget.GameObjectId, potionTarget);
            }

            var elixirCount = _phantomJobs.GetItemCount(PhantomJobData.OccultElixirItemId);
            if (PhantomBandRules.ShouldUseElixir(cfg, selfHpPct, elixirCount, inCombat))
                TryPush(ctx, 41635, job, level, PrioEmergencySustain + 1);
        }

        if (job == PhantomJob.Monk && PhantomBandRules.ShouldUseChakraForHp(cfg, selfHpPct, inCombat))
            TryPush(ctx, 41598, job, level, PrioEmergencySustain + 2);

        if (job == PhantomJob.Freelancer && PhantomBandRules.ShouldResuscitate(cfg, selfHpPct))
            TryPush(ctx, 41650, job, level, PrioEmergencySustain);

        // Pledge (Knight) is an invulnerability, so it goes ahead of the heals.
        if (job == PhantomJob.Knight && PhantomBandRules.ShouldPledge(cfg, selfHpPct, inCombat))
            TryPush(ctx, 41591, job, level, PrioEmergencySustain - 1, ctx.Player.GameObjectId);

        // Occult Heal (Knight) is an oGCD, so it goes ahead of Pray, a weaponskill.
        if (job == PhantomJob.Knight && PhantomBandRules.ShouldOccultHeal(cfg, selfHpPct, inCombat))
            TryPush(ctx, 41590, job, level, PrioEmergencySustain + 2, ctx.Player.GameObjectId);

        if (job == PhantomJob.Knight && PhantomBandRules.ShouldPray(cfg, selfHpPct))
            TryPush(ctx, 41589, job, level, PrioEmergencySustain + 3);

        // Occult Cure II: Red Mage 49093, White Mage 49067 (the sheet has the name twice).
        if (PhantomBandRules.ShouldOccultCure(cfg, selfHpPct, inCombat))
        {
            if (job == PhantomJob.PhantomRedMage)
                TryPush(ctx, 49093, job, level, PrioEmergencySustain + 1, ctx.Player.GameObjectId);
            else if (job == PhantomJob.PhantomWhiteMage)
                TryPush(ctx, 49067, job, level, PrioEmergencySustain + 1, ctx.Player.GameObjectId);
        }

        if (job == PhantomJob.PhantomWhiteMage
            && PhantomBandRules.ShouldOccultCureIII(
                ctx.PartyHealthMetrics.avgHpPercent, ctx.PartyHealthMetrics.injuredCount, inCombat))
        {
            TryPush(ctx, 49068, job, level, PrioEmergencySustain + 2, ctx.Player.GameObjectId);
        }

        // Occult Blink (White Mage) voids the next magic hit, so it goes to the lowest member in the self-mit band
        // without it.
        if (job == PhantomJob.PhantomWhiteMage && inCombat)
        {
            var unblinked = RestoreCandidates(ctx)
                .Where(m => !HasAnyStatus(m.Chara, [PhantomActions.StatusIds.OccultBlink]))
                .ToList();
            var blinkId = PhantomBandRules.PickPotionTarget(
                unblinked.Select(m => new PhantomBandRules.PotionCandidate(
                    m.Chara.GameObjectId, m.Chara.CurrentHp, m.Chara.MaxHp, m.Distance, m.Chara.IsDead)),
                PhantomBandRules.SelfMitHpPct);
            if (blinkId is { } blinkFound)
            {
                var blinkTarget = unblinked.First(m => m.Chara.GameObjectId == blinkFound).Chara;
                TryPush(ctx, 49069, job, level, PrioSelfMit, blinkTarget.GameObjectId, blinkTarget);
            }
        }

        if (job == PhantomJob.Ranger
            && PhantomBandRules.ShouldUnicorn(inCombat,
                _actionService.PlayerHasStatus(PhantomActions.StatusIds.OccultUnicorn),
                selfHpPct, ctx.PartyHealthMetrics.avgHpPercent))
        {
            TryPush(ctx, 41602, job, level, PrioSelfMit);
        }

        // Earthen Wall (Summoner), a party barrier.
        if (job == PhantomJob.PhantomSummoner && PhantomBandRules.ShouldSelfMit(selfHpPct, inCombat))
            TryPush(ctx, 49082, job, level, PrioSelfMit);

        // Phantom Ninja: Image (49066, 120s) is kept for trouble; Smoke (49063, 90s on a 5s recast) is kept up.
        if (job == PhantomJob.PhantomNinja && inCombat)
        {
            if (PhantomBandRules.ShouldSelfMit(selfHpPct, inCombat))
                TryPush(ctx, 49066, job, level, PrioSelfMit);
            if (!_actionService.PlayerHasStatus(PhantomActions.StatusIds.Smoke))
                TryPush(ctx, 49063, job, level, PrioSelfMit + 1);
        }

        // Occult White Wind (Blue Mage).
        if (job == PhantomJob.PhantomBlueMage
            && PhantomBandRules.ShouldWhiteWind(ctx.PartyHealthMetrics.avgHpPercent, selfHpPct, inCombat))
        {
            TryPush(ctx, 49090, job, level, PrioEmergencySustain + 1);
        }
    }

    private void PushSelfMit(IRotationContext ctx, PhantomJob job, byte level, float selfHpPct, bool inCombat)
    {
        if (!PhantomBandRules.ShouldSelfMit(selfHpPct, inCombat))
            return;

        if (job == PhantomJob.Knight)
            TryPush(ctx, 41588, job, level, PrioSelfMit); // Phantom Guard
        if (job == PhantomJob.Gladiator)
            TryPush(ctx, 46595, job, level, PrioSelfMit); // Defend

        // Steadfast Stance (Dancer) on self: cast on a party member it dashes to them.
        if (job == PhantomJob.Dancer && !_actionService.PlayerHasStatus(PhantomActions.StatusIds.SteadfastStance))
            TryPush(ctx, 46604, job, level, PrioSelfMit, ctx.Player.GameObjectId);

        // Occult Mighty Guard (Blue Mage).
        if (job == PhantomJob.PhantomBlueMage && inCombat && selfHpPct < PhantomBandRules.SelfMitHpPct)
            TryPush(ctx, 49088, job, level, PrioSelfMit);
    }

    private void PushInterrupts(IRotationContext ctx, PhantomJob job, byte level, bool inCombat)
    {
        if (!inCombat)
            return;
        if (ctx.Player.TargetObject is not IBattleChara target || target.IsDead)
            return;

        var distance = System.Numerics.Vector3.Distance(ctx.Player.Position, target.Position)
                       - target.HitboxRadius;

        if (job == PhantomJob.Samurai
            && PhantomBandRules.ShouldInterrupt(target.IsCasting, target.IsCastInterruptible, distance, InterruptMeleeRangeYalms))
            TryPush(ctx, 41603, job, level, PrioInterrupt, target.GameObjectId); // Mineuchi

        if (job == PhantomJob.Bard
            && PhantomBandRules.ShouldInterrupt(target.IsCasting, target.IsCastInterruptible, distance, 25f))
            TryPush(ctx, 41609, job, level, PrioInterrupt, target.GameObjectId); // Romeo's Ballad
    }

    private void PushMpRestore(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, bool inCombat)
    {
        var player = ctx.Player;

        if (job == PhantomJob.Monk
            && PhantomBandRules.ShouldUseChakraForMp(cfg, player.CurrentMp, player.MaxMp, inCombat))
            TryPush(ctx, 41598, job, level, PrioMpRestore);

        if (job == PhantomJob.Chemist && inCombat)
        {
            var potionCount = _phantomJobs.GetItemCount(PhantomJobData.OccultPotionItemId);
            if (potionCount == 0)
                return;

            var etherTarget = cfg.ChemistEtherSelfOnly
                ? (PhantomBandRules.NeedsEther(player.CurrentMp, player.MaxMp, cfg.ChemistEtherMpThreshold) ? player : null)
                : FindEtherTarget(ctx, cfg.ChemistEtherMpThreshold);
            if (etherTarget is null)
                return;

            // Ether and Occult Potion use the same item; the HP reserve stays.
            if (!PhantomBandRules.HasPotionToSpareForEther(cfg, potionCount))
            {
                _pushHolds.Add($"Occult Ether held — {potionCount} Occult Potion(s) left, keeping {cfg.ChemistPotionReserve} for HP");
                return;
            }

            if (etherTarget.GameObjectId == player.GameObjectId)
                TryPush(ctx, 41633, job, level, PrioMpRestore + 1);
            else
                TryPush(ctx, 41633, job, level, PrioMpRestore + 1, etherTarget.GameObjectId, etherTarget);
        }
    }

    private static IBattleChara? FindEtherTarget(IRotationContext ctx, int mpThreshold)
    {
        var members = RestoreCandidates(ctx);
        var id = PhantomBandRules.PickEtherTarget(
            members.Select(m => new PhantomBandRules.EtherCandidate(
                m.Chara.GameObjectId, m.Chara.CurrentMp, m.Chara.MaxMp, m.Distance, m.Chara.IsDead)),
            mpThreshold);
        return id is { } found ? members.First(m => m.Chara.GameObjectId == found).Chara : null;
    }

    private static IBattleChara? FindPotionTarget(IRotationContext ctx, float hpFraction)
    {
        var members = RestoreCandidates(ctx);
        var id = PhantomBandRules.PickPotionTarget(
            members.Select(m => new PhantomBandRules.PotionCandidate(
                m.Chara.GameObjectId, m.Chara.CurrentHp, m.Chara.MaxHp, m.Distance, m.Chara.IsDead)),
            hpFraction);
        return id is { } found ? members.First(m => m.Chara.GameObjectId == found).Chara : null;
    }

    /// <summary>The player first, so an equal self wins ties, then each readable party member once.</summary>
    private static List<(IBattleChara Chara, float Distance)> RestoreCandidates(IRotationContext ctx)
    {
        var player = ctx.Player;
        var result = new List<(IBattleChara, float)> { (player, 0f) };
        var seen = new HashSet<ulong> { player.GameObjectId };

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is not IBattleChara chara || !seen.Add(chara.GameObjectId))
                continue;

            result.Add((chara, System.Numerics.Vector3.Distance(player.Position, chara.Position)));
        }

        return result;
    }

    private void PushPhantomRaise(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level)
    {
        var raiseId = job switch
        {
            PhantomJob.Chemist => ChemistReviveId,
            PhantomJob.PhantomWhiteMage => OccultRaiseId,
            _ => 0u,
        };
        if (raiseId == 0u)
        {
            PhantomRaiseState = "job has no raise";
            return;
        }

        if (!cfg.UsePhantomRaise)
        {
            PhantomRaiseState = "disabled in settings";
            return;
        }

        var (deadHealer, deadOther, livingHealer) = ScanPartyForRaise(ctx);

        // Occult Raise is instant (Cast100ms 0) with a 5s recast, so it never waits on a living healer.
        // Chemist's Revive is a hardcast and does.
        var instantRaise = raiseId == OccultRaiseId;
        if (instantRaise)
        {
            livingHealer = false;
        }
        else if (livingHealer && deadOther is not null
            && SecondsDown(deadOther.GameObjectId) > PhantomBandRules.LivingHealerGraceSeconds)
        {
            livingHealer = false;
            _pushRejects.Add("healer has not raised in time — stepping in");
        }

        var decision = PhantomBandRules.DecideRaise(cfg, deadHealer != null, deadOther != null, livingHealer);
        if (decision == PhantomRaiseDecision.None)
        {
            PhantomRaiseState = deadHealer is null && deadOther is null
                ? DescribeNoRaiseTarget(ctx)
                : $"holding — waiting on the healer ({SecondsDown(deadOther!.GameObjectId):F0}s)";
            return;
        }

        var target = decision == PhantomRaiseDecision.RaiseHealer ? deadHealer! : deadOther!;
        var targetId = (uint)target.GameObjectId;

        if (PartyCoordination?.IsRaiseTargetReservedByOther(targetId) == true)
        {
            _pushRejects.Add("raise target reserved by another toon");
            PhantomRaiseState = $"reserved by another toon — {target.Name?.TextValue}";
            return;
        }

        var castMs = raiseId == OccultRaiseId ? 0 : RaiseCastMs;

        _raiseTargetIdThisFrame = targetId;

        _raiseQueuedThisFrame = TryPush(ctx, raiseId, job, level, PrioRaise, target.GameObjectId, target,
            onExtraDispatched: () =>
                PartyCoordination?.ReserveRaiseTarget(targetId, raiseId, castMs, usingSwiftcast: false));

        var who = target.Name?.TextValue ?? "ally";
        PhantomRaiseState = _raiseQueuedThisFrame
            ? $"raising {who}{(instantRaise ? " (instant)" : string.Empty)}"
            : $"cannot raise {who} — {(_pushRejects.Count > 0 ? _pushRejects[^1] : "push refused")}";
    }

    /// <summary>Dead party members in raise range without a raise pending, split by role.</summary>
    private (IBattleChara? DeadHealer, IBattleChara? DeadOther, bool LivingHealerPresent) ScanPartyForRaise(
        IRotationContext ctx)
    {
        IBattleChara? deadHealer = null;
        IBattleChara? deadOther = null;
        var livingHealer = false;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is not IBattleChara chara || chara.GameObjectId == ctx.Player.GameObjectId)
                continue;

            var jobId = Daedalus.Rotation.Common.Helpers.TrustPartyRoleHelper.ResolveJobId(chara, ctx.PartyList);
            var isHealer = JobRegistry.IsHealer(jobId);

            if (!chara.IsDead)
            {
                if (isHealer)
                    livingHealer = true;
                continue;
            }

            if (HasStatus(chara, RaisePendingStatusId))
                continue;
            if (System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, chara.Position) > RaiseRangeSquared)
                continue;

            _deadSince.TryAdd(chara.GameObjectId, DateTime.UtcNow);

            if (isHealer)
                deadHealer ??= chara;
            else
                deadOther ??= chara;
        }

        PruneDeadSince(ctx);

        if (deadHealer is null && deadOther is null && _configuration.Occult.RaiseNonPartyPlayers)
            deadOther = FindDeadBystander(ctx);

        return (deadHealer, deadOther, livingHealer);
    }

    private void ReportRaiseDispatchOutcome(SchedulerDispatchResult result)
    {
        _raiseGcdBusySamples = 0;

        if (result.Dispatched
            && result.Winner is { } winner
            && (winner.Action.ActionId == OccultRaiseId || winner.Action.ActionId == ChemistReviveId))
        {
            _phantomJobs.RaiseState += " — dispatched";
            return;
        }

        foreach (var reason in result.GateFailReasons)
        {
            if (reason.StartsWith("Occult Raise", StringComparison.Ordinal)
                || reason.StartsWith("Revive", StringComparison.Ordinal))
            {
                _phantomJobs.RaiseState += $" — scheduler: {reason}";
                return;
            }
        }

        if (result.Dispatched)
            _phantomJobs.RaiseState += $" — lost the window to {result.Winner?.Action.Name}";
    }

    /// <summary>Writes the raise verdict to both the Occult and the Revive tab.</summary>
    private string PhantomRaiseState
    {
        set
        {
            _phantomJobs.RaiseState = value;
            Daedalus.Services.Diagnostics.ReviveDiagnostics.Report(
                Daedalus.Services.Diagnostics.ReviveSource.PhantomRaise, value);
        }
    }

    /// <summary>A healer main job has a raisable ally in range, so the layer must not take the GCD.</summary>
    private bool RaisePendingForJob(IRotationContext ctx)
    {
        var jobCanRaise = JobRegistry.IsHealer(ctx.Player.ClassJob.RowId);
        if (!jobCanRaise)
            return false;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is not IBattleChara chara || chara.GameObjectId == ctx.Player.GameObjectId)
                continue;
            if (!chara.IsDead)
                continue;
            if (HasStatus(chara, RaisePendingStatusId))
                continue;
            if (System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, chara.Position) > RaiseRangeSquared)
                continue;

            return PhantomBandRules.ShouldYieldGcdForRaise(jobCanRaise, raisableCorpseInRange: true);
        }

        return false;
    }

    /// <summary>The nearest dead player outside the party in raise range without a raise pending; never an NPC.</summary>
    private IBattleChara? FindDeadBystander(IRotationContext ctx)
    {
        if (ctx.ObjectTable is null)
            return null;

        IBattleChara? nearest = null;
        var nearestDistance = float.MaxValue;

        foreach (var obj in ctx.ObjectTable)
        {
            if (obj is not Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter pc)
                continue;
            if (pc.GameObjectId == ctx.Player.GameObjectId || !pc.IsDead)
                continue;
            if (HasStatus(pc, RaisePendingStatusId))
                continue;

            var distanceSquared = System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, pc.Position);
            if (distanceSquared > RaiseRangeSquared || distanceSquared >= nearestDistance)
                continue;

            nearest = pc;
            nearestDistance = distanceSquared;
        }

        return nearest;
    }

    /// <summary>Tells apart an empty party, a body beyond 30y, and a member that cannot be read.</summary>
    private string DescribeNoRaiseTarget(IRotationContext ctx)
    {
        var nearest = float.MaxValue;
        var unreadable = 0;

        foreach (var member in ctx.PartyList)
        {
            if (member is null || member.GameObject is null)
            {
                unreadable++;
                continue;
            }

            if (member.GameObject is not IBattleChara chara
                || chara.GameObjectId == ctx.Player.GameObjectId
                || !chara.IsDead)
            {
                continue;
            }

            if (HasStatus(chara, RaisePendingStatusId))
                return $"{chara.Name?.TextValue} already has a raise pending";

            var distance = System.Numerics.Vector3.Distance(ctx.Player.Position, chara.Position);
            if (distance < nearest)
                nearest = distance;
        }

        if (nearest < float.MaxValue)
            return $"dead ally {nearest:F0}y away — out of 30y range";

        if (unreadable > 0)
            return $"nobody down ({unreadable} party member(s) not readable from here)";

        return _configuration.Occult.RaiseNonPartyPlayers
            ? "nobody down (party or nearby)"
            : "nobody down in party (bystander raising is off)";
    }

    private double SecondsDown(ulong gameObjectId)
        => _deadSince.TryGetValue(gameObjectId, out var since)
            ? (DateTime.UtcNow - since).TotalSeconds
            : 0d;

    private void PruneDeadSince(IRotationContext ctx)
    {
        if (_deadSince.Count == 0)
            return;

        var stillDown = new HashSet<ulong>();
        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is IBattleChara chara && chara.IsDead)
                stillDown.Add(chara.GameObjectId);
        }

        if (stillDown.Count == _deadSince.Count)
            return;

        var gone = new List<ulong>();
        foreach (var id in _deadSince.Keys)
        {
            if (!stillDown.Contains(id))
                gone.Add(id);
        }

        foreach (var id in gone)
            _deadSince.Remove(id);
    }

    private void PushPartyBuffs(IRotationContext ctx, PhantomJob job, byte level, bool inCombat)
    {
        if (!inCombat)
            return;

        // Paced by the buff, not the recast (see TryPushBuff).
        switch (job)
        {
            case PhantomJob.Bard:
                TryPushBuff(ctx, 41608, job, level, PrioPartyBuff);     // Offensive Aria
                TryPushBuff(ctx, 41607, job, level, PrioPartyBuff + 1); // Mighty March
                TryPushBuff(ctx, 41610, job, level, PrioPartyBuff + 2); // Hero's Rime
                break;
            case PhantomJob.Geomancer:
                TryPushBuff(ctx, 41611, job, level, PrioPartyBuff);     // Battle Bell
                TryPushBuff(ctx, 41619, job, level, PrioPartyBuff + 1); // Ringing Respite
                break;
            case PhantomJob.Ranger:
                var burst = PhantomBandRules.AimBurstAction(ctx.Player.ClassJob.RowId, ctx.Player.Level);
                var burstIn = burst != 0 ? _actionService.GetCooldownRemaining(burst) : 0f;
                if (PhantomBandRules.HoldsAimForBurst(burstIn))
                    _pushHolds.Add($"Phantom Aim held — your burst is {burstIn:0}s away");
                else
                    TryPushBuff(ctx, 41599, job, level, PrioPartyBuff);
                break;
            case PhantomJob.MysticKnight:
                TryPushBuff(ctx, 46590, job, level, PrioPartyBuff);     // Magic Shell
                break;
        }
    }

    private void PushOutOfCombat(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, bool inCombat)
    {
        if (inCombat)
            return;

        // Any action pressed while mounted dismounts the character.
        if (Daedalus.Rotation.Base.RotationServices.Condition?[
                Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted] == true)
            return;

        if (job == PhantomJob.Thief)
        {
            var enemy = ctx.TargetingService.GetUserEnemyTarget();
            var hasEnemy = enemy is { IsDead: false };
            var distance = hasEnemy
                ? System.Numerics.Vector3.Distance(ctx.Player.Position, enemy!.Position) - enemy.HitboxRadius
                : float.MaxValue;
            if (PhantomBandRules.ShouldVigilance(inCombat,
                    _actionService.PlayerHasStatus(PhantomActions.StatusIds.Vigilance),
                    _actionService.PlayerHasStatus(PhantomActions.StatusIds.ForeseenOffense),
                    hasEnemy, distance))
            {
                TryPush(ctx, 41647, job, level, PrioPartyBuff);
            }
        }

        if (job == PhantomJob.Freelancer
            && PhantomBandRules.ShouldTreasuresight(cfg.UseTreasuresight, inCombat,
                (DateTime.UtcNow - _lastTreasuresightUtc).TotalSeconds))
        {
            TryPush(ctx, 41651, job, level, PrioDamage,
                onExtraDispatched: () => _lastTreasuresightUtc = DateTime.UtcNow);
        }
    }

    /// <summary>Jobs with cases in PushDamage's switch; keep in step. The burst hold is reported only for these.</summary>
    private static readonly HashSet<PhantomJob> DamageBandJobs =
    [
        PhantomJob.Berserker, PhantomJob.Samurai, PhantomJob.Cannoneer, PhantomJob.MysticKnight,
        PhantomJob.Gladiator, PhantomJob.Monk, PhantomJob.TimeMage, PhantomJob.Thief,
        PhantomJob.PhantomDragoon, PhantomJob.PhantomSummoner, PhantomJob.PhantomWhiteMage,
        PhantomJob.PhantomBlackMage, PhantomJob.PhantomRedMage, PhantomJob.PhantomNinja,
        PhantomJob.PhantomBlueMage,
        // Not Necromancer: Drain Touch fires before the hold.
    ];

    private void PushDamage(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, bool inCombat)
    {
        if (!inCombat)
            return;

        var target = ctx.TargetingService.GetUserEnemyTarget() ?? ctx.Player.TargetObject as IBattleChara;
        if (target is null || target.IsDead)
            return;

        var targetHpPct = target.MaxHp > 0 ? (float)target.CurrentHp / target.MaxHp : 1f;
        var distance = System.Numerics.Vector3.Distance(ctx.Player.Position, target.Position) - target.HitboxRadius;

        // Occult Libra (Red Mage) ignores the burst hold; only at enemies whose weakness is unknown.
        if (job == PhantomJob.PhantomRedMage
            && target is IBattleNpc libraTarget
            && TargetWeakness?.Invoke(libraTarget.NameId, libraTarget.Name?.TextValue) is null)
        {
            TryPush(ctx, 49094, job, level, PrioPartyBuff, target.GameObjectId, target);
        }

        // Time Mage utility ignores the burst hold: none of it deals damage.
        if (job == PhantomJob.TimeMage)
        {
            // Critical-encounter enemies cannot be slowed, so Slowga would be recast every GCD.
            var slowgaCe = IsCriticalEncounterMob(target);
            var slowgaResisted = _slowgaResisted.HasResisted(target.EntityId);
            if (PhantomBandRules.ShouldSlowga(
                    cfg, inCombat, HasAnyStatus(target, PhantomActions.SlowStatusIds), slowgaCe, slowgaResisted))
            {
                TryPush(ctx, 41621, job, level, PrioDamage + 1, target.GameObjectId, target);
            }
            else if (slowgaCe)
            {
                _pushRejects.Add("Occult Slowga — critical-encounter enemies cannot be slowed");
            }
            else if (slowgaResisted)
            {
                _pushRejects.Add("Occult Slowga — this enemy resisted it, not recasting");
            }

            var masherResisted = _mageMasherResisted.HasResisted(target.EntityId);
            if (PhantomBandRules.ShouldMageMasher(cfg, inCombat,
                    HasAnyStatus(target, [MageMasherStatusId]), masherResisted,
                    TimeToKill?.GetTtkSeconds(target) ?? float.MaxValue))
            {
                TryPush(ctx, 41624, job, level, PrioSelfMit, target.GameObjectId, target);
            }
            else if (masherResisted)
            {
                _pushRejects.Add("Occult Mage Masher — this enemy resisted it, not recasting");
            }

            var dispelTargetId = target.EntityId;
            var dispelledRecently = _lastDispelAt.TryGetValue(dispelTargetId, out var lastDispel)
                && (DateTime.UtcNow - lastDispel).TotalSeconds < PhantomBandRules.DispelRetrySeconds;
            if (PhantomBandRules.ShouldDispel(cfg, inCombat,
                    HasAnyStatus(target, PhantomActions.DispellableStatusIds), dispelledRecently,
                    _dispelResisted.HasResisted(dispelTargetId)))
            {
                TryPush(ctx, 41622, job, level, PrioDamage - 1, target.GameObjectId, target,
                    onExtraDispatched: () => _lastDispelAt[dispelTargetId] = DateTime.UtcNow);
            }

            if (PhantomBandRules.ShouldQuick(cfg, inCombat,
                    HasAnyStatus(ctx.Player, PhantomActions.InstantCastStatusIds),
                    HasAnyStatus(ctx.Player, PhantomActions.RedMageBurstStatusIds)))
            {
                TryPush(ctx, 41625, job, level, PrioPartyBuff);
            }
        }

        // Executes and sustain ignore the burst hold, as in RSR.
        if (job == PhantomJob.Thief && PhantomBandRules.ShouldSteal(targetHpPct))
            TryPush(ctx, 41645, job, level, PrioDamage, target.GameObjectId, target); // Steal

        // Drain Touch also grants the HP-floor buff the Doom nukes need, so it leads.
        if (job == PhantomJob.Necromancer)
        {
            TryPush(ctx, 49097, job, level, PrioDamage, target.GameObjectId, target); // Drain Touch
            PushNecromancerDoomNukes(ctx, cfg, job, level, target);
        }

        // A burst hold would outlast Dualcast, which the job's next weaponskill ends.
        var hold = !_dualcastThisFrame && PhantomBandRules.ShouldHoldDamage(
            cfg.SaveDamageForBurst,
            _burstWindows?.IsInBurstWindow ?? false,
            _burstWindows?.SecondsSinceLastBurstStart ?? -1f);
        if (hold)
        {
            // The state-machine jobs (Dancer, Oracle, Geomancer) run in a pass the hold does not touch.
            if (DamageBandJobs.Contains(job))
                _pushRejects.Add("damage held for burst window");
            return;
        }

        switch (job)
        {
            case PhantomJob.Berserker:
            {
                var rageHold = PhantomBandRules.RageHoldReason(
                    enemyCasting: AnyEnemyCastingNear(ctx, PhantomBandRules.RageCastWatchYalms),
                    secondsSinceEngineSteered: (DateTime.UtcNow - _lastEngineSteerUtc).TotalSeconds);
                if (rageHold is null)
                    TryPush(ctx, 41592, job, level, PrioDamage, target.GameObjectId, target);     // Rage
                else
                    _pushHolds.Add(rageHold);

                var deadlyBlowHold = PhantomBandRules.DeadlyBlowHoldReason(
                    rageSlotted: IsOnDutyBar(41592) && rageHold is null,
                    rageCooldownRemaining: _actionService.GetCooldownRemaining(41592),
                    pentUpRageRemaining: StatusRemaining(ctx.Player, PhantomActions.StatusIds.PentupRage));
                if (deadlyBlowHold is null)
                    TryPush(ctx, 41594, job, level, PrioDamage + 1, target.GameObjectId, target); // Deadly Blow
                else
                    _pushHolds.Add(deadlyBlowHold);
                break;
            }

            case PhantomJob.Samurai:
                if (_phantomJobs.GetItemCount(PhantomJobData.ZeninageCofferItemId) > 0)
                    TryPush(ctx, 41606, job, level, PrioDamage, target.GameObjectId, target); // Zeninage
                TryPush(ctx, 41605, job, level, PrioDamage + 1, target.GameObjectId, target); // Iainuki
                break;

            case PhantomJob.Cannoneer:
                TryPush(ctx, 41630, job, level, PrioDamage, target.GameObjectId, target);     // Silver Cannon
                if (cfg.CannoneerPreferDarkCannon)
                {
                    TryPush(ctx, 41628, job, level, PrioDamage + 1, target.GameObjectId, target); // Dark
                    TryPush(ctx, 41629, job, level, PrioDamage + 2, target.GameObjectId, target); // Shock
                }
                else
                {
                    TryPush(ctx, 41629, job, level, PrioDamage + 1, target.GameObjectId, target);
                    TryPush(ctx, 41628, job, level, PrioDamage + 2, target.GameObjectId, target);
                }
                TryPush(ctx, 41627, job, level, PrioDamage + 3, target.GameObjectId, target); // Holy Cannon
                TryPush(ctx, 41626, job, level, PrioDamage + 4, target.GameObjectId, target); // Phantom Fire
                break;

            case PhantomJob.MysticKnight:
                TryPush(ctx, 46593, job, level, PrioDamage, target.GameObjectId, target);     // Blazing Spellblade
                TryPush(ctx, 46592, job, level, PrioDamage + 1, target.GameObjectId, target); // Holy Spellblade
                TryPush(ctx, 46591, job, level, PrioDamage + 2, target.GameObjectId, target); // Sundering Spellblade
                break;

            case PhantomJob.Gladiator:
                TryPush(ctx, 46594, job, level, PrioDamage, target.GameObjectId, target);     // Finisher
                TryPush(ctx, 46596, job, level, PrioDamage + 1, target.GameObjectId, target); // Long Reach
                TryPush(ctx, 46597, job, level, PrioDamage + 2, target.GameObjectId, target); // Bladeblitz
                break;

            case PhantomJob.Monk:
                // Occult Counter is usable only right after a parry: its action status reads 0 only then
                // (RSR checks it the same way). It leads, since the Kick loses nothing by waiting.
                if (_actionService.GetActionStatusCode(41596, target.GameObjectId) == 0)
                    TryPush(ctx, 41596, job, level, PrioDamage, target.GameObjectId, target);     // Occult Counter
                else
                    _pushHolds.Add("Occult Counter — waiting on a parry (Counterstance raises the rate)");

                if (PhantomBandRules.ShouldPhantomKick(distance, cfg.MonkKickMaxRangeYalms))
                {
                    // A leap: the stand-still safety does not cover its landing.
                    if (IsDashSafe(ctx, target))
                        TryPush(ctx, 41595, job, level, PrioDamage + 1, target.GameObjectId, target); // Phantom Kick
                    else
                        _pushRejects.Add("Phantom Kick — the leap lands in a pit or a telegraph");
                }
                break;

            case PhantomJob.TimeMage:
                TryPush(ctx, 41623, job, level, PrioDamage, target.GameObjectId, target);     // Occult Comet
                break;

            case PhantomJob.Thief:
                TryPush(ctx, 41649, job, level, PrioDamage + 5, target.GameObjectId, target); // Pilfer Weapon
                break;

            case PhantomJob.PhantomDragoon:
                // Lance (49079) is damage and a barrier; Occult Jump (49077) is a weaponskill, so it follows.
                TryPush(ctx, 49079, job, level, PrioDamage, target.GameObjectId, target);
                TryPush(ctx, 49077, job, level, PrioDamage + 1, target.GameObjectId, target);
                break;

            case PhantomJob.PhantomSummoner:
                // Megaflare: unaspected 1,000 on its own 90s timer.
                TryPush(ctx, 49084, job, level, PrioDamage, target.GameObjectId, target);

                var smnOrder = PhantomBandRules.SummonerNukeOrder(
                    target is IBattleNpc smnTarget ? TargetWeakness?.Invoke(smnTarget.NameId, smnTarget.Name?.TextValue) : null);
                for (var i = 0; i < smnOrder.Length; i++)
                    TryPush(ctx, smnOrder[i], job, level, PrioDamage + 1 + i, target.GameObjectId, target);
                break;

            case PhantomJob.PhantomWhiteMage:
                // Occult Holy
                TryPush(ctx, 49071, job, level, PrioDamage, target.GameObjectId, target);
                break;

            case PhantomJob.PhantomBlackMage:
                // Flare: unaspected, on its own 60s timer.
                TryPush(ctx, 49076, job, level, PrioDamage, target.GameObjectId, target);
                var blmOrder = PhantomBandRules.BlackMageNukeOrder(
                    target is IBattleNpc blmTarget ? TargetWeakness?.Invoke(blmTarget.NameId, blmTarget.Name?.TextValue) : null);
                for (var i = 0; i < blmOrder.Length; i++)
                    TryPush(ctx, blmOrder[i], job, level, PrioDamage + 1 + i, target.GameObjectId, target);
                break;

            case PhantomJob.PhantomBlueMage:
                // Aqua Breath: 300 in a 5y splash, over Aero's single-target 150.
                TryPush(ctx, 49087, job, level, PrioDamage, target.GameObjectId, target);
                // Missile takes 75% of current HP, so only on a healthy target.
                if (targetHpPct > 0.5f)
                {
                    if (!PhantomBandRules.ShouldMissile(IsCriticalEncounterMob(target), IsFateMob(target)))
                    {
                        _pushRejects.Add("Occult Missile — no effect on critical-encounter or FATE enemies");
                    }
                    else if (PartyCoordination?.IsPhantomActionReservedByOther(target.EntityId, 49086) == true)
                    {
                        // The reservation is brief: after it lapses, a hit has left the target under
                        // the health gate, and a miss leaves it to the next toon.
                        _pushHolds.Add("Occult Missile — another toon just fired one at this enemy");
                    }
                    else
                    {
                        var missileTargetEntityId = target.EntityId;
                        TryPush(ctx, 49086, job, level, PrioDamage + 1, target.GameObjectId, target,
                            onExtraDispatched: () =>
                                PartyCoordination?.ReservePhantomAction(missileTargetEntityId, 49086));
                    }
                }
                for (var i = 0; i < PhantomBandRules.AeroGradesDescending.Length; i++)
                    TryPush(ctx, PhantomBandRules.AeroGradesDescending[i], job, level, PrioDamage + 2 + i,
                        target.GameObjectId, target);
                break;

            case PhantomJob.PhantomRedMage:
                PushRedMage(ctx, cfg, job, level, target);
                break;

            case PhantomJob.PhantomNinja:
                // All abilities; both scrolls fire, the matched element first.
                TryPush(ctx, 49062, job, level, PrioDamage, target.GameObjectId, target); // Fuma Shuriken
                var scroll = PhantomBandRules.PreferredScroll(
                    target is IBattleNpc scrollTarget ? TargetWeakness?.Invoke(scrollTarget.NameId, scrollTarget.Name?.TextValue) : null);
                var otherScroll = scroll == PhantomBandRules.FlameScrollId
                    ? PhantomBandRules.LightningScrollId
                    : PhantomBandRules.FlameScrollId;
                TryPush(ctx, scroll, job, level, PrioDamage + 1, target.GameObjectId, target);
                TryPush(ctx, otherScroll, job, level, PrioDamage + 2, target.GameObjectId, target);
                break;
        }
    }

    /// <summary>The Necromancer nukes that Doom the caster; gated by <see cref="PhantomBandRules.ShouldFireDoomNuke"/>.</summary>
    private void PushNecromancerDoomNukes(
        IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, IBattleChara target)
    {
        if (!cfg.NecromancerUseDeepFreeze)
        {
            // Reported because this one toggle gates four actions and names only one.
            _pushHolds.Add(
                "Doom nukes off — Deep Freeze, Hell Wind, Chaos Drive and Doomsday all sit behind "
                + "the \"Use Deep Freeze\" toggle");
            return;
        }

        var maxHp = ctx.Player.MaxHp;
        var selfHpPct = maxHp > 0 ? (float)ctx.Player.CurrentHp / maxHp : 1f;
        var hasDoom = _actionService.PlayerHasStatus(PhantomActions.StatusIds.DoomDispelledByFullHeal);
        var hasDrainTouch = _actionService.PlayerHasStatus(PhantomActions.StatusIds.DrainTouch);

        // The Doom is survivable only if a healer tops us to full within 10s, so this gate is hard.
        if (HealerAvailable?.Invoke() != true)
        {
            _pushRejects.Add("Doom nukes held (Deep Freeze / Hell Wind / Chaos Drive) — no healer in party, the Doom would be lethal");
            return;
        }

        if (!PhantomBandRules.ShouldFireDoomNuke(cfg, selfHpPct, hasDoom, hasDrainTouch))
        {
            _pushRejects.Add(hasDoom
                ? "Doom nuke held — Doom already ticking"
                : selfHpPct < cfg.NecromancerDeepFreezeMinHpPercent
                    ? $"Doom nuke held — HP {selfHpPct:P0} below the {cfg.NecromancerDeepFreezeMinHpPercent:P0} floor"
                    : "Doom nuke held — needs the Drain Touch buff first");
            return;
        }

        var weakness = cfg.NecromancerMatchElementalWeakness && target is IBattleNpc npcTarget
            ? TargetWeakness?.Invoke(npcTarget.NameId, npcTarget.Name?.TextValue)
            : null;
        var nukeOrder = PhantomBandRules.NecromancerNukeOrder(weakness);
        var selfName = ctx.Player.Name?.TextValue ?? string.Empty;

        // They share one recast, so the lead is the whole choice; say what it was based on.
        if (cfg.NecromancerMatchElementalWeakness && weakness is null)
            _pushHolds.Add($"{NukeName(nukeOrder[0])} leads — no elemental weakness recorded for this enemy yet");
        else if (weakness is { } matched)
            _pushHolds.Add($"{NukeName(nukeOrder[0])} leads — this enemy is recorded weak to {matched}");

        // Doomsday (49101): own 120s timer. Only one Doom nuke lands; the Doom gate stops the rest.
        if (cfg.NecromancerUseDoomsday)
        {
            TryPush(ctx, 49101, job, level, PrioDamage + 1, target.GameObjectId, target,
                onExtraDispatched: () => AnnounceDoom(selfName, "Doomsday"));
        }

        for (var i = 0; i < nukeOrder.Length; i++)
        {
            var nukeId = nukeOrder[i];
            TryPush(ctx, nukeId, job, level, PrioDamage + 2 + i, target.GameObjectId, target,
                onExtraDispatched: () => AnnounceDoom(selfName, NukeName(nukeId)));
        }
    }

    private static string NukeName(uint id) => id switch
    {
        PhantomBandRules.HellWindId => "Hell Wind",
        PhantomBandRules.ChaosDriveId => "Chaos Drive",
        _ => "Deep Freeze",
    };

    /// <summary>Sent before the Doom lands, so healers are already on it.</summary>
    private void AnnounceDoom(string selfName, string actionName)
    {
        Daedalus.Services.Occult.DoomTopOffWatch.RequestTopOff(selfName);
        DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
            Daedalus.Services.Debug.DebugLogSeverity.Warning,
            $"{actionName} cast — DOOM on self, top-off requested for {selfName}");
    }

    /// <summary>Whether a healer in the party or LAN roster can top this toon to full; the Doom nukes need one.</summary>
    public Func<bool>? HealerAvailable { get; set; }

    public Daedalus.Services.Debug.DebugLogService? DebugLog { get; set; }

    /// <summary>Recorded elemental weakness for an enemy NameId and name; null when never revealed.</summary>
    public Func<uint, string?, Daedalus.Services.Occult.OccultElement?>? TargetWeakness { get; set; }

    private readonly OracleDeckTracker _oracleDeck = new();

    /// <summary>Shared raise and action reservations across the fleet. Null in tests.</summary>
    public Daedalus.Services.Party.IPartyCoordinationService? PartyCoordination { get; set; }

    private static bool HasStatus(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status != null && status.StatusId == statusId)
                return true;
        }

        return false;
    }

    /// <summary>A hostile enemy within range has a cast bar up. Hostility is read as TargetingService reads it.</summary>
    private static bool AnyEnemyCastingNear(IRotationContext ctx, float rangeYalms)
    {
        var playerPosition = ctx.Player.Position;
        var rangeSq = rangeYalms * rangeYalms;

        foreach (var obj in ctx.ObjectTable)
        {
            if (obj is not IBattleNpc npc || npc.IsDead || !npc.IsCasting)
                continue;
            if ((npc.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.Hostile) == 0)
                continue;
            if (System.Numerics.Vector3.DistanceSquared(playerPosition, npc.Position) > rangeSq)
                continue;

            return true;
        }

        return false;
    }

    /// <summary>Seconds; 0 when not active.</summary>
    private static float StatusRemaining(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return 0f;

        foreach (var status in chara.StatusList)
        {
            if (status != null && status.StatusId == statusId)
                return status.RemainingTime;
        }

        return 0f;
    }

    /// <summary>Occult Cure II (Red Mage), which also primes Dualcast.</summary>
    private const uint OccultCureIIId = 49093;

    private void PushRedMage(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, IBattleChara target)
    {
        var weakness = target is IBattleNpc rdmTarget ? TargetWeakness?.Invoke(rdmTarget.NameId, rdmTarget.Name?.TextValue) : null;
        var order = PhantomBandRules.RedMageNukeOrder(weakness);

        var plan = PhantomBandRules.PlanRedMage(
            hasDualcast: _dualcastThisFrame,
            phantomLevel: level,
            weaknessKnown: weakness is not null,
            nukeReady: order.Length > 0 && _actionService.IsActionReady(order[0]),
            cureReady: _actionService.IsActionReady(OccultCureIIId),
            currentMp: (int)ctx.Player.CurrentMp,
            primeEnabled: cfg.RedMagePrimeDualcastWithCure,
            mpFloor: cfg.RedMagePrimeMpFloor);

        if (plan == PhantomBandRules.RedMagePlan.HardcastNuke && cfg.RedMagePrimeDualcastWithCure
            && PhantomBandRules.DescribePrimeBlock(
                level, weakness is not null, (int)ctx.Player.CurrentMp, cfg.RedMagePrimeMpFloor) is { } why)
        {
            _pushHolds.Add($"hard-casting — not priming Dualcast: {why}");
        }

        if (plan == PhantomBandRules.RedMagePlan.PrimeWithCure)
        {
            // The nukes still queue behind it in case the Cure is refused.
            TryPush(ctx, OccultCureIIId, job, level, PrioDamage, ctx.Player.GameObjectId);
            _pushHolds.Add("Occult Cure II — priming Dualcast for the matched nuke");
        }

        var basePriority = plan == PhantomBandRules.RedMagePlan.PrimeWithCure ? PrioDamage + 1 : PrioDamage;
        for (var i = 0; i < order.Length; i++)
            TryPush(ctx, order[i], job, level, basePriority + i, target.GameObjectId, target);
    }

    /// <summary>
    /// Which director owns this enemy, read off the object: PublicContentDirector for a critical encounter,
    /// FateDirector for a FATE (as RSR reads it).
    /// </summary>
    private static unsafe bool HasEventType(IGameObject? obj, EventHandlerContent want)
    {
        if (obj is null || obj.Address == nint.Zero)
            return false;

        try
        {
            var native = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)obj.Address;
            return native != null && native->EventId.ContentId == want;
        }
        catch
        {
            // Fails open: no director known means no exclusion.
            return false;
        }
    }

    private static bool IsCriticalEncounterMob(IGameObject? obj)
        => HasEventType(obj, EventHandlerContent.PublicContentDirector);

    private static bool IsFateMob(IGameObject? obj)
        => HasEventType(obj, EventHandlerContent.FateDirector);

    private static bool HasAnyStatus(IBattleChara chara, IReadOnlyList<uint> statusIds)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status == null)
                continue;

            for (var i = 0; i < statusIds.Count; i++)
            {
                if (status.StatusId == statusIds[i])
                    return true;
            }
        }

        return false;
    }

    private void PushStateMachines(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, float selfHpPct, bool inCombat)
    {
        switch (job)
        {
            case PhantomJob.Oracle:
                PushOracle(ctx, cfg, job, level, selfHpPct, inCombat);
                break;
            case PhantomJob.Dancer:
                PushDancer(ctx, job, level, inCombat);
                break;
            case PhantomJob.Geomancer:
                PushGeomancer(ctx, cfg, job, level, inCombat);
                break;
        }
    }

    private DateTime? _oracleWindowStart;
    private DateTime _falsePredictionAnnouncedUtc = DateTime.MinValue;

    /// <summary>False Prediction: a 50,000-potency DoT on the Oracle when every prophecy expires unplayed.</summary>
    private const uint FalsePredictionStatusId = 4269;

    /// <summary>The board holds a request for 12s.</summary>
    private const double FalsePredictionAnnounceSeconds = 8.0;

    /// <summary>Null in tests, which reads as unknown.</summary>
    public Daedalus.Services.Combat.ITimeToKillService? TimeToKill { get; set; }

    /// <summary>
    /// On a healer with an urgent top-off call pending, cancels a long phantom cast so the job's healing gets
    /// the next GCD.
    /// </summary>
    private void AnswerHealCall(IRotationContext ctx)
    {
        _isHealerThisFrame = JobRegistry.IsHealer(ctx.Player.ClassJob.RowId);
        _healCallThisFrame = _isHealerThisFrame && HealCallPending(ctx);
        if (!_healCallThisFrame || !ctx.Player.IsCasting)
            return;

        var castId = ctx.Player.CastActionId;
        var remaining = ctx.Player.TotalCastTime - ctx.Player.CurrentCastTime;
        var longCast = PhantomHealCallPolicy.IsLongNonHealPhantomCast(castId, ctx.Player.TotalCastTime);
        if (!PhantomHealCallPolicy.ShouldCancel(_isHealerThisFrame, _healCallThisFrame, longCast, remaining))
            return;

        // One attempt a second: the cast bar takes a frame or two to clear.
        if ((DateTime.UtcNow - _lastHealCallCancel).TotalSeconds < 1.0)
            return;
        _lastHealCallCancel = DateTime.UtcNow;

        CancelCast?.Invoke();
        DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
            Daedalus.Services.Debug.DebugLogSeverity.Warning,
            $"Cancelled {_phantomJobs.ResolveActionName(castId)} ({remaining:0.0}s left) — a party member needs healing to full");
    }

    private static bool HealCallPending(IRotationContext ctx)
    {
        if (NeedsTopOff(ctx.Player))
            return true;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is IBattleChara chara
                && chara.GameObjectId != ctx.Player.GameObjectId
                && System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, chara.Position) <= 900f
                && NeedsTopOff(chara))
                return true;
        }

        return false;
    }

    private static bool NeedsTopOff(IBattleChara chara)
        => !chara.IsDead && chara.CurrentHp < chara.MaxHp
           && Daedalus.Rotation.Common.Helpers.HealerPartyHelper.NeedsPriorityHealing(chara);

    /// <summary>Ourselves, else the first other party member with False Prediction and no Invulnerability.</summary>
    private static IBattleChara? FindFalsePredictionVictim(IRotationContext ctx)
    {
        if (OracleCardPolicy.NeedsInvulnerabilityForFalsePrediction(
                HasAnyStatus(ctx.Player, [FalsePredictionStatusId]),
                HasAnyStatus(ctx.Player, [PhantomActions.StatusIds.Invulnerability])))
            return ctx.Player;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is IBattleChara chara
                && chara.GameObjectId != ctx.Player.GameObjectId
                && !chara.IsDead
                && OracleCardPolicy.NeedsInvulnerabilityForFalsePrediction(
                    HasAnyStatus(chara, [FalsePredictionStatusId]),
                    HasAnyStatus(chara, [PhantomActions.StatusIds.Invulnerability])))
                return chara;
        }

        return null;
    }

    private void PushOracle(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, float selfHpPct, bool inCombat)
    {
        // Local healers read the status off us; the board reaches the rest.
        if (_actionService.PlayerHasStatus(FalsePredictionStatusId)
            && (DateTime.UtcNow - _falsePredictionAnnouncedUtc).TotalSeconds >= FalsePredictionAnnounceSeconds)
        {
            _falsePredictionAnnouncedUtc = DateTime.UtcNow;
            var selfName = ctx.Player.Name.TextValue;
            Daedalus.Services.Occult.DoomTopOffWatch.RequestTopOff(selfName, "False Prediction");
            DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                Daedalus.Services.Debug.DebugLogSeverity.Warning,
                $"False Prediction on self — priority healing requested for {selfName}");
        }

        // Invulnerability (HP cannot drop below 1 for 8s) outlasts a False Prediction tick.
        if (FindFalsePredictionVictim(ctx) is { } victim)
        {
            var onSelf = victim.GameObjectId == ctx.Player.GameObjectId;
            TryPush(ctx, 41644, job, level, PrioEmergencySustain - 1,
                onSelf ? 0 : victim.GameObjectId, onSelf ? null : victim,
                onExtraDispatched: () => DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                    Daedalus.Services.Debug.DebugLogSeverity.Warning,
                    $"Invulnerability on {(onSelf ? "self" : victim.Name.TextValue)} — False Prediction"));
        }

        var enemy = ctx.TargetingService.GetUserEnemyTarget() ?? ctx.Player.TargetObject as IBattleChara;
        var hasTarget = enemy is { IsDead: false };
        var targetTtk = hasTarget ? TimeToKill?.GetTtkSeconds(enemy!) ?? float.MaxValue : float.MaxValue;
        var targetHpPct = hasTarget && enemy!.MaxHp > 0 ? (float)enemy.CurrentHp / enemy.MaxHp : 0f;

        PushOracleUtilities(ctx, job, level, selfHpPct, inCombat, hasTarget ? enemy : null, targetTtk,
            starfallInPlay: cfg.OracleUseStarfall);

        // Predict changes into the offered card.
        var activeCard =
            _actionService.PlayerHasStatus(PhantomActions.StatusIds.PredictionOfJudgment) ? OracleCardPolicy.JudgmentCard
            : _actionService.PlayerHasStatus(PhantomActions.StatusIds.PredictionOfCleansing) ? OracleCardPolicy.CleansingCard
            : _actionService.PlayerHasStatus(PhantomActions.StatusIds.PredictionOfBlessing) ? OracleCardPolicy.BlessingCard
            : _actionService.PlayerHasStatus(PhantomActions.StatusIds.PredictionOfStarfall) ? OracleCardPolicy.StarfallCard
            : 0u;

        _oracleDeck.Update(activeCard);

        if (activeCard == 0)
        {
            _oracleWindowStart = null;
            if (OracleCardPolicy.ShouldPredict(inCombat, hasTarget, targetTtk, targetHpPct))
                TryPush(ctx, 41636, job, level, PrioDamage, onExtraDispatched: _oracleDeck.OnPredictDispatched); // Predict
            else if (inCombat)
                _pushRejects.Add(hasTarget
                    ? $"Predict — target dies too soon ({targetTtk:F0}s) for a prophecy to be played in time"
                    : "Predict — no target");
            return;
        }

        // Past ForceCommitSeconds a card is always played, even if the deck tracker is out of step,
        // or False Prediction can kill the player.
        _oracleWindowStart ??= DateTime.UtcNow;
        var elapsed = (float)(DateTime.UtcNow - _oracleWindowStart.Value).TotalSeconds;

        var decision = OracleCardPolicy.Decide(
            activeCard,
            cfg,
            _oracleDeck.IsLastCard(activeCard),
            elapsed,
            selfHpPct,
            ctx.PartyHealthMetrics.avgHpPercent,
            invulnBuffUp: _actionService.PlayerHasStatus(PhantomActions.StatusIds.Invulnerability),
            invulnReady: level >= 6 && _actionService.IsActionReady(41644),
            fightEnding: OracleCardPolicy.FightEnding(inCombat, hasTarget, targetTtk),
            rejuvenationSecondsLeft: StatusRemaining(ctx.Player, PhantomActions.StatusIds.PhantomRejuvenation),
            cardSecondsLeft: activeCard == OracleCardPolicy.StarfallCard
                ? StatusRemaining(ctx.Player, PhantomActions.StatusIds.PredictionOfStarfall)
                : float.MaxValue);

        var cardName = NameOf(activeCard);
        switch (decision)
        {
            case OracleDecision.PlayCard:
                _oracleCardQueuedThisFrame = TryPush(ctx, activeCard, job, level, PrioOracleCard,
                    onExtraDispatched: () => DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                        Daedalus.Services.Debug.DebugLogSeverity.Info,
                        $"Oracle: {cardName} played {elapsed:0.0}s into the prophecy"));
                break;
            case OracleDecision.CastInvulnerability:
                // Invulnerability first, Starfall next window.
                _oracleCardQueuedThisFrame = TryPush(ctx, 41644, job, level, PrioOracleCard);
                break;
        }

        // Logged once per card, with what refused it.
        if (OracleCardPolicy.PreemptsJobWeaves(decision) && !_oracleCardQueuedThisFrame
            && _oracleCardRefusalLogged != activeCard && _pushRejects.Count > 0)
        {
            _oracleCardRefusalLogged = activeCard;
            DebugLog?.Log(Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Warning,
                $"Oracle: {cardName} should be played but was not queued — {_pushRejects[^1]}");
        }
        else if (_oracleCardQueuedThisFrame || decision == OracleDecision.Wait)
        {
            _oracleCardRefusalLogged = 0;
        }
    }

    /// <summary>
    /// Seconds left on a member's cleansable debuff, null when none; uses the healers' Esuna detection. Unset,
    /// Recuperation never fires.
    /// </summary>
    public Func<IBattleChara, float?>? CleansableDebuffSeconds { get; set; }

    /// <summary>Oracle's abilities outside the card game; none touches the GCD.</summary>
    private void PushOracleUtilities(
        IRotationContext ctx, PhantomJob job, byte level, float selfHpPct, bool inCombat,
        IBattleChara? enemy, float enemyTtk, bool starfallInPlay = false)
    {
        // Phantom Rejuvenation on self, so the 30y heal is centred on the Oracle.
        if (PhantomBandRules.ShouldRejuvenate(inCombat,
                _actionService.PlayerHasStatus(PhantomActions.StatusIds.PhantomRejuvenation),
                selfHpPct, ctx.PartyHealthMetrics.lowestHpPercent,
                timedForStarfall: starfallInPlay, predictRecastSeconds: _actionService.GetCooldownRemaining(41636)))
        {
            TryPush(ctx, 41643, job, level, PrioEmergencySustain + 3, ctx.Player.GameObjectId);
        }

        // Recuperation and Phantom Doom share one 30s recast; Doom only when there is nothing to cleanse.
        if (FindRecuperationTarget(ctx) is { } afflicted)
        {
            TryPush(ctx, 41641, job, level, PrioSelfMit + 2, afflicted.GameObjectId, afflicted);
            return;
        }

        if (enemy is null)
            return;

        var enemyId = enemy.EntityId;
        var attempts = _phantomDoomAttempts.GetValueOrDefault(enemyId);
        var isCe = IsCriticalEncounterMob(enemy);
        var isFate = IsFateMob(enemy);
        if (PhantomBandRules.ShouldPhantomDoom(inCombat,
                HasAnyStatus(enemy, [PhantomActions.StatusIds.PhantomDoom]),
                isCe, isFate, attempts, enemyTtk))
        {
            TryPush(ctx, 41642, job, level, PrioPartyBuff + 2, enemy.GameObjectId, enemy,
                onExtraDispatched: () => _phantomDoomAttempts[enemyId] = attempts + 1);
        }
        else if (inCombat && (isCe || isFate))
        {
            _pushRejects.Add("Phantom Doom — no effect on critical-encounter or FATE enemies");
        }
        else if (inCombat && attempts >= PhantomBandRules.PhantomDoomMaxAttempts)
        {
            _pushRejects.Add($"Phantom Doom — failed {attempts} times on this enemy, not recasting");
        }
    }

    /// <summary>
    /// The first member within 30y, the player first, whose cleansable debuff outlasts the delay and who is not
    /// already under Recuperation.
    /// </summary>
    private IBattleChara? FindRecuperationTarget(IRotationContext ctx)
    {
        if (CleansableDebuffSeconds is null)
            return null;

        foreach (var (chara, distance) in RestoreCandidates(ctx))
        {
            if (chara.IsDead || distance > PhantomBandRules.OccultPotionRangeYalms)
                continue;

            var alreadyUp = HasAnyStatus(chara,
                [PhantomActions.StatusIds.Recuperation, PhantomActions.StatusIds.FortifiedRecuperation]);
            if (PhantomBandRules.ShouldRecuperate(alreadyUp, CleansableDebuffSeconds(chara)))
                return chara;
        }

        return null;
    }

    private void PushDancer(IRotationContext ctx, PhantomJob job, byte level, bool inCombat)
    {
        if (!inCombat)
            return;

        var enemy = ctx.TargetingService.GetUserEnemyTarget() ?? ctx.Player.TargetObject as IBattleChara;
        var enemyAlive = enemy is { IsDead: false };

        // Each step is a weaponskill on an enemy; without a target the game refuses it and it blocks the GCD.
        for (var i = 0; i < PhantomBandRules.DanceSteps.Length; i++)
        {
            var (stepId, procId) = PhantomBandRules.DanceSteps[i];
            if (PhantomBandRules.ShouldDanceStep(_actionService.PlayerHasStatus(procId), enemyAlive))
                TryPush(ctx, stepId, job, level, PrioDamage + i, enemy!.GameObjectId, enemy);
        }

        var anyProc = _actionService.PlayerHasStatus(PhantomActions.StatusIds.PoisedToSwordDance)
            || _actionService.PlayerHasStatus(PhantomActions.StatusIds.TemptedToTango)
            || _actionService.PlayerHasStatus(PhantomActions.StatusIds.Jitterbugged)
            || _actionService.PlayerHasStatus(PhantomActions.StatusIds.WillingToWaltz);
        if (PhantomBandRules.ShouldOpenDance(anyProc, enemyAlive))
            TryPush(ctx, 46598, job, level, PrioPartyBuff);

        // Mesmerize
        if (enemy is { IsDead: false }
            && PhantomBandRules.ShouldMesmerize(
                inCombat,
                HasAnyStatus(enemy, [PhantomActions.StatusIds.Mesmerized]),
                HasAnyStatus(enemy, [PhantomActions.StatusIds.SilverSickness]),
                TimeToKill?.GetTtkSeconds(enemy) ?? float.MaxValue))
        {
            TryPush(ctx, 46605, job, level, PrioPartyBuff + 1, enemy.GameObjectId, enemy);
        }
    }

    private void PushGeomancer(IRotationContext ctx, Config.PhantomConfig cfg, PhantomJob job, byte level, bool inCombat)
    {
        if (inCombat)
        {
            // Weather-gated: only the one matching the weather is executable.
            TryPushWeather(ctx, 41613, job, level); // Sunbath
            TryPushWeather(ctx, 41614, job, level); // Cloudy Caress
            TryPushWeather(ctx, 41615, job, level); // Blessed Rain
            TryPushWeather(ctx, 41616, job, level); // Misty Mirage
            TryPushWeather(ctx, 41617, job, level); // Hasty Mirage
            TryPushWeather(ctx, 41618, job, level); // Aetherial Gain
        }

        var suspendWanted = inCombat ? cfg.GeomancerSuspendInCombat : cfg.GeomancerSuspendOutOfCombat;
        if (suspendWanted && ctx.Player.TargetObject is IBattleChara { IsDead: false } target)
            TryPush(ctx, 41620, job, level, PrioPartyBuff + 5, target.GameObjectId, target); // Suspend
    }

    /// <summary>
    /// Pushes a party buff only while it is down: recasts are far shorter than durations (Offensive Aria: 5s
    /// recast, 70s buff), so recast pacing alone would refire it every few seconds.
    /// </summary>
    private void TryPushBuff(IRotationContext ctx, uint actionId, PhantomJob job, byte level, int priority)
    {
        // An action with no mapped status falls back to recast pacing.
        if (PhantomActions.PartyBuffStatusByAction.TryGetValue(actionId, out var buffStatusId)
            && _actionService.PlayerHasStatus(buffStatusId))
        {
            _pushHolds.Add($"{NameOf(actionId)} held — buff already up");
            return;
        }

        TryPush(ctx, actionId, job, level, priority);
    }

    private void TryPushWeather(IRotationContext ctx, uint actionId, PhantomJob job, byte level)
    {
        if (_actionService.CanExecuteActionId(actionId))
            TryPush(ctx, actionId, job, level, PrioPartyBuff);
    }

    /// <summary>
    /// The per-action gates (catalog, phantom level, duty bar, cooldown, range, casting while moving), then the
    /// scheduler push. Target 0 is self.
    /// </summary>
    /// <returns>Whether the action reached the scheduler.</returns>
    private bool TryPush(IRotationContext ctx, uint actionId, PhantomJob job, byte level, int priority,
        ulong targetId = 0, IBattleChara? rangeTarget = null, Action? onExtraDispatched = null)
    {
        PhantomActionDef? found = null;
        foreach (var def in PhantomActions.All)
        {
            if (def.ActionId == actionId)
            {
                found = def;
                break;
            }
        }

        if (found is not { } action || action.Job != job)
            return false;
        // Reported, so a wrong RequiredLevel in the catalog shows.
        if (level < action.RequiredLevel)
        {
            _pushHolds.Add($"{action.Name} needs phantom Lv.{action.RequiredLevel} (you are {level})");
            return false;
        }
        if (!IsOnDutyBar(actionId))
        {
            _pushRejects.Add($"{action.Name} not on duty bar");
            return false;
        }
        if (!_actionService.IsActionReady(actionId))
        {
            _pushRejects.Add($"{action.Name} on cooldown");
            return false;
        }

        if (!_behaviorCache.TryGetValue(actionId, out var behavior))
        {
            behavior = new AbilityBehavior { Action = _phantomJobs.GetActionDefinition(action) };
            _behaviorCache[actionId] = behavior;
        }

        // Under Dualcast the catalog's CastTime does not apply.
        var instantFromDualcast = _dualcastThisFrame && behavior.Action.IsGCD;

        if (!instantFromDualcast && PhantomHealCallPolicy.ShouldHoldLongCast(
                _isHealerThisFrame, _healCallThisFrame,
                PhantomHealCallPolicy.IsLongNonHealPhantomCast(actionId, behavior.Action.CastTime)))
        {
            _pushHolds.Add($"{action.Name} — held, a party member needs healing to full");
            return false;
        }

        // Casts and rooting instants (Occult Jump, Rage) never start while moving, which is usually a dodge,
        // nor on ground that will not stay safe for the whole stand.
        var rootSeconds = behavior.Action.CastTime > 0 && !instantFromDualcast
            ? behavior.Action.CastTime
            : PhantomBandRules.RootSeconds(actionId);
        if (rootSeconds > 0 && _isMovingThisFrame)
        {
            var gcdRemaining = _actionService.GcdRemaining;
            if (PhantomBandRules.ShouldKeepMovingUntilGcd(gcdRemaining, behavior.Action.IsGCD))
            {
                _pushHolds.Add($"{action.Name} — moving until the GCD comes up ({gcdRemaining:0.0}s)");
                return false;
            }

            // Stand still only if the spot stays safe for the GCD wait plus the cast; the Plugin releases the hold
            // when the ground turns unsafe. The cast goes out on a later frame, once still.
            var still = PhantomBandRules.StillSecondsForCast(gcdRemaining, behavior.Action.IsGCD, rootSeconds);
            if (RequestCastHoldIfSafe(ctx, still))
                _pushHolds.Add($"{action.Name} — pausing movement to cast ({still:0.0}s)");
            else
                _pushRejects.Add($"{action.Name} needs to stand still (moving)");

            return false;
        }

        if (rootSeconds > 0 && CastSafety is not null
            && !CastSafety(ctx.Player.Position, rootSeconds + PhantomCastSafetyMarginSeconds))
        {
            _pushRejects.Add($"{action.Name} would root you for {rootSeconds:0.0}s on unsafe ground");
            return false;
        }

        // The job holds a buff for its own weaponskills; oGCDs still go.
        if (_gcdHoldStatusThisFrame is { } gcdHoldId && behavior.Action.IsGCD)
        {
            _pushHolds.Add($"{action.Name} — GCD reserved (status {gcdHoldId})");
            return false;
        }

        if (rangeTarget is not null && behavior.Action.Range > 0)
        {
            var dist = System.Numerics.Vector3.Distance(ctx.Player.Position, rangeTarget.Position)
                       - rangeTarget.HitboxRadius;
            if (dist > behavior.Action.Range + RangeBufferYalms)
            {
                _pushRejects.Add($"{action.Name} out of range");
                return false;
            }
        }

        var name = action.Name;
        Action<IRotationContext> onDispatched = _ =>
        {
            _dispatchedThisFrame = true;
            _phantomJobs.LayerLastDispatch = $"{DateTime.Now:HH:mm:ss} {name}";
            onExtraDispatched?.Invoke();
        };

        if (behavior.Action.IsGCD)
            _scheduler.PushGcd(behavior, targetId, priority, onDispatched);
        else
            _scheduler.PushOgcd(behavior, targetId, priority, onDispatched);

        return true;
    }

    /// <summary>Catalog name, or the id when the action is not in the catalog.</summary>
    private static string NameOf(uint actionId)
    {
        foreach (var def in PhantomActions.All)
        {
            if (def.ActionId == actionId)
                return def.Name;
        }

        return actionId.ToString();
    }

    /// <summary>
    /// Also matches the slot's adjusted id, since Oracle cards, Dancer steps and Geomancer weather variants replace
    /// their base action. Fails closed on empty slot reads.
    /// </summary>
    private bool IsOnDutyBar(uint actionId)
    {
        foreach (var slotId in _phantomJobs.GetDutySlotIds())
        {
            if (slotId == 0)
                continue;
            if (slotId == actionId || _actionService.GetAdjustedActionId(slotId) == actionId)
                return true;
        }

        return false;
    }

    private uint? FindLockoutStatus()
    {
        foreach (var statusId in PhantomActions.LockoutStatusIds)
        {
            if (_actionService.PlayerHasStatus(statusId))
                return statusId;
        }

        return null;
    }

    /// <summary>
    /// Takes the shared <see cref="Daedalus.Services.Positional.RaiseCastHold"/> if standing still is safe for the
    /// whole time; the Plugin pauses BMR steering under it and releases it when the ground turns unsafe.
    /// </summary>
    private bool RequestCastHoldIfSafe(IRotationContext ctx, float stillSeconds)
    {
        if (_configThisFrame?.PauseMovementForPhantomCasts != true)
            return false;
        if (CastSafety is null)
            return false;

        // The margin covers the animation lock, which outlasts the cast bar.
        var window = stillSeconds + PhantomCastSafetyMarginSeconds;
        if (!CastSafety(ctx.Player.Position, window))
            return false;

        Daedalus.Services.Positional.RaiseCastHold.Request(stillSeconds + PhantomCastHoldSlackSeconds);
        return true;
    }

    /// <summary>Seconds past the stand in which nothing may land.</summary>
    private const float PhantomCastSafetyMarginSeconds = 1.0f;

    /// <summary>Seconds the hold runs past the stand, for the tail of the animation lock.</summary>
    private const float PhantomCastHoldSlackSeconds = 0.6f;

    /// <summary>Whether standing at a position is safe for a window in seconds (BossModSafetyService). Null: no pause.</summary>
    public Func<System.Numerics.Vector3, float, bool>? CastSafety { get; set; }

    /// <summary>
    /// Whether a leap from one point to another is safe (<see cref="Rotation.Common.Helpers.TargetedDashGuard"/>).
    /// Null allows the leap.
    /// </summary>
    public Func<System.Numerics.Vector3, System.Numerics.Vector3, bool>? DashSafety { get; set; }

    private bool IsDashSafe(IRotationContext ctx, IBattleChara target)
        => DashSafety is null || DashSafety(ctx.Player.Position, target.Position);

    private uint? FindGcdHoldStatus()
    {
        foreach (var statusId in PhantomActions.GcdHoldStatusIds)
        {
            if (_actionService.PlayerHasStatus(statusId))
                return statusId;
        }

        return null;
    }
}
