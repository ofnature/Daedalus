using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.PersephoneCore.Helpers;

public sealed class PersephoneStatusHelper : BaseStatusHelper
{
    #region Self Buffs

    public bool HasFurtherRuin(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.FurtherRuin);

    public float GetFurtherRuinRemaining(IBattleChara player)
        => GetStatusRemaining(player, SMNActions.StatusIds.FurtherRuin);

    public bool HasSearingLight(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.SearingLight);

    public float GetSearingLightRemaining(IBattleChara player)
        => GetStatusRemaining(player, SMNActions.StatusIds.SearingLight);

    public bool HasRadiantAegis(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.RadiantAegis);

    public bool HasSurecast(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.Surecast);

    #endregion

    #region Primal Favor Buffs

    public bool HasIfritsFavor(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.IfritsFavor);

    public bool HasCrimsonStrikeReady(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.CrimsonStrikeReady);

    public bool HasTitansFavor(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.TitansFavor);

    public bool HasGarudasFavor(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.GarudasFavor);

    public bool HasRubysGlimmer(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.RubysGlimmer);

    #endregion

    #region Demi-Summon Detection

    /// <summary>Everlasting Flight, the Phoenix regen.</summary>
    public bool HasEverlastingFlight(IBattleChara player)
        => HasStatus(player, SMNActions.StatusIds.EverlastingFlight);

    #endregion

}
