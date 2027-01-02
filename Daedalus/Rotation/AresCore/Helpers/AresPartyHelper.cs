using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.AresCore.Helpers;

public sealed class AresPartyHelper : BasePartyHelper
{
    public AresPartyHelper(IObjectTable objectTable, IPartyList partyList)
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

    /// <summary>HP Recovery Down, a heal block missing from the shared no-heal list (as in RSR).</summary>
    private const uint HpRecoveryDownStatusId = 2852;

    /// <summary>Lowest-HP other member below <paramref name="hpThreshold"/>, skipping anyone under an invuln or heal block that outlasts two GCDs.</summary>
    /// <param name="noHealStatusRemaining">Test seam: seconds left on the member's longest invuln or heal block, 0 if none.</param>
    public IBattleChara? FindNascentFlashTarget(
        IPlayerCharacter player,
        float hpThreshold = 0.60f,
        float gcdDuration = 2.5f,
        Func<IBattleChara, float>? noHealStatusRemaining = null)
    {
        IBattleChara? lowestMember = null;
        float lowestHp = 1f;
        noHealStatusRemaining ??= GetNoHealStatusRemaining;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.GameObjectId == player.GameObjectId)
                continue;

            // As RSR's CanBeHealed: low HP under an invuln is not danger (Superbolide sits at 1 HP).
            // Walking Dead is not in the list: that DRK needs healing.
            if (noHealStatusRemaining(member) > 2f * gcdDuration)
                continue;

            var hp = GetHpPercent(member);
            if (hp < hpThreshold && hp < lowestHp)
            {
                lowestHp = hp;
                lowestMember = member;
            }
        }

        return lowestMember;
    }

    internal static bool IsNascentFlashBlockingStatus(uint statusId)
        => HealerPartyHelper.IsNoHealStatusId(statusId) || statusId == HpRecoveryDownStatusId;

    private static float GetNoHealStatusRemaining(IBattleChara member)
    {
        if (member.StatusList == null)
            return 0f;

        var longest = 0f;
        foreach (var status in member.StatusList)
        {
            if (IsNascentFlashBlockingStatus(status.StatusId) && status.RemainingTime > longest)
                longest = status.RemainingTime;
        }
        return longest;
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
