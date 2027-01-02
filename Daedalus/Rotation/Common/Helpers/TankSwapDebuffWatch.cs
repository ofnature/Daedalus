using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Status ids that count as buster stacks for the auto tank swap: detrimental (category 2), stackable
/// Status sheet rows whose English description says damage taken is increased. The sheet has no effect
/// data, so the wording is the only signal. Before <see cref="Initialize"/>, or if it fails, every stacked status matches.
/// </summary>
public static class TankSwapDebuffWatch
{
    private static readonly object Gate = new();
    private static HashSet<uint>? _defaults;
    private static readonly Dictionary<ushort, HashSet<uint>> ContentOverrides = new();
    private static Func<ushort>? _territorySource;

    internal const string DamageTakenPhrase = "damage taken is increased";

    /// <summary>Call once at plugin start.</summary>
    public static void Initialize(IDataManager dataManager, Func<ushort> territorySource, IPluginLog? log = null)
    {
        _territorySource = territorySource;
        try
        {
            var sheet = dataManager.GetExcelSheet<Lumina.Excel.Sheets.Status>();
            if (sheet == null)
                return;

            var defaults = new HashSet<uint>();
            foreach (var row in sheet)
            {
                if (MatchesDamageTakenDebuff(row.StatusCategory, row.MaxStacks, row.Description.ExtractText()))
                    defaults.Add(row.RowId);
            }

            lock (Gate)
                _defaults = defaults;

            log?.Info("[TankSwap] debuff watchlist: {0} damage-taken-up stack debuffs from the Status sheet", defaults.Count);
        }
        catch (Exception ex)
        {
            log?.Warning(ex, "[TankSwap] Status sheet probe failed — stack trigger watches all stacked statuses");
        }
    }

    /// <summary>Call on plugin unload so the statics do not survive a reload.</summary>
    public static void Shutdown()
    {
        lock (Gate)
        {
            _defaults = null;
            ContentOverrides.Clear();
            _territorySource = null;
        }
    }

    internal static bool MatchesDamageTakenDebuff(byte statusCategory, byte maxStacks, string? description)
    {
        const byte detrimental = 2;
        if (statusCategory != detrimental)
            return false;

        if (maxStacks < 2)
            return false;

        return description != null
               && description.Contains(DamageTakenPhrase, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Extra buster-stack status ids for one territory; 0 means everywhere.</summary>
    public static void RegisterContentOverride(ushort territoryId, params uint[] statusIds)
    {
        lock (Gate)
        {
            if (!ContentOverrides.TryGetValue(territoryId, out var set))
                ContentOverrides[territoryId] = set = new HashSet<uint>();
            foreach (var id in statusIds)
                set.Add(id);
        }
    }

    /// <summary>True when the status id feeds the stack trigger; always true before initialization.</summary>
    public static bool IsWatched(uint statusId)
    {
        lock (Gate)
        {
            if (_defaults == null)
                return true;

            return _defaults.Contains(statusId) || IsOverriddenLocked(statusId);
        }
    }

    private static bool IsOverriddenLocked(uint statusId)
    {
        if (ContentOverrides.TryGetValue(0, out var global) && global.Contains(statusId))
            return true;

        var territory = _territorySource?.Invoke() ?? 0;
        return territory != 0
               && ContentOverrides.TryGetValue(territory, out var scoped)
               && scoped.Contains(statusId);
    }

    internal static void InitializeForTest(IEnumerable<uint>? defaults, Func<ushort>? territorySource = null)
    {
        lock (Gate)
        {
            _defaults = defaults == null ? null : new HashSet<uint>(defaults);
            ContentOverrides.Clear();
            _territorySource = territorySource;
        }
    }
}
