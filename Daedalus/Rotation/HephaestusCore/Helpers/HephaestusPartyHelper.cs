using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.HephaestusCore.Helpers;

public sealed class HephaestusPartyHelper : BasePartyHelper
{
    public HephaestusPartyHelper(IObjectTable objectTable, IPartyList partyList)
        : base(objectTable, partyList)
    {
    }

    public IBattleChara? FindCoTank(IPlayerCharacter player)
    {
        foreach (var member in PartyList)
        {
            if (member.EntityId == player.GameObjectId)
                continue;

            var partyMember = ObjectTable.SearchById(member.EntityId) as IBattleChara;
            if (partyMember != null && JobRegistry.IsTank(partyMember.ClassJob.RowId))
                return partyMember;
        }
        return null;
    }

    public float GetHpPercent(IBattleChara character)
    {
        return GetRawHpPercent(character);
    }

    /// <summary>Self if below the threshold, else the lowest member below it, else null.</summary>
    public IBattleChara? FindAuroraTarget(IPlayerCharacter player, float hpThreshold = 0.70f)
    {
        IBattleChara? lowestMember = null;
        float lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            var hp = GetHpPercent(member);

            if (member.GameObjectId == player.GameObjectId && hp < hpThreshold)
                return member;

            if (hp < hpThreshold && hp < lowestHp)
            {
                lowestHp = hp;
                lowestMember = member;
            }
        }

        return lowestMember;
    }

    /// <summary>First injured self or co-tank in party order, else the lowest other member below the threshold.</summary>
    public IBattleChara? FindHeartOfCorundumTarget(IPlayerCharacter player, float hpThreshold = 0.80f)
    {
        IBattleChara? lowestMember = null;
        float lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            var hp = GetHpPercent(member);

            if (member.GameObjectId == player.GameObjectId && hp < hpThreshold)
                return member;

            if (member.GameObjectId != player.GameObjectId &&
                JobRegistry.IsTank(member.ClassJob.RowId) && hp < 0.80f)
                return member;

            if (member.GameObjectId != player.GameObjectId && hp < hpThreshold && hp < lowestHp)
            {
                lowestHp = hp;
                lowestMember = member;
            }
        }

        return lowestMember;
    }

    public int CountInjuredMembers(IPlayerCharacter player, float threshold = 0.80f)
    {
        var count = 0;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (GetHpPercent(member) < threshold)
                count++;
        }
        return count;
    }
}
