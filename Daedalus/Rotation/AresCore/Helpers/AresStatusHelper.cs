using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.AresCore.Helpers;

public sealed class AresStatusHelper : BaseStatusHelper
{
    #region Tank Stance

    public bool HasDefiance(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Defiance);
    }

    #endregion

    #region Damage Buffs

    public bool HasSurgingTempest(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.SurgingTempest);
    }

    public float GetSurgingTempestRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, WARActions.StatusIds.SurgingTempest);
    }

    public bool HasInnerRelease(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.InnerRelease);
    }

    public int GetInnerReleaseStacks(IBattleChara player)
    {
        return GetStatusStacks(player, WARActions.StatusIds.InnerRelease);
    }

    /// <summary>Berserk, which Inner Release replaces at 70.</summary>
    public bool HasBerserk(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Berserk);
    }

    public bool HasNascentChaos(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.NascentChaos);
    }

    public bool HasPrimalRendReady(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.PrimalRendReady);
    }

    public bool HasPrimalRuinationReady(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.PrimalRuinationReady);
    }

    public bool HasWrathful(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Wrathful);
    }

    #endregion

    #region Defensive Buffs

    public bool HasHolmgang(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Holmgang);
    }

    public bool HasVengeance(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Vengeance) ||
               HasStatus(player, WARActions.StatusIds.Damnation);
    }

    public bool HasBloodwhetting(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.RawIntuition) ||
               HasStatus(player, WARActions.StatusIds.Bloodwhetting);
    }

    public bool HasThrillOfBattle(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.ThrillOfBattle);
    }

    public bool HasRampart(IBattleChara player)
    {
        return HasStatus(player, WARActions.StatusIds.Rampart);
    }

    public bool HasActiveMitigation(IBattleChara player)
    {
        return HasHolmgang(player) ||
               HasVengeance(player) ||
               HasBloodwhetting(player) ||
               HasThrillOfBattle(player) ||
               HasRampart(player) ||
               HasStatus(player, WARActions.StatusIds.ArmsLength);
    }

    public string GetActiveMitigations(IBattleChara player)
    {
        var active = new System.Collections.Generic.List<string>();

        if (HasHolmgang(player)) active.Add("Holmgang");
        if (HasVengeance(player)) active.Add("Vengeance");
        if (HasBloodwhetting(player)) active.Add("Bloodwhetting");
        if (HasThrillOfBattle(player)) active.Add("Thrill");
        if (HasRampart(player)) active.Add("Rampart");
        if (HasStatus(player, WARActions.StatusIds.ArmsLength)) active.Add("Arm's Length");

        return FormatActiveList(active);
    }

    #endregion
}
