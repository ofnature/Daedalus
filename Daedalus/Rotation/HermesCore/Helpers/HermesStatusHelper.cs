using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.HermesCore.Helpers;

public sealed class HermesStatusHelper : BaseStatusHelper
{
    #region Ninjutsu Buffs

    public bool HasSuiton(IBattleChara player)
    {
        return HasShadowWalker(player);
    }

    /// <summary>Shadow Walker is the Dawntrail Suiton buff; the legacy Suiton status (507) also counts.</summary>
    public bool HasShadowWalker(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.ShadowWalker)
               || HasStatus(player, NINActions.StatusIds.Suiton);
    }

    public float GetSuitonRemaining(IBattleChara player)
    {
        if (HasStatus(player, NINActions.StatusIds.ShadowWalker, out var remaining))
            return remaining;

        return GetStatusRemaining(player, NINActions.StatusIds.Suiton);
    }

    public bool HasKassatsu(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.Kassatsu);
    }

    public bool HasTenChiJin(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.TenChiJin);
    }

    public int GetTenChiJinStacks(IBattleChara player)
    {
        return GetStatusStacks(player, NINActions.StatusIds.TenChiJin);
    }

    public bool IsMudraActive(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.Mudra);
    }

    #endregion

    #region Combat Buffs

    public bool HasBunshin(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.Bunshin);
    }

    public int GetBunshinStacks(IBattleChara player)
    {
        return GetStatusStacks(player, NINActions.StatusIds.Bunshin);
    }

    public bool HasPhantomKamaitachiReady(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.PhantomKamaitachiReady);
    }

    public bool HasRaijuReady(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.RaijuReady);
    }

    public int GetRaijuStacks(IBattleChara player)
    {
        return GetStatusStacks(player, NINActions.StatusIds.RaijuReady);
    }

    public bool HasMeisui(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.Meisui);
    }

    public bool HasTenriJindoReady(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.TenriJindoReady);
    }

    #endregion

    #region Debuff Tracking

    public bool HasKunaisBane(IBattleChara target, uint playerId)
    {
        if (target.StatusList == null)
            return false;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == NINActions.StatusIds.KunaisBane && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetKunaisBaneRemaining(IBattleChara target, uint playerId)
    {
        if (target.StatusList == null)
            return 0f;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == NINActions.StatusIds.KunaisBane && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    public bool HasDokumori(IBattleChara target, uint playerId)
    {
        if (target.StatusList == null)
            return false;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == NINActions.StatusIds.Dokumori && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetDokumoriRemaining(IBattleChara target, uint playerId)
    {
        if (target.StatusList == null)
            return 0f;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == NINActions.StatusIds.Dokumori && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    public bool HasVulnerabilityUp(IBattleChara target, uint playerId)
    {
        if (target.StatusList == null)
            return false;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == NINActions.StatusIds.VulnerabilityUp && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.TrueNorth);
    }

    #endregion

    #region Defensive Buffs

    public bool HasShadeShift(IBattleChara player)
    {
        return HasStatus(player, NINActions.StatusIds.ShadeShift);
    }

    #endregion

    #region Kazematoi (Aeolian Edge buff)

    /// <summary>Kazematoi is gauge-only, not a status; read IHermesContext.Kazematoi.</summary>
    public bool HasKazematoi(IBattleChara player) => false;

    public int GetKazematoiStacks(IBattleChara player) => 0;

    #endregion
}
