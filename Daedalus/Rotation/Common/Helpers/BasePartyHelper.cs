using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Rotation.Common.Helpers;

public abstract class BasePartyHelper
{
    protected readonly IObjectTable ObjectTable;
    protected readonly IPartyList PartyList;

    // ClassJob ids: PLD, WAR, DRK, GNB, GLA, MRD.
    protected static readonly HashSet<uint> TankJobIds = new() { 19, 21, 32, 37, 1, 3 };

    // WHM, SCH, AST, SGE, CNJ.
    protected static readonly HashSet<uint> HealerJobIds = new() { 24, 28, 33, 40, 6 };

    // MNK, DRG, NIN, SAM, RPR, VPR, PGL, LNC, ROG.
    protected static readonly HashSet<uint> MeleeDpsJobIds = new() { 20, 22, 30, 34, 39, 41, 2, 4, 29 };

    // BRD, MCH, DNC, ARC.
    protected static readonly HashSet<uint> RangedPhysicalDpsJobIds = new() { 23, 31, 38, 5 };

    // BLM, SMN, RDM, PCT, THM, ACN.
    protected static readonly HashSet<uint> CasterDpsJobIds = new() { 25, 27, 35, 42, 7, 26 };

    protected readonly HashSet<uint> CachedPartyEntityIds = new(8);
    protected int LastPartyCount = -1;
    protected uint LastPlayerEntityId;

    protected const int MaxPartySize = 8;

    protected BasePartyHelper(IObjectTable objectTable, IPartyList partyList)
    {
        ObjectTable = objectTable;
        PartyList = partyList;
    }

    #region Core Party Iteration

    public virtual IEnumerable<IBattleChara> GetAllPartyMembers(IPlayerCharacter player, bool includeDead = false)
    {
        yield return player;

        if (PartyList.Length > 0)
        {
            if (IsPartyCacheStale(player))
                RebuildPartyCache(player);

            foreach (var obj in ObjectTable)
            {
                if (obj is IBattleChara chara && CachedPartyEntityIds.Contains(obj.EntityId))
                {
                    if (includeDead || !chara.IsDead)
                        yield return chara;
                }
            }
        }
        else
        {
            // PartyList is empty in Trust content. IsValidTrustNpc only accepts BattleNpc, so it skips the player.
            foreach (var obj in ObjectTable)
            {
                if (IsValidTrustNpc(obj, out var npc, includeDead))
                    yield return npc!;
            }
        }
    }

    public IEnumerable<IBattleChara> GetPartyMembers(IPlayerCharacter player)
    {
        return GetAllPartyMembers(player, includeDead: false);
    }

    // Compares ids, not only the count: a member still loading reports 0 or 0xE0000000, and a count-only
    // check would keep that id after the member loads.
    private bool IsPartyCacheStale(IPlayerCharacter player)
    {
        if (PartyList.Length != LastPartyCount || player.EntityId != LastPlayerEntityId)
            return true;

        var expectedCount = 0;
        foreach (var partyMember in PartyList)
        {
            var entityId = partyMember.EntityId;
            if (!IsValidPartyEntityId(entityId) || entityId == player.EntityId)
                continue;

            expectedCount++;
            if (!CachedPartyEntityIds.Contains(entityId))
                return true;
        }

        return expectedCount != CachedPartyEntityIds.Count;
    }

    private void RebuildPartyCache(IPlayerCharacter player)
    {
        CachedPartyEntityIds.Clear();
        foreach (var partyMember in PartyList)
        {
            var entityId = partyMember.EntityId;
            if (IsValidPartyEntityId(entityId) && entityId != player.EntityId)
                CachedPartyEntityIds.Add(entityId);
        }

        LastPartyCount = PartyList.Length;
        LastPlayerEntityId = player.EntityId;
    }

    private static bool IsValidPartyEntityId(uint entityId) =>
        entityId != 0 && entityId != FFXIVConstants.InvalidTargetId;

    #endregion

    #region Trust NPC Detection

    public static bool IsValidTrustNpc(IGameObject obj, out IBattleNpc? npc, bool includeDead = false)
    {
        npc = null;
        if (obj.ObjectKind != ObjectKind.BattleNpc)
            return false;
        if (obj is not IBattleNpc battleNpc)
            return false;
        if (!includeDead && battleNpc.CurrentHp == 0)
            return false;
        if (battleNpc.MaxHp == 0)
            return false;
        // No StatusFlags gate: flag 128 is IsCasting, and Hostile is set on trust NPCs while they fight.
        // SubKind 9 (NpcPartyMember) is the reliable test; enemies never have it.
        if (battleNpc.SubKind != FFXIVConstants.TrustNpcSubKind)
            return false;

        npc = battleNpc;
        return true;
    }

    /// <summary>Includes the player, and Trust NPCs when PartyList is empty.</summary>
    public int GetPartySize(IPlayerCharacter player, bool includeDead = true)
    {
        var count = 0;
        foreach (var _ in GetAllPartyMembers(player, includeDead))
            count++;
        return count;
    }

    #endregion

    #region Role Detection

    public static bool IsTankRole(IBattleChara chara)
    {
        return TankJobIds.Contains(chara.ClassJob.RowId);
    }

    public static bool IsHealerRole(IBattleChara chara)
    {
        return HealerJobIds.Contains(chara.ClassJob.RowId);
    }

    public static bool IsMeleeDps(IBattleChara chara)
    {
        return MeleeDpsJobIds.Contains(chara.ClassJob.RowId);
    }

    public static bool IsRangedPhysicalDps(IBattleChara chara)
    {
        return RangedPhysicalDpsJobIds.Contains(chara.ClassJob.RowId);
    }

    public static bool IsCasterDps(IBattleChara chara)
    {
        return CasterDpsJobIds.Contains(chara.ClassJob.RowId);
    }

    public static bool IsDpsRole(IBattleChara chara)
    {
        return IsMeleeDps(chara) || IsRangedPhysicalDps(chara) || IsCasterDps(chara);
    }

    #endregion

    #region Tank Finding

    public virtual IBattleChara? FindTankInParty(IPlayerCharacter player)
    {
        return TrustPartyRoleHelper.FindTankInParty(
            player,
            GetAllPartyMembers(player),
            ObjectTable,
            PartyList);
    }

    #endregion

    #region Basic HP Operations

    public static float GetRawHpPercent(IBattleChara character)
    {
        if (character.MaxHp == 0) return 1f;
        return (float)character.CurrentHp / character.MaxHp;
    }

    #endregion
}
