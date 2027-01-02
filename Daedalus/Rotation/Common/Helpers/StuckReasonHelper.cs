using System.Collections.Generic;
using System;
using System.Linq;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Formats the scheduler's gate-fail reasons into the "why nothing fired" line of the Why Stuck panel.
/// </summary>
public static class StuckReasonHelper
{
    private const int MaxShown = 4;

    /// <summary>
    /// Summary when no candidate dispatched and at least one was rejected; null when something fired or the
    /// queue was empty.
    /// </summary>
    public static string? Describe(bool dispatched, IReadOnlyList<string> gateFailReasons)
    {
        if (dispatched || gateFailReasons.Count == 0)
            return null;

        // Game status 582 stays visible: sustained 582 can be the only sign of a GCD stall.
        var real = gateFailReasons.Where(r => !IsBenign(r)).ToList();
        if (real.Count == 0)
            return null;

        var joined = string.Join("; ", real.Take(MaxShown));
        return real.Count > MaxShown
            ? $"Stuck — {joined}; +{real.Count - MaxShown} more"
            : $"Stuck — {joined}";
    }

    /// <summary>Only our own duplicate-submit guard is noise.</summary>
    public static bool IsBenign(string reason)
        => reason.Contains("already submitted", StringComparison.OrdinalIgnoreCase);
}
