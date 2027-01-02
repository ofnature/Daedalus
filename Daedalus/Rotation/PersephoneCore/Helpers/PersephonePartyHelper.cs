using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;

namespace Daedalus.Rotation.PersephoneCore.Helpers;

public sealed class PersephonePartyHelper
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;

    public PersephonePartyHelper(IObjectTable objectTable, IPartyList partyList)
    {
        _objectTable = objectTable;
        _partyList = partyList;
    }

    /// <summary>Party members including the player; just the player when solo.</summary>
    public IEnumerable<IPlayerCharacter> GetAllPartyMembers(IPlayerCharacter player)
    {
        if (_partyList.Length == 0)
        {
            yield return player;
            yield break;
        }

        foreach (var member in _partyList)
        {
            if (member.GameObject is IPlayerCharacter pc)
            {
                yield return pc;
            }
        }
    }

    public float GetHpPercent(IPlayerCharacter character)
    {
        if (character.MaxHp == 0)
            return 1f;

        return (float)character.CurrentHp / character.MaxHp;
    }

    public int GetPartySize()
    {
        return _partyList.Length > 0 ? _partyList.Length : 1;
    }

    public bool IsInParty()
    {
        return _partyList.Length > 0;
    }

    public IPlayerCharacter? GetLowestHpMember(IPlayerCharacter player)
    {
        IPlayerCharacter? lowestMember = null;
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

    /// <summary>Lowest living party member below the threshold (0-1), or null.</summary>
    public IPlayerCharacter? FindRekindleTarget(IPlayerCharacter player, float minHpThreshold = 0.8f)
    {
        IPlayerCharacter? bestTarget = null;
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
