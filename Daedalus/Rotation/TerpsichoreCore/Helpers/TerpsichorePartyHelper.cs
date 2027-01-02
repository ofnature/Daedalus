using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.TerpsichoreCore.Helpers;

public sealed class TerpsichorePartyHelper
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;

    // Dance partner rank, best first: a static job ranking by how much each gains from the Finish buffs.
    private static readonly uint[] PartnerPriority = new[]
    {
        JobRegistry.Pictomancer,
        JobRegistry.Samurai,
        JobRegistry.Viper,
        JobRegistry.Monk,
        JobRegistry.Dragoon,
        JobRegistry.Reaper,
        JobRegistry.Ninja,
        JobRegistry.BlackMage,
        JobRegistry.Summoner,
        JobRegistry.RedMage,
        JobRegistry.Machinist,
        JobRegistry.Bard,
        JobRegistry.Dancer,
        JobRegistry.Paladin,
        JobRegistry.Gladiator,
        JobRegistry.Warrior,
        JobRegistry.Marauder,
        JobRegistry.DarkKnight,
        JobRegistry.Gunbreaker,
        JobRegistry.WhiteMage,
        JobRegistry.Conjurer,
        JobRegistry.Scholar,
        JobRegistry.Arcanist,
        JobRegistry.Astrologian,
        JobRegistry.Sage
    };

    public TerpsichorePartyHelper(IObjectTable objectTable, IPartyList partyList)
    {
        _objectTable = objectTable;
        _partyList = partyList;
    }

    /// <summary>
    /// The party list in a real party, otherwise the player plus Trust/Duty Support allies from the object
    /// table: the party list is empty in Trust content.
    /// </summary>
    public IEnumerable<IBattleChara> GetAllPartyMembers(IPlayerCharacter player)
    {
        if (_partyList.Length > 0)
        {
            foreach (var member in _partyList)
            {
                if (member.GameObject is IBattleChara battleChara)
                {
                    yield return battleChara;
                }
            }
            yield break;
        }

        yield return player;

        foreach (var obj in _objectTable)
        {
            if (BasePartyHelper.IsValidTrustNpc(obj, out var npc))
                yield return npc!;
        }
    }

    public float GetHpPercent(IBattleChara member)
    {
        if (member.MaxHp == 0)
            return 1f;

        return (float)member.CurrentHp / member.MaxHp;
    }

    public int CountMembersBelow(IPlayerCharacter player, float threshold)
    {
        var count = 0;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (GetHpPercent(member) < threshold)
                count++;
        }
        return count;
    }

    public int CountMembersInRange(IPlayerCharacter player, float radius)
    {
        var count = 0;
        var radiusSq = radius * radius;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;

            var dx = player.Position.X - member.Position.X;
            var dz = player.Position.Z - member.Position.Z;
            var distSq = dx * dx + dz * dz;

            if (distSq <= radiusSq)
                count++;
        }

        return count + 1; // include self
    }

    /// <summary>Trust allies are valid partners: Closed Position buffs the dancer whoever holds it.</summary>
    public IBattleChara? SelectDancePartner(IPlayerCharacter player, PartnerSelection mode = PartnerSelection.HighestDps)
    {
        return mode switch
        {
            PartnerSelection.MeleePriority => SelectPartnerWithRolePriority(player, preferMelee: true),
            PartnerSelection.RangedPriority => SelectPartnerWithRolePriority(player, preferMelee: false),
            _ => SelectPartnerByRank(player),
        };
    }

    private IBattleChara? SelectPartnerByRank(IPlayerCharacter player)
    {
        IBattleChara? bestPartner = null;
        var bestPriority = int.MaxValue;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;
            if (member.CurrentHp == 0)
                continue;

            var priority = GetJobPriority(TrustPartyRoleHelper.ResolveJobId(member, _partyList));
            if (priority < bestPriority)
            {
                bestPriority = priority;
                bestPartner = member;
            }
        }

        return bestPartner;
    }

    private IBattleChara? SelectPartnerWithRolePriority(IPlayerCharacter player, bool preferMelee)
    {
        IBattleChara? preferred = null;
        var preferredPriority = int.MaxValue;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;
            if (member.CurrentHp == 0)
                continue;

            var jobId = TrustPartyRoleHelper.ResolveJobId(member, _partyList);
            bool inPreferredRole = preferMelee
                ? JobRegistry.IsMeleeDps(jobId)
                : (JobRegistry.IsRangedPhysicalDps(jobId) || JobRegistry.IsCasterDps(jobId));

            if (!inPreferredRole)
                continue;

            var priority = GetJobPriority(jobId);
            if (priority < preferredPriority)
            {
                preferredPriority = priority;
                preferred = member;
            }
        }

        if (preferred != null)
            return preferred;

        // nobody in the preferred role: use the default rank
        return SelectPartnerByRank(player);
    }

    public uint GetDancePartnerId(IPlayerCharacter player, TerpsichoreStatusHelper statusHelper)
    {
        if (!statusHelper.HasClosedPosition(player))
            return 0;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;

            if (statusHelper.HasDancePartnerFrom(member, player.EntityId))
                return member.EntityId;
        }

        return 0;
    }

    public string? GetDancePartnerName(IPlayerCharacter player, TerpsichoreStatusHelper statusHelper)
    {
        var partnerId = GetDancePartnerId(player, statusHelper);
        if (partnerId == 0)
            return null;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == partnerId)
                return member.Name?.TextValue;
        }

        return null;
    }

    /// <summary>
    /// True with no partner, a dead or absent one, or a strictly better candidate; strict so equal ranks
    /// never swap back and forth.
    /// </summary>
    public bool ShouldUpdatePartner(
        IPlayerCharacter player,
        TerpsichoreStatusHelper statusHelper,
        PartnerSelection mode = PartnerSelection.HighestDps)
    {
        var currentPartnerId = GetDancePartnerId(player, statusHelper);

        if (currentPartnerId == 0)
            return true;

        var currentPriority = int.MaxValue;
        var foundCurrent = false;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId != currentPartnerId)
                continue;
            if (member.CurrentHp == 0)
                return true; // partner died
            // A Trust/Duty Support NPC's GameObject can report ClassJob 0, so resolve via the party list.
            currentPriority = GetJobPriority(TrustPartyRoleHelper.ResolveJobId(member, _partyList));
            foundCurrent = true;
            break;
        }
        if (!foundCurrent)
            return true; // partner left the party / no longer in the object table

        var best = SelectDancePartner(player, mode);
        if (best == null || best.EntityId == currentPartnerId)
            return false;

        var bestPriority = GetJobPriority(TrustPartyRoleHelper.ResolveJobId(best, _partyList));
        return ShouldUpgradePartner(currentPriority, bestPriority);
    }

    /// <summary>Lower is better; true only for a strict upgrade.</summary>
    public static bool ShouldUpgradePartner(int currentPriority, int candidatePriority)
        => candidatePriority < currentPriority;

    /// <summary>Rank in the partner list, lower is better; unknown jobs rank last.</summary>
    public static int GetJobPriority(uint jobId)
    {
        for (int i = 0; i < PartnerPriority.Length; i++)
        {
            if (PartnerPriority[i] == jobId)
                return i;
        }

        // Unknown job ranks last but stays selectable: int.MaxValue would never beat the starting best.
        return PartnerPriority.Length;
    }
}
