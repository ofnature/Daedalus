using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.EchidnaCore.Helpers;

public sealed class EchidnaStatusHelper : BaseStatusHelper
{
    #region Primary Buffs

    public bool HasHuntersInstinct(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.HuntersInstinct);
    }

    public float GetHuntersInstinctRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, VPRActions.StatusIds.HuntersInstinct);
    }

    public bool HasSwiftscaled(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.Swiftscaled);
    }

    public float GetSwiftscaledRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, VPRActions.StatusIds.Swiftscaled);
    }

    public bool HasReawakened(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.Reawakened);
    }

    #endregion

    #region Combo Enhancement Buffs

    public bool HasHonedSteel(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.HonedSteel);
    }

    public bool HasHonedReavers(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.HonedReavers);
    }

    public bool HasReadyToReawaken(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.ReadyToReawaken);
    }

    #endregion

    #region Venom Buffs (Positional Tracking)

    public bool HasFlankstungVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.FlankstungVenom);
    }

    public bool HasHindstungVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.HindstungVenom);
    }

    public bool HasFlanksbaneVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.FlanksbaneVenom);
    }

    public bool HasHindsbaneVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.HindsbaneVenom);
    }

    public bool HasGrimskinsVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.GrimskinsVenom);
    }

    public bool HasGrimhuntersVenom(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.GrimhuntersVenom);
    }

    public bool HasAnyVenom(IBattleChara player)
    {
        return HasFlankstungVenom(player) ||
               HasHindstungVenom(player) ||
               HasFlanksbaneVenom(player) ||
               HasHindsbaneVenom(player);
    }

    public bool ShouldUseRear(IBattleChara player)
    {
        return HasFlankstungVenom(player) || HasFlanksbaneVenom(player);
    }

    public bool ShouldUseFlank(IBattleChara player)
    {
        return HasHindstungVenom(player) || HasHindsbaneVenom(player);
    }

    #endregion

    #region oGCD Proc Detection

    public bool HasPoisedForTwinfang(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.PoisedForTwinfang);
    }

    public bool HasPoisedForTwinblood(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.PoisedForTwinblood);
    }

    #endregion

    #region Target Debuff Detection

    /// <summary>Only counts the player's own Noxious Gnash.</summary>
    public bool HasNoxiousGnash(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == VPRActions.StatusIds.NoxiousGnash && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetNoxiousGnashRemaining(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == VPRActions.StatusIds.NoxiousGnash && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, VPRActions.StatusIds.TrueNorth);
    }

    #endregion
}
