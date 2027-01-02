using System;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Sage;

/// <summary>Sage Addersting gauge: gained when a Eukrasian Diagnosis shield breaks, spent by Toxikon.</summary>
public sealed class AdderstingTrackingService : IAdderstingTrackingService
{
    private readonly IJobGauges _jobGauges;

    public AdderstingTrackingService(IJobGauges jobGauges)
    {
        _jobGauges = jobGauges;
    }

    public const int MaxStacks = 3;

    public int CurrentStacks => GetAdderstingStacks();

    public bool HasStacks => CurrentStacks > 0;

    public bool IsAtMax => CurrentStacks >= MaxStacks;

    public bool CanAfford(int cost = 1) => CurrentStacks >= cost;

    public bool ShouldUseToxikon(bool isMoving)
    {
        if (!HasStacks)
            return false;

        return isMoving;
    }

    public bool ShouldGenerateDuringDowntime(bool inCombat, bool hasBossTarget)
    {
        if (IsAtMax)
            return false;

        return inCombat && !hasBossTarget;
    }

    private int GetAdderstingStacks()
    {
        try
        {
            return _jobGauges.Get<SGEGauge>().Addersting;
        }
        catch
        {
            return 0;
        }
    }
}

public interface IAdderstingTrackingService
{
    int CurrentStacks { get; }

    bool HasStacks { get; }

    bool IsAtMax { get; }

    bool CanAfford(int cost = 1);

    bool ShouldUseToxikon(bool isMoving);

    bool ShouldGenerateDuringDowntime(bool inCombat, bool hasBossTarget);
}
