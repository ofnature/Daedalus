using System;
using System.Collections.Generic;
using Daedalus.Data;

namespace Daedalus.Services.Consumables;

/// <param name="Stock">Keyed by <see cref="EtherVariant.InventoryId"/>.</param>
/// <param name="SecondsSinceRefusal">Since the game last refused one (blocked duty, unseen recast).</param>
public readonly record struct EtherSituation(
    bool Enabled,
    bool Alive,
    bool UsesMp,
    uint CurrentMp,
    uint MaxMp,
    float MpThreshold,
    IReadOnlyDictionary<uint, uint> Stock,
    double SecondsSinceOwnUse,
    double SecondsSinceRefusal,
    bool IsCasting);

/// <param name="Choice">Meaningless unless <paramref name="Fire"/>.</param>
public readonly record struct EtherDecision(bool Fire, EtherVariant Choice, string Reason);

/// <summary>Uses the strongest ether held, and warns when stock runs low before it is empty.</summary>
public static class EtherPolicy
{
    /// <summary>Items share a recast the plugin cannot read, so attempts are paced.</summary>
    public const float RecastSeconds = 5f;

    public const float RefusalBackoffSeconds = 30f;

    public const int RunningLowCount = 5;

    /// <summary>By restore value, in <see cref="EtherItems.BestFirst"/> order.</summary>
    public static bool TrySelect(IReadOnlyDictionary<uint, uint> stock, out EtherVariant choice)
    {
        foreach (var variant in EtherItems.BestFirst)
        {
            if (stock.TryGetValue(variant.InventoryId, out var count) && count > 0)
            {
                choice = variant;
                return true;
            }
        }

        choice = default;
        return false;
    }

    public static int TotalHeld(IReadOnlyDictionary<uint, uint> stock)
    {
        var total = 0;
        foreach (var variant in EtherItems.All)
        {
            if (stock.TryGetValue(variant.InventoryId, out var count))
                total += (int)count;
        }

        return total;
    }

    /// <summary>False at zero: the warning is for while some remain.</summary>
    public static bool IsRunningLow(IReadOnlyDictionary<uint, uint> stock)
    {
        var total = TotalHeld(stock);
        return total > 0 && total <= RunningLowCount;
    }

    /// <summary>Ordered so the reason names the first thing that would have to change.</summary>
    public static EtherDecision Decide(in EtherSituation s)
    {
        if (!s.Enabled)
            return new(false, default, "disabled in settings");
        if (!s.Alive)
            return new(false, default, "dead");
        if (!s.UsesMp || s.MaxMp == 0)
            return new(false, default, "job has no MP pool");

        var mpPct = (float)s.CurrentMp / s.MaxMp;
        if (mpPct >= s.MpThreshold)
            return new(false, default, $"MP {mpPct:P0} — above {s.MpThreshold:P0}");

        if (s.SecondsSinceOwnUse < RecastSeconds)
            return new(false, default, "item recast rolling");
        if (s.SecondsSinceRefusal < RefusalBackoffSeconds)
            return new(false, default, "backing off — the game refused an ether here");
        if (s.IsCasting)
            return new(false, default, "already casting");

        if (!TrySelect(s.Stock, out var choice))
            return new(false, default, "no ethers left");

        return new(true, choice, $"{choice.DisplayName} (+{choice.RestoreAt(s.MaxMp):N0} MP)");
    }
}
