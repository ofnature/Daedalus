using System;
using System.Collections.Generic;

namespace Daedalus.Services.Diagnostics;

public enum ReviveSource
{
    /// <summary>Egeiro, Ascend, Resurrection, Raise.</summary>
    HealerRaise,

    PhoenixDown,

    VariantRaise,

    /// <summary>Occult Crescent phantom job raise.</summary>
    PhantomRaise,

    /// <summary>Lost Arise or Lost Sacrifice.</summary>
    BozjaRaise,
}

/// <summary>
/// Every revive path reports its current reason here for the Revive debug tab. Static because the reporters share
/// no owner; nothing behavioural reads it.
/// </summary>
public static class ReviveDiagnostics
{
    /// <summary><see cref="AtUtc"/> is when the current state was first reported.</summary>
    public readonly record struct Entry(ReviveSource Source, string State, DateTime AtUtc)
    {
        public double AgeSeconds => Math.Max(0d, (DateTime.UtcNow - AtUtc).TotalSeconds);
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<ReviveSource, Entry> Latest = [];

    /// <summary>Cheap enough to call every frame.</summary>
    public static void Report(ReviveSource source, string state)
    {
        if (string.IsNullOrWhiteSpace(state))
            return;

        lock (Gate)
        {
            // Keep the timestamp while the state is unchanged.
            if (Latest.TryGetValue(source, out var prev) && prev.State == state)
                return;

            Latest[source] = new Entry(source, state, DateTime.UtcNow);
        }
    }

    /// <summary>Newest first.</summary>
    public static IReadOnlyList<Entry> Snapshot()
    {
        lock (Gate)
        {
            var all = new List<Entry>(Latest.Values);
            all.Sort(static (a, b) => b.AtUtc.CompareTo(a.AtUtc));
            return all;
        }
    }

    public static Entry? For(ReviveSource source)
    {
        lock (Gate)
            return Latest.TryGetValue(source, out var e) ? e : null;
    }

    public static void Reset()
    {
        lock (Gate)
            Latest.Clear();
    }
}
