using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.AsclepiusCore.Helpers;

/// <summary>Sage status checks.</summary>
public sealed class AsclepiusStatusHelper : BaseStatusHelper
{
    private const ushort IronWillStatusId = 79;
    private const ushort DefianceStatusId = 91;
    private const ushort GritStatusId = 743;
    private const ushort RoyalGuardStatusId = 1833;

    public static class RoleStatusIds
    {
        public const uint Raise = 148;
    }

    #region Role Actions

    public static bool HasSurecast(IPlayerCharacter player) =>
        HasStatus(player, SharedStatusIds.Surecast);

    #endregion

    #region Eukrasia System

    public static bool HasEukrasia(IPlayerCharacter player) =>
        HasStatus(player, SGEActions.EukrasiaStatusId);

    public static bool HasZoe(IPlayerCharacter player) =>
        HasStatus(player, SGEActions.ZoeStatusId);

    public static float GetZoeRemaining(IPlayerCharacter player)
    {
        if (HasStatus(player, SGEActions.ZoeStatusId, out float remaining))
            return remaining;
        return 0f;
    }

    #endregion

    #region Kardia / Kardion System

    /// <summary>The Kardia self-buff; a weaker signal than Kardion on the target.</summary>
    public static bool HasKardia(IPlayerCharacter player) =>
        TryReadStatusFromList(player, SGEActions.KardiaStatusId);

    /// <summary>Kardion from any Sage, on any status-scan candidate for the target.</summary>
    public static bool HasKardion(
        IBattleChara target,
        IObjectTable? objectTable = null,
        IPartyList? partyList = null) =>
        TryScanKardion(target, sage: null, objectTable, partyList, requireFromSage: false, out _);

    public static bool HasKardionFrom(
        IBattleChara target,
        IPlayerCharacter sage,
        IObjectTable? objectTable = null,
        IPartyList? partyList = null) =>
        TryScanKardion(target, sage, objectTable, partyList, requireFromSage: true, out _);

    public static bool HasKardionFrom(IBattleChara target, uint sageEntityId) =>
        HasStatusFromSource(target, SGEActions.KardionStatusId, sageEntityId);

    /// <summary>
    /// Another Sage is in the party, so every Kardion read must check the source: a co-Sage's Kardion on the tank is
    /// theirs, and the tank should carry both.
    /// </summary>
    public static bool HasCoSage(IPlayerCharacter player, IPartyList partyList)
    {
        if (partyList.Length == 0)
            return false;
        foreach (var member in partyList)
        {
            if (member?.GameObject is not IBattleChara chara || chara.EntityId == player.EntityId)
                continue;
            if (TrustPartyRoleHelper.ResolveJobId(chara, partyList) == JobRegistry.Sage)
                return true;
        }
        return false;
    }

    /// <summary>
    /// True when the tank bears Kardion. When <paramref name="knownBearerId"/> names another ally, only a direct status
    /// read counts. With a co-Sage only our own Kardion counts, and inference is off.
    /// </summary>
    public static bool TankHasKardion(
        IPlayerCharacter player,
        IBattleChara? tank,
        IObjectTable objectTable,
        IPartyList partyList,
        ulong knownBearerId = 0)
    {
        if (tank == null || tank.EntityId == player.EntityId)
            return false;

        var requireFromSage = HasCoSage(player, partyList);
        if (TryScanKardion(tank, player, objectTable, partyList, requireFromSage, out _))
            return true;

        if (knownBearerId != 0)
            return knownBearerId == tank.GameObjectId;

        if (requireFromSage)
            return false;

        return InferKardionOnTank(player, tank, objectTable, partyList);
    }

    /// <summary>
    /// Resolves the ally bearing Kardion, party list first so it matches the party UI. Direct status reads win; the
    /// "assume the tank" inference is skipped when <paramref name="knownBearerId"/> names another ally.
    /// </summary>
    public static bool TryFindKardionBearer(
        IPlayerCharacter player,
        IObjectTable objectTable,
        IPartyList partyList,
        IEnumerable<IBattleChara> allies,
        IBattleChara? preferredAlly,
        out ulong bearerGameObjectId,
        ulong knownBearerId = 0)
    {
        bearerGameObjectId = 0;

        // With a co-Sage, resolve the bearer of our own Kardion only.
        var requireFromSage = HasCoSage(player, partyList);

        if (partyList.Length > 0)
        {
            foreach (var member in partyList)
            {
                if (member?.GameObject is not IBattleChara chara || chara.EntityId == player.EntityId)
                    continue;

                if (TryScanKardion(chara, player, objectTable, partyList, requireFromSage, out _))
                {
                    bearerGameObjectId = chara.GameObjectId;
                    return true;
                }
            }
        }

        if (preferredAlly != null
            && preferredAlly.EntityId != player.EntityId
            && TryScanKardion(preferredAlly, player, objectTable, partyList, requireFromSage, out _))
        {
            bearerGameObjectId = preferredAlly.GameObjectId;
            return true;
        }

        foreach (var ally in allies)
        {
            if (ally.EntityId == player.EntityId)
                continue;

            if (TryScanKardion(ally, player, objectTable, partyList, requireFromSage, out _))
            {
                bearerGameObjectId = ally.GameObjectId;
                return true;
            }
        }

        if (preferredAlly != null
            && !requireFromSage
            && (knownBearerId == 0 || knownBearerId == preferredAlly.GameObjectId)
            && InferKardionOnTank(player, preferredAlly, objectTable, partyList))
        {
            bearerGameObjectId = preferredAlly.GameObjectId;
            return true;
        }

        if (HasKardia(player) && !requireFromSage)
        {
            foreach (var ally in allies)
            {
                if (ally.EntityId == player.EntityId)
                    continue;

                if (knownBearerId != 0 && knownBearerId != ally.GameObjectId)
                    continue;

                if (!JobRegistry.IsTank(TrustPartyRoleHelper.ResolveJobId(ally, partyList)))
                    continue;

                if (!InferKardionOnTank(player, ally, objectTable, partyList))
                    continue;

                bearerGameObjectId = ally.GameObjectId;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// With Kardia up but no Kardion visible on any status list (common on Trust allies), assume it is on the tank when
    /// no other ally shows it.
    /// </summary>
    public static bool InferKardionOnTank(
        IPlayerCharacter player,
        IBattleChara tank,
        IObjectTable objectTable,
        IPartyList partyList)
    {
        var anotherAllyBearsKardion = false;
        if (partyList.Length > 0)
        {
            foreach (var member in partyList)
            {
                if (member?.GameObject is not IBattleChara chara || chara.EntityId == player.EntityId)
                    continue;

                if (chara.EntityId == tank.EntityId)
                    continue;

                if (TryDetectKardionOn(chara, player, objectTable, partyList, out _))
                {
                    anotherAllyBearsKardion = true;
                    break;
                }
            }
        }

        return CanInferKardionOnTank(
            HasKardia(player),
            HasCoSage(player, partyList),
            tankStatusesReadable: tank.StatusList != null,
            anotherAllyBearsKardion);
    }

    /// <summary>
    /// The inference rule, only for a tank whose statuses cannot be read. A readable list was already scanned, and
    /// guessing there lets <c>PrimeTankKardionLatch</c> confirm a missing Kardion and suppress the recast for good. With
    /// a co-Sage the rule cannot tell whose Kardion it is.
    /// </summary>
    public static bool CanInferKardionOnTank(
        bool playerHasKardia,
        bool coSagePresent,
        bool tankStatusesReadable,
        bool anotherAllyBearsKardion)
    {
        if (!playerHasKardia)
            return false;
        if (coSagePresent)
            return false;
        if (tankStatusesReadable)
            return false;

        return !anotherAllyBearsKardion;
    }

    /// <summary>The ally carrying Kardion, or 0.</summary>
    public static ulong FindKardionTargetId(
        IPlayerCharacter player,
        IObjectTable objectTable,
        IPartyList partyList,
        IEnumerable<IBattleChara> allies,
        IBattleChara? preferredAlly = null,
        ulong knownBearerId = 0) =>
        TryFindKardionBearer(player, objectTable, partyList, allies, preferredAlly, out var id, knownBearerId) ? id : 0;

    private static bool TryScanKardion(
        IBattleChara ally,
        IPlayerCharacter? sage,
        IObjectTable? objectTable,
        IPartyList? partyList,
        bool requireFromSage,
        out bool fromSage)
    {
        fromSage = false;

        foreach (var candidate in EnumerateStatusScanTargets(ally, objectTable, partyList))
        {
            if (!TryReadKardionFromStatusList(candidate, sage, requireFromSage, out fromSage))
                continue;

            return true;
        }

        return false;
    }

    private static bool TryDetectKardionOn(
        IBattleChara ally,
        IPlayerCharacter? sage,
        IObjectTable objectTable,
        IPartyList partyList,
        out bool fromSage) =>
        TryScanKardion(ally, sage, objectTable, partyList, requireFromSage: false, out fromSage);

    private static bool TryReadKardionFromStatusList(
        IBattleChara candidate,
        IPlayerCharacter? sage,
        bool requireFromSage,
        out bool fromSage)
    {
        fromSage = false;

        try
        {
            var statusList = candidate.StatusList;
            if (statusList == null)
                return false;

            for (var i = 0; i < statusList.Length; i++)
            {
                var status = statusList[i];
                if (status == null || !IsKardionStatusId(status.StatusId))
                    continue;

                fromSage = sage != null && IsKardionFromSage(status.SourceId, sage);
                if (requireFromSage && !fromSage)
                    continue;

                return true;
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    private static bool IsKardionStatusId(uint statusId) =>
        statusId == SGEActions.KardionStatusId;

    private static IEnumerable<IBattleChara> EnumerateStatusScanTargets(
        IBattleChara ally,
        IObjectTable? objectTable,
        IPartyList? partyList)
    {
        if (partyList != null && partyList.Length > 0)
        {
            foreach (var member in partyList)
            {
                if (member?.GameObject is not IBattleChara fromParty)
                    continue;

                if (fromParty.EntityId == ally.EntityId || fromParty.GameObjectId == ally.GameObjectId)
                    yield return fromParty;
            }
        }

        yield return ally;

        if (objectTable == null)
            yield break;

        if (objectTable.SearchByEntityId(ally.EntityId) is IBattleChara byEntity
            && byEntity.EntityId == ally.EntityId
            && !ReferenceEquals(byEntity, ally))
        {
            yield return byEntity;
        }

        if (objectTable.SearchById(ally.GameObjectId) is IBattleChara byId
            && byId.EntityId == ally.EntityId
            && !ReferenceEquals(byId, ally))
        {
            yield return byId;
        }
    }

    private static bool IsKardionFromSage(uint sourceId, IPlayerCharacter sage)
    {
        var gameObjectId = sage.GameObjectId;
        return sourceId == (uint)gameObjectId
            || sourceId == unchecked((uint)(gameObjectId & 0xFFFFFFFF))
            || sourceId == sage.EntityId;
    }

    private static bool TryReadStatusFromList(IBattleChara character, ushort statusId)
    {
        try
        {
            var statusList = character.StatusList;
            if (statusList == null)
                return false;

            for (var i = 0; i < statusList.Length; i++)
            {
                var status = statusList[i];
                if (status != null && status.StatusId == statusId)
                    return true;
            }
        }
        catch
        {
            return false;
        }

        return false;
    }

    public static bool HasSoteria(IPlayerCharacter player) =>
        HasStatus(player, SGEActions.SoteriaStatusId);

    public static int GetSoteriaStacks(IPlayerCharacter player) =>
        GetStatusStacks(player, SGEActions.SoteriaStatusId);

    public static bool HasPhilosophia(IPlayerCharacter player) =>
        HasStatus(player, SGEActions.PhilosophiaStatusId);

    #endregion

    #region Shields

    public static bool HasEukrasianDiagnosisShield(IBattleChara target) =>
        HasStatus(target, SGEActions.EukrasianDiagnosisStatusId);

    public static bool HasEukrasianPrognosisShield(IBattleChara target) =>
        HasStatus(target, SGEActions.EukrasianPrognosisStatusId);

    public static bool HasAnyEukrasianShield(IBattleChara target) =>
        HasEukrasianDiagnosisShield(target) || HasEukrasianPrognosisShield(target);

    public static bool HasHaima(IBattleChara target) =>
        HasStatus(target, SGEActions.HaimaStatusId);

    public static int GetHaimaStacks(IBattleChara target) =>
        GetStatusStacks(target, SGEActions.HaimaStatusId);

    public static bool HasPanhaima(IBattleChara target) =>
        HasStatus(target, SGEActions.PanhaimaStatusId);

    public static int GetPanhaimaStacks(IBattleChara target) =>
        GetStatusStacks(target, SGEActions.PanhaimaStatusId);

    #endregion

    #region HoTs and Buffs

    public static bool HasPhysisII(IBattleChara target) =>
        HasStatus(target, SGEActions.PhysisIIStatusId);

    public static bool HasKerachole(IBattleChara target) =>
        HasStatus(target, SGEActions.KeracholeStatusId);

    /// <summary>Taurochole's mitigation does not stack with Kerachole's; this reads the Kerachole status.</summary>
    public static bool HasTaurochole(IBattleChara target) =>
        HasStatus(target, SGEActions.KeracholeStatusId);

    public static bool HasHolos(IBattleChara target) =>
        HasStatus(target, SGEActions.HolosStatusId);

    public static bool HasKrasis(IBattleChara target) =>
        HasStatus(target, SGEActions.KrasisStatusId);

    /// <summary>Heal-threshold reduction at full HoT coverage, as a fraction of HP.</summary>
    private const float HotThresholdReduction = 0.15f;

    /// <summary>Seconds of HoT left that count as full coverage.</summary>
    private const float HotFullDuration = 15f;

    /// <summary>0..1 coverage from the longest Kerachole or Physis II left on the target.</summary>
    public static float GetHotCoverageRatio(IBattleChara target)
    {
        var best = 0f;

        if (HasStatus(target, SGEActions.KeracholeStatusId, out var kerachole))
            best = System.Math.Max(best, kerachole);
        if (HasStatus(target, SGEActions.PhysisIIStatusId, out var physis))
            best = System.Math.Max(best, physis);

        if (best <= 0f)
            return 0f;

        return System.Math.Min(1f, best / HotFullDuration);
    }

    /// <summary>Lowers a heal threshold by up to <see cref="HotThresholdReduction"/>, in proportion to HoT coverage.</summary>
    public static float ApplyHotAwareness(float threshold, IBattleChara target)
    {
        var ratio = GetHotCoverageRatio(target);
        if (ratio <= 0f)
            return threshold;

        var floor = System.Math.Max(0f, threshold - HotThresholdReduction);
        return threshold + ((floor - threshold) * ratio);
    }

    #endregion

    #region DoT

    public static bool HasEukrasianDosisDoT(IBattleChara target) =>
        HasEukrasianDosisDoT(target, out _);

    /// <summary>The longest Eukrasian Dosis left on the target, any rank and any source.</summary>
    public static float GetEukrasianDosisRemaining(IBattleChara target)
    {
        var best = 0f;
        if (target.StatusList == null)
            return best;

        foreach (var status in target.StatusList)
        {
            if ((status.StatusId is SGEActions.EukrasianDosisStatusId
                    or SGEActions.EukrasianDosisIIStatusId
                    or SGEActions.EukrasianDosisIIIStatusId)
                && status.RemainingTime > best)
            {
                best = status.RemainingTime;
            }
        }

        return best;
    }

    public static bool HasEukrasianDosisDoT(IBattleChara target, out float remainingTime)
    {
        remainingTime = GetEukrasianDosisRemaining(target);
        return remainingTime > 0f;
    }

    public static bool HasEukrasianDosis(IBattleChara target, out float remainingTime) =>
        HasEukrasianDosisDoT(target, out remainingTime);

    #endregion

    #region Utility

    /// <summary>Tank stance on the target, used to find a Trust NPC tank.</summary>
    public bool HasTankStance(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        if (battleChara.StatusList == null)
            return false;

        foreach (var status in battleChara.StatusList)
        {
            if (status.StatusId is IronWillStatusId or
                DefianceStatusId or
                GritStatusId or
                RoyalGuardStatusId)
            {
                return true;
            }
        }

        return false;
    }

    public static uint GetDosisForLevel(byte playerLevel, IActionService? actionService = null) =>
        SGEActions.GetDamageGcdForLevel(playerLevel, actionService).ActionId;

    public static uint GetEukrasianDosisForLevel(byte playerLevel, IActionService? actionService = null) =>
        SGEActions.GetDotForLevel(playerLevel, actionService).ActionId;

    /// <summary>0 below level 26.</summary>
    public static uint GetPhlegmaForLevel(byte playerLevel, IActionService? actionService = null) =>
        SGEActions.GetPhlegmaForLevel(playerLevel, actionService)?.ActionId ?? 0;

    /// <summary>0 below level 66.</summary>
    public static uint GetToxikonForLevel(byte playerLevel, IActionService? actionService = null) =>
        SGEActions.GetToxikonForLevel(playerLevel, actionService)?.ActionId ?? 0;

    /// <summary>0 below level 46.</summary>
    public static uint GetDyskrasiaForLevel(byte playerLevel, IActionService? actionService = null) =>
        SGEActions.GetAoEDamageGcdForLevel(playerLevel, actionService)?.ActionId ?? 0;

    #endregion
}
