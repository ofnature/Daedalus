using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Daedalus.Services.Scholar;

/// <summary>Scholar Aetherflow gauge (3 stacks).</summary>
public sealed class AetherflowTrackingService : IAetherflowTrackingService
{
    public const int MaxStacks = 3;

    // Fairy Gauge gained per Aetherflow ability.
    public const int FairyGaugePerStack = 10;

    public int CurrentStacks => GetAetherflowStacks();

    public bool HasStacks => CurrentStacks > 0;

    public bool IsAtMax => CurrentStacks >= MaxStacks;

    public bool ShouldRefreshAetherflow => CurrentStacks == 0;

    public bool ShouldDumpStacks(float aetherflowCooldownRemaining, int reserveCount = 0)
    {
        var stacks = CurrentStacks;
        if (stacks <= reserveCount)
            return false;

        // Leave about 5 s to spend the remaining stacks.
        return aetherflowCooldownRemaining < 5f && stacks > 0;
    }

    public bool CanAfford(int cost = 1) => CurrentStacks >= cost;

    public bool ShouldReserveForHealing(int reserveCount, bool partyHealthCritical)
    {
        if (partyHealthCritical)
            return false;

        return CurrentStacks <= reserveCount;
    }

    /// <summary>No-op: the game consumes the stacks.</summary>
    public void ConsumeStack()
    {
    }

    /// <summary>Seconds left on the Aetherflow recast.</summary>
    public unsafe float GetCooldownRemaining()
    {
        try
        {
            var actionManager = ActionManager.Instance();
            if (actionManager == null)
                return 60f;

            const uint aetherflowActionId = 166;
            var recastGroup = actionManager->GetRecastGroup(1, aetherflowActionId);
            var recastInfo = actionManager->GetRecastGroupDetail(recastGroup);

            if (recastInfo == null || !recastInfo->IsActive)
                return 0f;

            return Math.Max(0f, recastInfo->Total - recastInfo->Elapsed);
        }
        catch
        {
            return 60f;
        }
    }

    // Use the typed ClientStructs member: the first bytes of a job gauge are its vtable pointer.
    private static unsafe int GetAetherflowStacks()
    {
        try
        {
            var jobGauge = Daedalus.Services.SafeGameAccess.GetJobGaugeManager();
            if (jobGauge == null)
                return 0;

            return jobGauge->Scholar.Aetherflow;
        }
        catch
        {
            return 0;
        }
    }
}

public interface IAetherflowTrackingService
{
    int CurrentStacks { get; }

    bool HasStacks { get; }

    bool IsAtMax { get; }

    bool ShouldRefreshAetherflow { get; }

    bool ShouldDumpStacks(float aetherflowCooldownRemaining, int reserveCount = 0);

    bool CanAfford(int cost = 1);

    bool ShouldReserveForHealing(int reserveCount, bool partyHealthCritical);

    void ConsumeStack();

    float GetCooldownRemaining();
}
