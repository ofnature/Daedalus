using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.PrometheusCore.Helpers;

public sealed class PrometheusStatusHelper : BaseStatusHelper
{
    #region Self Buffs

    public bool HasReassemble(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.Reassembled);

    public float GetReassembleRemaining(IBattleChara player)
        => GetStatusRemaining(player, MCHActions.StatusIds.Reassembled);

    public bool HasHypercharged(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.Hypercharged);

    public float GetHyperchargedRemaining(IBattleChara player)
        => GetStatusRemaining(player, MCHActions.StatusIds.Hypercharged);

    public bool HasFullMetalMachinist(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.FullMetalMachinist);

    public bool HasExcavatorReady(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.ExcavatorReady);

    #endregion

    #region Target Debuffs

    public bool HasWildfire(IBattleChara target, uint sourceId)
        => HasStatusFromSource(target, MCHActions.StatusIds.Wildfire, sourceId);

    public float GetWildfireRemaining(IBattleChara target, uint sourceId)
        => GetStatusRemainingFromSource(target, MCHActions.StatusIds.Wildfire, sourceId);

    public bool HasBioblaster(IBattleChara target, uint sourceId)
        => HasStatusFromSource(target, MCHActions.StatusIds.Bioblaster, sourceId);

    public float GetBioblasterRemaining(IBattleChara target, uint sourceId)
        => GetStatusRemainingFromSource(target, MCHActions.StatusIds.Bioblaster, sourceId);

    #endregion

    #region Role Buffs

    public bool HasTactician(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.Tactician);

    public bool HasArmsLength(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.ArmsLength);

    public bool HasPeloton(IBattleChara player)
        => HasStatus(player, MCHActions.StatusIds.Peloton);

    #endregion

}
