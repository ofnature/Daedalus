using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.ZeusCore.Helpers;

public sealed class ZeusStatusHelper : BaseStatusHelper
{
    #region Damage Buffs

    public bool HasPowerSurge(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.PowerSurge);
    }

    public float GetPowerSurgeRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, DRGActions.StatusIds.PowerSurge);
    }

    public bool HasLanceCharge(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.LanceCharge);
    }

    public float GetLanceChargeRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, DRGActions.StatusIds.LanceCharge);
    }

    public bool HasLifeSurge(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.LifeSurge);
    }

    public bool HasBattleLitany(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.BattleLitany);
    }

    public float GetBattleLitanyRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, DRGActions.StatusIds.BattleLitany);
    }

    public bool HasRightEye(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.RightEye);
    }

    #endregion

    #region Proc Detection

    public bool HasDiveReady(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.DiveReady);
    }

    public bool HasFangAndClawBared(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.FangAndClawBared);
    }

    public bool HasWheelInMotion(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.WheelInMotion);
    }

    public bool HasDraconianFire(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.DraconianFire);
    }

    public bool HasNastrondReady(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.NastrondReady);
    }

    /// <summary>Granted by Dragonfire Dive; enables Rise of the Dragon.</summary>
    public bool HasDragonsFlight(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.DragonsFlight);
    }

    public bool HasStarcrossReady(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.StarcrossReady);
    }

    #endregion

    #region DoT Tracking

    /// <summary>Chaos Thrust or Chaotic Spring from the player on the target.</summary>
    public bool HasDot(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if ((status.StatusId == DRGActions.StatusIds.ChaosThrust ||
                 status.StatusId == DRGActions.StatusIds.ChaoticSpring) &&
                status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetDotRemaining(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if ((status.StatusId == DRGActions.StatusIds.ChaosThrust ||
                 status.StatusId == DRGActions.StatusIds.ChaoticSpring) &&
                status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, DRGActions.StatusIds.TrueNorth);
    }

    #endregion
}
