using System;
using System.Collections.Generic;
using Daedalus.Data;

namespace Daedalus.Services.Occult;

public enum BuffCycleState
{
    Idle,
    SwitchingJob,
    AwaitingJob,
    Casting,
    AwaitingBuff,
    RestoringJob,
    Faulted,
}

/// <summary>
/// Collects phantom self-buffs by cycling support jobs, then restores the starting job. The buffs
/// survive a job switch. Driven by <see cref="Tick"/> on the framework thread; every exit goes
/// through <see cref="BeginRestore"/>.
/// </summary>
public sealed class PhantomBuffCycleService
{
    internal const float StepTimeoutSeconds = 15f;

    /// <summary>Includes the restore.</summary>
    internal const float CycleTimeoutSeconds = 90f;

    /// <summary>
    /// The game refuses a job change while the last cast still locks you, and prints a red error line
    /// for every refusal, so restores are retried at most this often.
    /// </summary>
    internal const float RestoreRetrySeconds = 1f;

    private readonly IPhantomBuffWorld _world;
    private readonly Action<string>? _log;

    private readonly List<BuffPlanEntry> _plan = new();
    private int _index;
    private int _castCount;

    /// <summary>
    /// An Inquiring Mind cast that replaces the whole plan; null when the job tour is needed.
    /// </summary>
    private PhantomBuff? _oneShot;

    /// <summary>
    /// A single action that leaves no status (Occult Treasuresight), so nothing is awaited after the cast.
    /// </summary>
    private bool _errand;

    /// <summary>Why the errand's action never went out; empty when it did.</summary>
    private string _errandNote = string.Empty;

    private float _stepElapsed;
    private float _cycleElapsed;

    /// <summary>On the <see cref="_stepElapsed"/> clock.</summary>
    private float _nextRestoreAttempt;

    internal Func<float> DeltaSeconds = () => 1f / 60f;

    public BuffCycleState State { get; private set; } = BuffCycleState.Idle;

    public PhantomJob StartingJob { get; private set; } = PhantomJob.None;

    public string Status { get; private set; } = string.Empty;

    /// <summary>E.g. "Buffed 2 of 4 · Dancer not unlocked".</summary>
    public string LastOutcome { get; private set; } = string.Empty;

    public bool IsRunning => State != BuffCycleState.Idle && State != BuffCycleState.Faulted;

    public PhantomBuffCycleService(IPhantomBuffWorld world, Action<string>? log = null)
    {
        _world = world;
        _log = log;
    }

    /// <summary>
    /// Empty when the cycle can start.
    /// </summary>
    public string BlockedReason()
    {
        if (IsRunning)
            return "Already running";
        if (!_world.InOccultZone)
            return "Not in the Occult Crescent";
        if (_world.InCombat)
            return "In combat";
        return string.Empty;
    }

    /// <summary>
    /// <paramref name="skipFresh"/> leaves alone buffs with more than the threshold left, for automatic refreshes.
    /// </summary>
    public bool Start(
        Func<PhantomBuff, bool> isEnabled,
        bool skipFresh = false,
        float freshThresholdSeconds = 600f)
    {
        if (BlockedReason().Length > 0)
            return false;

        _plan.Clear();
        _plan.AddRange(PhantomBuffPolicy.Plan(
            _world.JobLevels, isEnabled, Remaining, skipFresh, freshThresholdSeconds));

        StartingJob = _world.ActiveJob;
        _index = -1;
        _castCount = 0;
        _cycleElapsed = 0f;
        LastOutcome = string.Empty;
        _errand = false;

        // The plan is still built with a one-shot: it reports which buffs the cast grants.
        _oneShot = PhantomBuffPolicy.CanUseInquiringMind(_world.JobLevels, _world.NearKnowledgeCrystal)
            ? PhantomBuffPolicy.InquiringMindStandIn(_plan)
            : null;

        if (!AdvanceToNextCastable())
        {
            State = BuffCycleState.Idle;
            LastOutcome = PhantomBuffPolicy.DescribeOutcome(_plan, 0);
            Status = LastOutcome;
            return false;
        }

        return true;

        float Remaining(PhantomBuff b) => _world.StatusRemaining(b.StatusId);
    }

    /// <summary>
    /// Freelancer, Occult Treasuresight, switch back. Shares the buff cycle's machine so two job changers never overlap.
    /// </summary>
    public bool StartTreasuresight()
    {
        if (BlockedReason().Length > 0 || !TreasuresightUnlocked)
            return false;

        _plan.Clear();
        StartingJob = _world.ActiveJob;
        _index = -1;
        _castCount = 0;
        _cycleElapsed = 0f;
        LastOutcome = string.Empty;
        _errand = true;
        _errandNote = string.Empty;
        _oneShot = new PhantomBuff(
            PhantomJob.Freelancer, PhantomBuffPolicy.TreasuresightActionId, "Occult Treasuresight",
            0, PhantomBuffPolicy.TreasuresightFreelancerLevel, "Counts the treasure coffers in the zone");

        return AdvanceToNextCastable();
    }

    public bool TreasuresightUnlocked
    {
        get
        {
            try { return PhantomBuffPolicy.CanUseTreasuresight(_world.JobLevels); }
            catch { return false; }
        }
    }

    public bool WouldUseInquiringMind
    {
        get
        {
            try { return PhantomBuffPolicy.CanUseInquiringMind(_world.JobLevels, _world.NearKnowledgeCrystal); }
            catch { return false; }
        }
    }

    /// <summary>Seconds; 0 when absent.</summary>
    public float RemainingFor(PhantomBuff buff)
    {
        try { return _world.StatusRemaining(buff.StatusId); }
        catch { return 0f; }
    }

    public void Stop(string reason)
    {
        if (!IsRunning)
            return;

        _log?.Invoke($"Buff cycle stopped: {reason}");
        LastOutcome = $"{Outcome()} — {reason}";
        BeginRestore();
    }

    /// <summary>Call once per framework update; never throws.</summary>
    public void Tick()
    {
        if (State == BuffCycleState.Idle || State == BuffCycleState.Faulted)
            return;

        try
        {
            var dt = DeltaSeconds();
            _stepElapsed += dt;
            _cycleElapsed += dt;

            if (_world.InCombat && State != BuffCycleState.RestoringJob)
            {
                Stop("combat started");
                return;
            }

            if (_cycleElapsed > CycleTimeoutSeconds && State != BuffCycleState.RestoringJob)
            {
                Stop("cycle timed out");
                return;
            }

            switch (State)
            {
                case BuffCycleState.SwitchingJob: TickSwitchingJob(); break;
                case BuffCycleState.AwaitingJob: TickAwaitingJob(); break;
                case BuffCycleState.Casting: TickCasting(); break;
                case BuffCycleState.AwaitingBuff: TickAwaitingBuff(); break;
                case BuffCycleState.RestoringJob: TickRestoringJob(); break;
            }
        }
        catch (Exception ex)
        {
            _log?.Invoke($"Buff cycle faulted: {ex.Message}");
            Status = $"Faulted — {ex.Message}";
            TryRestoreImmediate();
            State = BuffCycleState.Faulted;
        }
    }

    private PhantomBuff Current => _oneShot ?? _plan[_index].Buff;

    private void TickSwitchingJob()
    {
        if (_world.ActiveJob == Current.Job)
        {
            EnterState(BuffCycleState.Casting, $"Casting {Current.ActionName}");
            return;
        }

        if (!_world.ChangeSupportJob(Current.Job))
        {
            _log?.Invoke($"Buff cycle: the game refused the switch to {Current.Job}");
            _errandNote = $"the game refused the switch to {Current.Job}";
            SkipCurrent();
            return;
        }

        EnterState(BuffCycleState.AwaitingJob, $"Switching to {Current.Job}{Progress()}");
    }

    private void TickAwaitingJob()
    {
        // The switch is asynchronous; casting on the old job silently does nothing.
        if (_world.ActiveJob == Current.Job)
        {
            EnterState(BuffCycleState.Casting, $"Casting {Current.ActionName}{Progress()}");
            return;
        }

        if (_stepElapsed > StepTimeoutSeconds)
        {
            _log?.Invoke($"Buff cycle: timed out switching to {Current.Job}");
            _errandNote = $"the switch to {Current.Job} never happened";
            SkipCurrent();
        }
    }

    private void TickCasting()
    {
        if (!_world.CanCast(Current.ActionId))
        {
            if (_stepElapsed > StepTimeoutSeconds)
            {
                _log?.Invoke($"Buff cycle: {Current.ActionName} never became castable "
                    + "(is it on the duty bar for this job?)");
                _errandNote = $"is it on the {Current.Job} duty bar?";
                SkipCurrent();
            }

            return;
        }

        if (_world.Cast(Current.ActionId, Current.ActionName))
        {
            if (_errand)
            {
                _castCount = 1;
                AdvanceOrFinish();
                return;
            }

            EnterState(BuffCycleState.AwaitingBuff, $"Applying {Current.ActionName}{Progress()}");
        }
        else if (_stepElapsed > StepTimeoutSeconds)
        {
            _errandNote = "the game would not take the cast";
            SkipCurrent();
        }
    }

    private void TickAwaitingBuff()
    {
        // A fresh application, since an older copy of the buff may already be up.
        if (_world.StatusRemaining(Current.StatusId) >= PhantomBuffs.FreshApplicationSeconds)
        {
            // One Inquiring Mind grants every planned buff.
            _castCount += _oneShot is null ? 1 : CastableCount();
            AdvanceOrFinish();
            return;
        }

        if (_stepElapsed > StepTimeoutSeconds)
        {
            _log?.Invoke($"Buff cycle: {Current.ActionName} cast but never landed");
            SkipCurrent();
        }
    }

    private void TickRestoringJob()
    {
        if (StartingJob == PhantomJob.None || _world.ActiveJob == StartingJob)
        {
            State = BuffCycleState.Idle;
            Status = LastOutcome;
            return;
        }

        if (_stepElapsed > StepTimeoutSeconds)
        {
            _log?.Invoke($"Buff cycle: FAILED to restore {StartingJob} — you are still on {_world.ActiveJob}");
            Status = $"Could not switch back to {StartingJob}";
            State = BuffCycleState.Faulted;
            return;
        }

        // The first attempt goes out immediately.
        if (_stepElapsed < _nextRestoreAttempt)
            return;

        _nextRestoreAttempt = _stepElapsed + RestoreRetrySeconds;
        _world.ChangeSupportJob(StartingJob);
    }

    private void SkipCurrent()
    {
        AdvanceOrFinish();
    }

    private int CastableCount()
    {
        var count = 0;
        foreach (var entry in _plan)
        {
            if (entry.WillCast)
                count++;
        }

        return count;
    }

    private void AdvanceOrFinish()
    {
        if (AdvanceToNextCastable())
            return;

        LastOutcome = Outcome();
        BeginRestore();
    }

    private string Outcome()
    {
        if (!_errand)
            return PhantomBuffPolicy.DescribeOutcome(_plan, _castCount);

        var name = _oneShot?.ActionName ?? "Action";
        if (_castCount > 0)
            return $"{name} cast";

        return _errandNote.Length > 0 ? $"{name} not cast — {_errandNote}" : $"{name} not cast";
    }

    /// <summary>False when the plan is exhausted.</summary>
    private bool AdvanceToNextCastable()
    {
        // A one-shot is a single step.
        if (_oneShot is { } oneShot)
        {
            if (_index >= 0)
            {
                _index = _plan.Count;
                return false;
            }

            _index = 0;
            EnterState(BuffCycleState.SwitchingJob, $"Switching to {oneShot.Job}");
            return true;
        }

        for (var i = _index + 1; i < _plan.Count; i++)
        {
            if (!_plan[i].WillCast)
                continue;

            _index = i;
            EnterState(BuffCycleState.SwitchingJob, $"Switching to {_plan[i].Buff.Job}{Progress()}");
            return true;
        }

        _index = _plan.Count;
        return false;
    }

    private void BeginRestore()
    {
        if (StartingJob == PhantomJob.None || _world.ActiveJob == StartingJob)
        {
            State = BuffCycleState.Idle;
            Status = LastOutcome;
            return;
        }

        _nextRestoreAttempt = 0f;
        EnterState(BuffCycleState.RestoringJob, $"Switching back to {StartingJob}");
    }

    private void TryRestoreImmediate()
    {
        try
        {
            if (StartingJob != PhantomJob.None && _world.ActiveJob != StartingJob)
                _world.ChangeSupportJob(StartingJob);
        }
        catch
        {
        }
    }

    private void EnterState(BuffCycleState state, string status)
    {
        State = state;
        Status = status;
        _stepElapsed = 0f;
    }

    /// <summary>" (2/4)", or empty for a single step.</summary>
    private string Progress()
    {
        if (_oneShot is not null)
            return string.Empty;

        var total = 0;
        var done = 0;
        for (var i = 0; i < _plan.Count; i++)
        {
            if (!_plan[i].WillCast)
                continue;
            total++;
            if (i < _index)
                done++;
        }

        return total > 1 ? $" ({done + 1}/{total})" : string.Empty;
    }
}
