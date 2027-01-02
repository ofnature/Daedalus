using System;
using System.Diagnostics;
using Daedalus.Data;

namespace Daedalus.Rotation.HermesCore.Helpers;

public sealed class MudraHelper
{
    // The game drops a mudra sequence after about 6s; 7s adds a margin.
    internal const long SequenceTimeoutMs = 7000;
    private readonly Stopwatch _sequenceTimer = new();

    public MudraState State { get; private set; } = MudraState.Idle;

    public NINActions.NinjutsuType TargetNinjutsu { get; private set; } = NINActions.NinjutsuType.None;

    public NINActions.MudraType Mudra1 { get; private set; } = NINActions.MudraType.None;

    public NINActions.MudraType Mudra2 { get; private set; } = NINActions.MudraType.None;

    public NINActions.MudraType Mudra3 { get; private set; } = NINActions.MudraType.None;

    public int MudraCount { get; private set; }

    /// <summary>Shadow Walker can appear late after Suiton, so burst prep latches until it shows or Kunai's Bane fires.</summary>
    public const float SuitonBurstLatchSeconds = 20f;

    private readonly Stopwatch _suitonBurstLatch = new();

    public bool HasSuitonBurstLatch =>
        _suitonBurstLatch.IsRunning && _suitonBurstLatch.Elapsed.TotalSeconds < SuitonBurstLatchSeconds;

    public void MarkSuitonExecuted() => _suitonBurstLatch.Restart();

    public void ClearSuitonBurstLatch() => _suitonBurstLatch.Reset();

    /// <summary>Doton's status can appear a GCD after the cast; the latch stops a second Doton (Rabbit Medium).</summary>
    public const float DotonActiveLatchSeconds = 24f;

    private readonly Stopwatch _dotonActiveLatch = new();

    public bool HasDotonActiveLatch =>
        _dotonActiveLatch.IsRunning && _dotonActiveLatch.Elapsed.TotalSeconds < DotonActiveLatchSeconds;

    public void MarkDotonExecuted() => _dotonActiveLatch.Restart();

    public void ClearDotonActiveLatch() => _dotonActiveLatch.Reset();

    /// <summary>Caps the burst-prep GCD hold so a party-burst Kunai's Bane hold cannot stall the rotation.</summary>
    public const float MaxBurstPrepGcdHoldSeconds = 4.5f;

    private readonly Stopwatch _burstPrepHoldTimer = new();

    public void BeginBurstPrepHold()
    {
        if (!_burstPrepHoldTimer.IsRunning)
            _burstPrepHoldTimer.Restart();
    }

    public void ClearBurstPrepHold() => _burstPrepHoldTimer.Reset();

    public bool ShouldReleaseBurstPrepGcdHold =>
        _burstPrepHoldTimer.IsRunning
        && _burstPrepHoldTimer.Elapsed.TotalSeconds >= MaxBurstPrepGcdHoldSeconds;

    public bool IsSequenceActive
    {
        get
        {
            if (State == MudraState.Idle)
                return false;

            // The RSR slot-step path never calls AdvanceSequence, so the timeout must not require MudraCount > 0.
            if (_sequenceTimer.ElapsedMilliseconds > SequenceTimeoutMs)
            {
                Reset();
                return false;
            }

            return true;
        }
    }

    public double SequenceElapsedSeconds =>
        _sequenceTimer.IsRunning ? _sequenceTimer.Elapsed.TotalSeconds : 0;

    private DateTime _lastPressUtc = DateTime.MinValue;

    /// <summary>Paces mudra presses: a press inside the 0.5s mudra recast can land as an invalid sign.</summary>
    public double SecondsSinceLastPress =>
        _lastPressUtc == DateTime.MinValue ? double.MaxValue : (DateTime.UtcNow - _lastPressUtc).TotalSeconds;

    public void NotifyMudraPressed()
    {
        MudraCount++;
        _lastPressUtc = DateTime.UtcNow;
    }

    public bool IsReadyToExecute => State == MudraState.ReadyToExecute;

    public void StartSequence(NINActions.NinjutsuType ninjutsu)
    {
        Reset();
        TargetNinjutsu = ninjutsu;
        State = MudraState.FirstMudra;
        _sequenceTimer.Restart();

        var sequence = NINActions.GetMudraSequence(ninjutsu);
        Mudra1 = sequence.Item1;
        Mudra2 = sequence.Item2;
        Mudra3 = sequence.Item3;
    }

    public NINActions.MudraType GetNextMudra()
    {
        return State switch
        {
            MudraState.FirstMudra => Mudra1,
            MudraState.SecondMudra => Mudra2,
            MudraState.ThirdMudra => Mudra3,
            _ => NINActions.MudraType.None
        };
    }

    public void AdvanceSequence()
    {
        MudraCount++;

        State = State switch
        {
            MudraState.FirstMudra => Mudra2 != NINActions.MudraType.None
                ? MudraState.SecondMudra
                : MudraState.ReadyToExecute,
            MudraState.SecondMudra => Mudra3 != NINActions.MudraType.None
                ? MudraState.ThirdMudra
                : MudraState.ReadyToExecute,
            MudraState.ThirdMudra => MudraState.ReadyToExecute,
            _ => State
        };
    }

    public void CompleteSequence()
    {
        Reset();
    }

    public void Reset()
    {
        State = MudraState.Idle;
        TargetNinjutsu = NINActions.NinjutsuType.None;
        Mudra1 = NINActions.MudraType.None;
        Mudra2 = NINActions.MudraType.None;
        Mudra3 = NINActions.MudraType.None;
        MudraCount = 0;
        _sequenceTimer.Reset();
    }

    public int GetRequiredMudraCount()
    {
        if (Mudra3 != NINActions.MudraType.None) return 3;
        if (Mudra2 != NINActions.MudraType.None) return 2;
        if (Mudra1 != NINActions.MudraType.None) return 1;
        return 0;
    }

    public static NINActions.NinjutsuType GetRecommendedNinjutsu(
        byte level,
        bool hasKassatsu,
        bool needsSuiton,
        int enemyCount,
        bool useDoton = true,
        int dotonMinTargets = 3,
        bool hasDotonActive = false)
    {
        if (hasKassatsu)
        {
            if (enemyCount >= 3 && level >= NINActions.GokaMekkyaku.MinLevel)
                return NINActions.NinjutsuType.GokaMekkyaku;

            if (level >= NINActions.HyoshoRanryu.MinLevel)
                return NINActions.NinjutsuType.HyoshoRanryu;

            if (level >= NINActions.Raiton.MinLevel)
                return NINActions.NinjutsuType.Raiton;

            return NINActions.NinjutsuType.FumaShuriken;
        }

        if (needsSuiton && level >= NINActions.Suiton.MinLevel)
            return NINActions.NinjutsuType.Suiton;

        if (enemyCount >= 3)
        {
            if (useDoton && !hasDotonActive && enemyCount >= dotonMinTargets
                && level >= NINActions.Doton.MinLevel)
                return NINActions.NinjutsuType.Doton;

            // Doton ticking: no Katon filler, the combo fills the Ten cooldown.
            if (hasDotonActive)
                return NINActions.NinjutsuType.None;

            if (level >= NINActions.Katon.MinLevel)
                return NINActions.NinjutsuType.Katon;
        }

        if (level >= NINActions.Raiton.MinLevel)
            return NINActions.NinjutsuType.Raiton;

        return NINActions.NinjutsuType.FumaShuriken;
    }
}

public enum MudraState
{
    Idle,

    FirstMudra,

    SecondMudra,

    ThirdMudra,

    ReadyToExecute
}
