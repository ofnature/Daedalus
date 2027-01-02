using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace Daedalus.Services.Debuff;

/// <summary>Lower value is higher priority.</summary>
public enum DebuffPriority
{
    /// <summary>Doom, Throttle: the player dies unless cleansed.</summary>
    Lethal = 0,

    High = 1,

    Medium = 2,

    Low = 3,

    /// <summary>Not cleansable.</summary>
    None = int.MaxValue
}

public sealed class DebuffDetectionService : IDebuffDetectionService
{
    private readonly IDataManager _dataManager;
    private readonly Lumina.Excel.ExcelSheet<Status>? _statusSheet;

    private static readonly HashSet<uint> LethalDebuffs = new()
    {
        910,   // Doom
        1769,  // Throttle
        2519,  // Doom (Bozja)
        3364,  // Doom (variant dungeon)
    };

    private static readonly HashSet<uint> HighPriorityDebuffs = new()
    {
        714,   // Vulnerability Up
        638,   // Damage Down
        1195,  // Vulnerability Up
    };

    private static readonly HashSet<uint> MediumPriorityDebuffs = new()
    {
        17,    // Paralysis
        7,     // Silence
        6,     // Pacification
        3,     // Sleep
        18,    // Stun
    };

    private static readonly HashSet<uint> LowPriorityDebuffs = new()
    {
        13,    // Bind
        14,    // Heavy
        15,    // Blind
        564,   // Leaden
    };

    public DebuffDetectionService(IDataManager dataManager)
    {
        _dataManager = dataManager;
        _statusSheet = dataManager.GetExcelSheet<Status>();
    }

    /// <summary>The Status sheet's CanDispel flag.</summary>
    public bool IsDispellable(uint statusId)
    {
        if (_statusSheet == null)
            return false;

        var status = _statusSheet.GetRowOrDefault(statusId);
        return status.HasValue && status.Value.CanDispel;
    }

    /// <inheritdoc />
    public bool IsDispellableBuff(uint statusId)
    {
        if (_statusSheet == null)
            return false;

        var status = _statusSheet.GetRowOrDefault(statusId);
        return status.HasValue && status.Value.CanDispel && status.Value.StatusCategory == 1;
    }

    public DebuffPriority GetDebuffPriority(uint statusId)
    {
        if (LethalDebuffs.Contains(statusId))
            return DebuffPriority.Lethal;
        if (HighPriorityDebuffs.Contains(statusId))
            return DebuffPriority.High;
        if (MediumPriorityDebuffs.Contains(statusId))
            return DebuffPriority.Medium;
        if (LowPriorityDebuffs.Contains(statusId))
            return DebuffPriority.Low;

        // Unknown ids are Medium: most duty cleanse mechanics use a unique status id.
        return DebuffPriority.Medium;
    }

    /// <summary>Ties go to the shortest remaining time; statusId 0 and None when nothing is dispellable.</summary>
    public (uint statusId, DebuffPriority priority, float remainingTime) FindHighestPriorityDebuff(IBattleChara target)
    {
        uint bestStatusId = 0;
        var bestPriority = DebuffPriority.None;
        float bestRemainingTime = float.MaxValue;

        if (target.StatusList == null)
            return (0, DebuffPriority.None, 0);

        foreach (var status in target.StatusList)
        {
            if (!IsDispellable(status.StatusId))
                continue;

            var priority = GetDebuffPriority(status.StatusId);

            if (priority < bestPriority ||
                (priority == bestPriority && status.RemainingTime < bestRemainingTime))
            {
                bestStatusId = status.StatusId;
                bestPriority = priority;
                bestRemainingTime = status.RemainingTime;
            }
        }

        return (bestStatusId, bestPriority, bestRemainingTime);
    }
}
