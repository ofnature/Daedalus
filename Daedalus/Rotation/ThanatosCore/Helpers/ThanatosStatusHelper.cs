using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.ThanatosCore.Helpers;

public sealed class ThanatosStatusHelper : BaseStatusHelper
{
    #region Soul Reaver Detection

    public bool HasSoulReaver(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.SoulReaver);
    }

    public int GetSoulReaverStacks(IBattleChara player)
    {
        return GetStatusStacks(player, RPRActions.StatusIds.SoulReaver);
    }

    public bool HasExecutioner(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.Executioner);
    }

    public int GetExecutionerStacks(IBattleChara player)
    {
        return GetStatusStacks(player, RPRActions.StatusIds.Executioner);
    }

    #endregion

    #region Enhanced Buff Detection

    public bool HasEnhancedGibbet(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.EnhancedGibbet);
    }

    public bool HasEnhancedGallows(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.EnhancedGallows);
    }

    public bool HasEnhancedVoidReaping(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.EnhancedVoidReaping);
    }

    public bool HasEnhancedCrossReaping(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.EnhancedCrossReaping);
    }

    #endregion

    #region Enshroud Detection

    public bool HasEnshrouded(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.Enshrouded);
    }

    public float GetEnshroudedRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, RPRActions.StatusIds.Enshrouded);
    }

    #endregion

    #region Party Buff Detection

    public bool HasArcaneCircle(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.ArcaneCircle);
    }

    public float GetArcaneCircleRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, RPRActions.StatusIds.ArcaneCircle);
    }

    public bool HasBloodsownCircle(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.BloodsownCircle);
    }

    public int GetImmortalSacrificeStacks(IBattleChara player)
    {
        return GetStatusStacks(player, RPRActions.StatusIds.ImmortalSacrifice);
    }

    public bool HasImmortalSacrifice(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.ImmortalSacrifice);
    }

    #endregion

    #region Proc Detection

    public bool HasSoulsow(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.Soulsow);
    }

    public bool HasPerfectioParata(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.PerfectioParata);
    }

    public bool HasOblatio(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.Oblatio);
    }

    public bool HasIdealHost(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.IdealHost);
    }

    public bool HasEnhancedHarpe(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.EnhancedHarpe);
    }

    #endregion

    #region Target Debuff Detection

    public bool HasDeathsDesign(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == RPRActions.StatusIds.DeathsDesign && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetDeathsDesignRemaining(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == RPRActions.StatusIds.DeathsDesign && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, RPRActions.StatusIds.TrueNorth);
    }

    #endregion
}
