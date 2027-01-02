using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.HephaestusCore.Helpers;

public sealed class HephaestusStatusHelper : BaseStatusHelper
{
    #region Tank Stance

    public bool HasRoyalGuard(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.RoyalGuard);
    }

    #endregion

    #region Continuation Ready States

    public bool HasReadyToRip(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToRip);
    }

    public bool HasReadyToTear(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToTear);
    }

    public bool HasReadyToGouge(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToGouge);
    }

    public bool HasReadyToBlast(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToBlast);
    }

    public bool HasReadyToReign(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToReign);
    }

    public bool HasReadyToBrand(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.ReadyToBrand);
    }

    public bool HasAnyContinuationReady(IBattleChara player)
    {
        return HasReadyToRip(player) ||
               HasReadyToTear(player) ||
               HasReadyToGouge(player) ||
               HasReadyToBlast(player) ||
               HasReadyToBrand(player);
    }

    #endregion

    #region Damage Buffs

    public bool HasNoMercy(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.NoMercy);
    }

    public float GetNoMercyRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, GNBActions.StatusIds.NoMercy);
    }

    #endregion

    #region Defensive Buffs

    public bool HasCamouflage(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.Camouflage);
    }

    public bool HasNebula(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.Nebula) ||
               HasStatus(player, GNBActions.StatusIds.GreatNebula);
    }

    public bool HasSuperbolide(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.Superbolide);
    }

    public bool HasHeartOfCorundum(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.HeartOfStone) ||
               HasStatus(player, GNBActions.StatusIds.HeartOfCorundum);
    }

    public bool HasAurora(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.Aurora);
    }

    public bool HasHeartOfLight(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.HeartOfLight);
    }

    public bool HasRampart(IBattleChara player)
    {
        return HasStatus(player, GNBActions.StatusIds.Rampart);
    }

    public bool HasActiveMitigation(IBattleChara player)
    {
        return HasSuperbolide(player) ||
               HasNebula(player) ||
               HasHeartOfCorundum(player) ||
               HasCamouflage(player) ||
               HasRampart(player) ||
               HasStatus(player, GNBActions.StatusIds.ArmsLength);
    }

    public string GetActiveMitigations(IBattleChara player)
    {
        var active = new System.Collections.Generic.List<string>();

        if (HasSuperbolide(player)) active.Add("Superbolide!");
        if (HasNebula(player)) active.Add("Nebula");
        if (HasHeartOfCorundum(player)) active.Add("Heart");
        if (HasCamouflage(player)) active.Add("Camouflage");
        if (HasRampart(player)) active.Add("Rampart");
        if (HasStatus(player, GNBActions.StatusIds.ArmsLength)) active.Add("Arm's Length");
        if (HasAurora(player)) active.Add("Aurora");

        return FormatActiveList(active);
    }

    #endregion

    #region DoT Debuffs (on targets)

    public bool HasSonicBreakDebuff(IBattleChara target)
    {
        return HasStatus(target, GNBActions.StatusIds.SonicBreak);
    }

    public bool HasBowShockDebuff(IBattleChara target)
    {
        return HasStatus(target, GNBActions.StatusIds.BowShock);
    }

    #endregion
}
