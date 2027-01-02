using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.NyxCore.Helpers;

public sealed class NyxStatusHelper : BaseStatusHelper
{
    #region Tank Stance

    public bool HasGrit(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.Grit);
    }

    #endregion

    #region Darkside and Dark Arts

    /// <summary>Dark Arts: a broken TBN, which makes the next Edge or Flood free.</summary>
    public bool HasDarkArts(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.DarkArts);
    }

    #endregion

    #region Damage Buffs

    public bool HasBloodWeapon(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.BloodWeapon);
    }

    public float GetBloodWeaponRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, DRKActions.StatusIds.BloodWeapon);
    }

    public bool HasDelirium(IBattleChara player)
    {
        // Delirium is status 3836 at Lv96+ (enables the Scarlet Delirium combo) and 1972 below.
        return HasStatus(player, DRKActions.StatusIds.Delirium)
            || HasStatus(player, DRKActions.StatusIds.Delirium96);
    }

    public int GetDeliriumStacks(IBattleChara player)
    {
        var stacks96 = GetStatusStacks(player, DRKActions.StatusIds.Delirium96);
        return stacks96 > 0 ? stacks96 : GetStatusStacks(player, DRKActions.StatusIds.Delirium);
    }

    /// <summary>Scornful Edge, from Torcleaver at Lv96+, enables Disesteem.</summary>
    public bool HasScornfulEdge(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.ScornfulEdge);
    }

    #endregion

    #region Living Shadow

    /// <summary>Always false: Living Shadow puts no status on the player, so the rotation tracks its cooldown.</summary>
    public bool HasLivingShadow(IBattleChara player)
    {
        return false;
    }

    #endregion

    #region Ground DoT

    /// <summary>Salted Earth puts player status 749 on for its 15s; Salt and Darkness needs it.</summary>
    public bool HasSaltedEarth(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.SaltedEarth);
    }

    #endregion

    #region Defensive Buffs

    public bool HasLivingDead(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.LivingDead);
    }

    /// <summary>Walking Dead: the player dies unless healed to full before it ends.</summary>
    public bool HasWalkingDead(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.WalkingDead);
    }

    public bool HasShadowWall(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.ShadowWall) ||
               HasStatus(player, DRKActions.StatusIds.ShadowedVigil);
    }

    public bool HasDarkMind(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.DarkMind);
    }

    public bool HasDarkMissionary(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.DarkMissionary);
    }

    public bool HasTheBlackestNight(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.TheBlackestNight);
    }

    public bool HasOblation(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.Oblation);
    }

    public bool HasRampart(IBattleChara player)
    {
        return HasStatus(player, DRKActions.StatusIds.Rampart);
    }

    public bool HasActiveMitigation(IBattleChara player)
    {
        return HasLivingDead(player) ||
               HasWalkingDead(player) ||
               HasShadowWall(player) ||
               HasDarkMind(player) ||
               HasTheBlackestNight(player) ||
               HasOblation(player) ||
               HasRampart(player) ||
               HasStatus(player, DRKActions.StatusIds.ArmsLength);
    }

    public string GetActiveMitigations(IBattleChara player)
    {
        var active = new System.Collections.Generic.List<string>();

        if (HasLivingDead(player)) active.Add("Living Dead");
        if (HasWalkingDead(player)) active.Add("Walking Dead!");
        if (HasShadowWall(player)) active.Add("Shadow Wall");
        if (HasDarkMind(player)) active.Add("Dark Mind");
        if (HasTheBlackestNight(player)) active.Add("TBN");
        if (HasOblation(player)) active.Add("Oblation");
        if (HasRampart(player)) active.Add("Rampart");
        if (HasStatus(player, DRKActions.StatusIds.ArmsLength)) active.Add("Arm's Length");

        return FormatActiveList(active);
    }

    #endregion
}
