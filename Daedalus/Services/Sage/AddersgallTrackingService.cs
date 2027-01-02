using System;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Sage;

/// <summary>Sage Addersgall gauge: 1 stack per 20 s up to 3, and the timer pauses at max.</summary>
public sealed class AddersgallTrackingService : IAddersgallTrackingService
{
    private readonly IJobGauges _jobGauges;

    public AddersgallTrackingService(IJobGauges jobGauges)
    {
        _jobGauges = jobGauges;
    }

    public const int MaxStacks = 3;

    public const float RegenInterval = 20f;

    // Fraction of max MP restored per Addersgall ability.
    public const float MpRestorePercent = 0.07f;

    public int CurrentStacks => GetAddersgallStacks();

    /// <summary>Seconds until the next stack; 0 at max, where the timer pauses.</summary>
    public float TimerRemaining => GetAddersgallTimer();

    public bool HasStacks => CurrentStacks > 0;

    public bool IsAtMax => CurrentStacks >= MaxStacks;

    public bool IsTimerPaused => IsAtMax;

    public bool ShouldPreventCap(float windowSeconds = 3f)
    {
        var stacks = CurrentStacks;
        var timer = TimerRemaining;

        if (stacks >= MaxStacks)
            return true;

        if (stacks == MaxStacks - 1 && timer <= windowSeconds && timer > 0)
            return true;

        return false;
    }

    public bool CanAfford(int cost = 1) => CurrentStacks >= cost;

    public bool HasStacksAboveReserve(int reserveCount) => CurrentStacks > reserveCount;

    public bool ShouldReserveForHealing(int reserveCount, bool partyHealthCritical)
    {
        if (partyHealthCritical)
            return false;

        return CurrentStacks <= reserveCount;
    }

    private int GetAddersgallStacks()
    {
        try
        {
            return _jobGauges.Get<SGEGauge>().Addersgall;
        }
        catch
        {
            return 0;
        }
    }

    // The gauge holds the timer in milliseconds.
    private float GetAddersgallTimer()
    {
        try
        {
            return _jobGauges.Get<SGEGauge>().AddersgallTimer / 1000f;
        }
        catch
        {
            return 0f;
        }
    }
}

public interface IAddersgallTrackingService
{
    int CurrentStacks { get; }

    float TimerRemaining { get; }

    bool HasStacks { get; }

    bool IsAtMax { get; }

    bool IsTimerPaused { get; }

    bool ShouldPreventCap(float windowSeconds = 3f);

    bool CanAfford(int cost = 1);

    bool HasStacksAboveReserve(int reserveCount);

    bool ShouldReserveForHealing(int reserveCount, bool partyHealthCritical);
}
