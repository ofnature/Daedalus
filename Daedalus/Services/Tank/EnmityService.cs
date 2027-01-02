using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Services.Tank;

/// <summary>Aggro state, using the target's current target as a proxy for the enmity list.</summary>
public sealed class EnmityService : IEnmityService
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;

    public EnmityService(IObjectTable objectTable, IPartyList partyList)
    {
        _objectTable = objectTable;
        _partyList = partyList;
    }

    /// <inheritdoc />
    public int GetEnmityPosition(IBattleChara target, uint playerEntityId)
    {
        if (target.TargetObjectId == playerEntityId)
            return 1;

        if (target.TargetObjectId != 0 && target.TargetObjectId != playerEntityId)
            return 2;

        return 0;
    }

    /// <inheritdoc />
    public bool IsMainTankOn(IBattleChara target, uint playerEntityId)
    {
        return target.TargetObjectId == playerEntityId;
    }

    /// <inheritdoc />
    public bool HasCoTankAggro(IBattleChara target, uint playerEntityId)
    {
        var targetId = target.TargetObjectId;
        if (targetId == 0 || targetId == playerEntityId)
            return false;

        foreach (var member in _partyList)
        {
            if (member.EntityId == targetId && member.EntityId != playerEntityId)
            {
                var partyMember = _objectTable.SearchById(member.EntityId) as IBattleChara;
                if (partyMember != null && JobRegistry.IsTank(partyMember.ClassJob.RowId))
                    return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public uint GetMainTankId(IBattleChara target)
    {
        return (uint)target.TargetObjectId;
    }

    /// <inheritdoc />
    public bool IsLosingAggro(IBattleChara target, uint playerEntityId, float threshold = 0.9f)
    {
        return !IsMainTankOn(target, playerEntityId);
    }

    /// <inheritdoc />
    public bool HasLostAggroToOther(IBattleChara target, uint playerEntityId)
    {
        // An idle mob has no target and does not count as lost, so the dash to engage still works.
        var focus = target.TargetObjectId;
        return focus != 0 && focus != playerEntityId;
    }
}
