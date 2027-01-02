using Dalamud.Plugin.Services;
using Daedalus.Services.Action;

namespace Daedalus.Services.Consumables;

public interface ITinctureDispatcher
{
    bool TryDispatch(uint jobId, bool inCombat, bool prePullPhase);
}

/// <summary>Tincture gate, item pick and dispatch, shared by the pre-pull opener and the in-combat re-pot.</summary>
public sealed class TinctureDispatcher : ITinctureDispatcher
{
    private readonly IConsumableService _consumables;
    private readonly IBurstWindowService _burstWindow;
    private readonly IActionService _actionService;
    private readonly IObjectTable _objectTable;

    public TinctureDispatcher(
        IConsumableService consumables,
        IBurstWindowService burstWindow,
        IActionService actionService,
        IObjectTable objectTable)
    {
        _consumables = consumables;
        _burstWindow = burstWindow;
        _actionService = actionService;
        _objectTable = objectTable;
    }

    /// <summary>True when dispatched; the caller treats the frame's oGCD slot as spent.</summary>
    public bool TryDispatch(uint jobId, bool inCombat, bool prePullPhase)
    {
        if (!_consumables.ShouldUseTinctureNow(_burstWindow, inCombat, prePullPhase))
            return false;

        if (!_consumables.TryGetTinctureForJob(jobId, out var itemId, out var isHq))
        {
            _consumables.OnTinctureSkippedDueToEmptyBag(jobId);
            return false;
        }

        var targetId = _objectTable.LocalPlayer?.GameObjectId ?? 0ul;
        return _actionService.ExecuteItem(itemId, isHq, targetId);
    }
}
