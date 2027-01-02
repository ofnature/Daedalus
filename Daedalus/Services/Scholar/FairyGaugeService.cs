using System;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Daedalus.Services.Scholar;

/// <summary>Scholar Fairy Gauge, filled by Aetherflow abilities and spent by Fey Union.</summary>
public sealed class FairyGaugeService : IFairyGaugeService
{
    public const int MaxGauge = 100;

    // Gauge spent per Fey Union tick; a tick is every 3 s.
    public const int FeyUnionCostPerTick = 10;

    public const int MinGaugeForFeyUnion = 10;

    public int CurrentGauge => GetFairyGauge();

    public bool HasGauge => CurrentGauge > 0;

    public bool CanUseFeyUnion => CurrentGauge >= MinGaugeForFeyUnion;

    public bool IsNearMax => CurrentGauge >= 90;

    public bool ShouldUseFeyUnionToPreventOvercap(int aetherflowStacks)
    {
        var potentialGauge = CurrentGauge + (aetherflowStacks * AetherflowTrackingService.FairyGaugePerStack);
        return potentialGauge > MaxGauge;
    }

    public int EstimatedFeyUnionTicks => CurrentGauge / FeyUnionCostPerTick;

    public float EstimatedFeyUnionDuration => EstimatedFeyUnionTicks * 3f;

    // Use the typed ClientStructs member: the first bytes of a job gauge are its vtable pointer.
    private static unsafe int GetFairyGauge()
    {
        try
        {
            var jobGauge = Daedalus.Services.SafeGameAccess.GetJobGaugeManager();
            if (jobGauge == null)
                return 0;

            return jobGauge->Scholar.FairyGauge;
        }
        catch
        {
            return 0;
        }
    }
}

public interface IFairyGaugeService
{
    int CurrentGauge { get; }

    bool HasGauge { get; }

    bool CanUseFeyUnion { get; }

    bool IsNearMax { get; }

    bool ShouldUseFeyUnionToPreventOvercap(int aetherflowStacks);

    int EstimatedFeyUnionTicks { get; }

    float EstimatedFeyUnionDuration { get; }
}
