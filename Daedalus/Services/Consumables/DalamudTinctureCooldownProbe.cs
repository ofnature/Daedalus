using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Data;

namespace Daedalus.Services.Consumables;

/// <summary>
/// Tinctures share a 270s recast group, so any tincture's item id reads the shared cooldown.
/// Adapted from RotationSolverReborn's <c>BaseItem.ItemCooldown</c>.
/// </summary>
public sealed class DalamudTinctureCooldownProbe : ITinctureCooldownProbe
{
    private readonly IErrorMetricsService? _errorMetrics;

    public DalamudTinctureCooldownProbe(IErrorMetricsService? errorMetrics = null)
    {
        _errorMetrics = errorMetrics;
    }

    public unsafe float GetTinctureCooldownRemaining()
    {
        var am = SafeGameAccess.GetActionManager(_errorMetrics);
        if (am == null) return 0f;

        var total = am->GetRecastTime(ActionType.Item, ConsumableIds.TinctureOfStrength_NQ);
        var elapsed = am->GetRecastTimeElapsed(ActionType.Item, ConsumableIds.TinctureOfStrength_NQ);
        var remaining = total - elapsed;
        return remaining > 0f ? remaining : 0f;
    }
}
