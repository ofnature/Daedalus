using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;

namespace Daedalus.Rotation.Common.Helpers;

public class CasterPartyHelper : BasePartyHelper
{
    public CasterPartyHelper(IObjectTable objectTable, IPartyList partyList)
        : base(objectTable, partyList)
    {
    }

    public float GetHpPercent(IBattleChara character)
    {
        return GetRawHpPercent(character);
    }

    public int GetPartySize()
    {
        return PartyList.Length > 0 ? PartyList.Length : 1;
    }

    public bool IsInParty()
    {
        return PartyList.Length > 0;
    }

    public IBattleChara? GetLowestHpMember(IPlayerCharacter player)
    {
        IBattleChara? lowestMember = null;
        var lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            var hp = GetHpPercent(member);
            if (hp < lowestHp)
            {
                lowestHp = hp;
                lowestMember = member;
            }
        }

        return lowestMember;
    }

    public int GetMembersBelowHpThreshold(IPlayerCharacter player, float threshold)
    {
        var count = 0;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (GetHpPercent(member) < threshold)
                count++;
        }

        return count;
    }

    public IBattleChara? FindUtilityTarget(IPlayerCharacter player, float minHpThreshold = 0.8f)
    {
        IBattleChara? bestTarget = null;
        var lowestHp = minHpThreshold;

        foreach (var member in GetAllPartyMembers(player))
        {
            var hp = GetHpPercent(member);
            if (hp < lowestHp && hp > 0)
            {
                lowestHp = hp;
                bestTarget = member;
            }
        }

        return bestTarget;
    }
}
