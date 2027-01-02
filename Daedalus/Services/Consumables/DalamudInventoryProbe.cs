using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Data;

namespace Daedalus.Services.Consumables;

/// <summary>
/// Accepts HQ ids encoded as NQ id + 1,000,000 and splits them, because the native
/// <c>GetInventoryItemCount</c> takes a separate HQ flag.
/// </summary>
public sealed class DalamudInventoryProbe : IInventoryProbe
{
    private readonly IErrorMetricsService? _errorMetrics;

    public DalamudInventoryProbe(IErrorMetricsService? errorMetrics = null)
    {
        _errorMetrics = errorMetrics;
    }

    public unsafe uint GetItemCount(uint itemId)
    {
        var mgr = SafeGameAccess.GetInventoryManager(_errorMetrics);
        if (mgr == null) return 0u;

        var isHq = itemId >= ConsumableIds.HqOffset;
        var resolvedId = isHq ? itemId - ConsumableIds.HqOffset : itemId;

        var count = mgr->GetInventoryItemCount(resolvedId, isHq);
        return count < 0 ? 0u : (uint)count;
    }
}
