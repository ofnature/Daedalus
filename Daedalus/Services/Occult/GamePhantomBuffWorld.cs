using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Services.Action;

namespace Daedalus.Services.Occult;

/// <summary>
/// Every read fails closed, since a bad read that looks like "job switched" or "buff landed" would advance the cycle.
/// </summary>
public sealed class GamePhantomBuffWorld : IPhantomBuffWorld
{
    /// <summary>Knowledge Crystal EventObj.</summary>
    private const uint KnowledgeCrystalBaseId = 2007457;

    private const float CrystalRangeYalms = 8f;

    private readonly PhantomJobService _phantomJobs;
    private readonly IActionService _actionService;
    private readonly IObjectTable _objectTable;
    private readonly ICondition _condition;
    private readonly Action<string>? _log;

    public GamePhantomBuffWorld(
        PhantomJobService phantomJobs,
        IActionService actionService,
        IObjectTable objectTable,
        ICondition condition,
        Action<string>? log = null)
    {
        _phantomJobs = phantomJobs;
        _actionService = actionService;
        _objectTable = objectTable;
        _condition = condition;
        _log = log;
    }

    public PhantomJob ActiveJob
    {
        get
        {
            try { return _phantomJobs.GetActiveJob().Job; }
            catch { return PhantomJob.None; }
        }
    }

    public IReadOnlyDictionary<PhantomJob, byte> JobLevels
    {
        get
        {
            try { return _phantomJobs.GetSnapshot().JobLevels; }
            catch { return new Dictionary<PhantomJob, byte>(); }
        }
    }

    public bool InOccultZone
    {
        get
        {
            try { return _phantomJobs.IsInOccultCrescent; }
            catch { return false; }
        }
    }

    public bool InCombat
    {
        get
        {
            try { return _condition[ConditionFlag.InCombat]; }
            catch { return true; }
        }
    }

    public bool NearKnowledgeCrystal
    {
        get
        {
            try
            {
                if (_objectTable.LocalPlayer is not { } player)
                    return false;

                foreach (var obj in _objectTable)
                {
                    if (obj.ObjectKind != Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj)
                        continue;
                    if (obj.BaseId != KnowledgeCrystalBaseId)
                        continue;
                    if (Vector3.Distance(player.Position, obj.Position) <= CrystalRangeYalms)
                        return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// The byte is the MKDSupportJob RowId from <see cref="PhantomJobData.GetSupportJobRowIndex"/>, shared with the read side.
    /// </summary>
    public unsafe bool ChangeSupportJob(PhantomJob job)
    {
        try
        {
            var row = PhantomJobData.GetSupportJobRowIndex(job);
            if (row < 0 || row > byte.MaxValue)
                return false;

            return FFXIVClientStructs.FFXIV.Client.Game.InstanceContent
                .PublicContentOccultCrescent.ChangeSupportJob((byte)row);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"ChangeSupportJob({job}) threw: {ex.Message}");
            return false;
        }
    }

    public bool CanCast(uint actionId)
    {
        try { return _actionService.CanExecuteActionId(actionId); }
        catch { return false; }
    }

    public bool Cast(uint actionId, string actionName)
    {
        try
        {
            if (_objectTable.LocalPlayer is not { } player)
                return false;

            // Raw submit: no combat gate, so it works out of combat where the scheduler does not run.
            var definition = _phantomJobs.GetOrBuildDefinition(actionId, actionName);
            return _actionService.ExecuteOgcdRaw(definition, actionId, player.GameObjectId);
        }
        catch (Exception ex)
        {
            _log?.Invoke($"Buff cast {actionName} threw: {ex.Message}");
            return false;
        }
    }

    public float StatusRemaining(uint statusId)
    {
        try
        {
            if (_objectTable.LocalPlayer is not { } player || player.StatusList is null)
                return 0f;

            foreach (var status in player.StatusList)
            {
                if (status != null && status.StatusId == statusId)
                    return Math.Abs(status.RemainingTime);
            }

            return 0f;
        }
        catch
        {
            return 0f;
        }
    }
}
