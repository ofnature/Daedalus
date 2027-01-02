using Daedalus.Services;

namespace Daedalus.Services.Consumables;

public interface IConsumableService
{
    /// <summary>The job's tincture is in the bag and the tincture recast is ready.</summary>
    bool IsTinctureReady(uint jobId);

    /// <summary>HQ preferred over NQ; false when none is in the bag.</summary>
    bool TryGetTinctureForJob(uint jobId, out uint itemId, out bool isHq);

    /// <summary>
    /// Toggle on, high-end zone, recast ready, burst active or within 5s, and either pre-pull with a pull intent or
    /// in combat. Does not check the bag: call <see cref="TryGetTinctureForJob"/> for that.
    /// </summary>
    bool ShouldUseTinctureNow(IBurstWindowService burstWindow, bool inCombat, bool prePullPhase);

    /// <summary>Warns in chat once per fight.</summary>
    void OnTinctureSkippedDueToEmptyBag(uint jobId);

    /// <summary>Resets the per-fight warning when combat starts.</summary>
    void OnCombatStateChanged(bool inCombat);

    void OnTerritoryChanged();
}

public interface IInventoryProbe
{
    /// <summary>Count across the bags, 0 if absent.</summary>
    uint GetItemCount(uint itemId);
}

public interface ITinctureCooldownProbe
{
    /// <summary>Seconds, 0 when ready.</summary>
    float GetTinctureCooldownRemaining();
}
