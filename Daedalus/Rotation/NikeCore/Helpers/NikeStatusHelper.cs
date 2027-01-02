using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.NikeCore.Helpers;

public sealed class NikeStatusHelper : BaseStatusHelper
{
    #region Damage Buffs

    public bool HasFugetsu(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.Fugetsu);
    }

    public float GetFugetsuRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, SAMActions.StatusIds.Fugetsu);
    }

    public bool HasFuka(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.Fuka);
    }

    public float GetFukaRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, SAMActions.StatusIds.Fuka);
    }

    #endregion

    #region Special State Buffs

    public bool HasMeikyoShisui(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.MeikyoShisui);
    }

    public int GetMeikyoStacks(IBattleChara player)
    {
        return GetStatusStacks(player, SAMActions.StatusIds.MeikyoShisui);
    }

    public bool HasOgiNamikiriReady(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.OgiNamikiriReady);
    }

    public bool HasKaeshiNamikiriReady(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.KaeshiNamikiriReady);
    }

    public bool HasTsubameGaeshiReady(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.TsubameGaeshiReady);
    }

    public bool HasZanshinReady(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.ZanshinReady);
    }

    #endregion

    #region DoT Tracking

    public bool HasHiganbana(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == SAMActions.StatusIds.Higanbana && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetHiganbanaRemaining(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == SAMActions.StatusIds.Higanbana && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    #endregion

    #region Utility Buffs

    public bool HasEnhancedEnpi(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.EnhancedEnpi);
    }

    public bool HasThirdEye(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.ThirdEye);
    }

    public bool HasTengentsu(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.Tengentsu);
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, SAMActions.StatusIds.TrueNorth);
    }

    #endregion
}
