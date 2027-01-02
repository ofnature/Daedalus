using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.TerpsichoreCore.Helpers;

public sealed class TerpsichoreStatusHelper : BaseStatusHelper
{
    #region Proc Buffs

    public bool HasSilkenSymmetry(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.SilkenSymmetry) ||
           HasStatus(player, DNCActions.StatusIds.FlourishingSymmetry);

    public bool HasSilkenFlow(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.SilkenFlow) ||
           HasStatus(player, DNCActions.StatusIds.FlourishingFlow);

    public bool HasThreefoldFanDance(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.ThreefoldFanDance);

    public bool HasFourfoldFanDance(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.FourfoldFanDance);

    #endregion

    #region Dance Finisher Buffs

    public bool HasFlourishingFinish(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.FlourishingFinish);

    public bool HasFlourishingStarfall(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.FlourishingStarfall);

    #endregion

    #region Burst Buffs

    public bool HasDevilment(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.Devilment);

    public float GetDevilmentRemaining(IBattleChara player)
        => GetStatusRemaining(player, DNCActions.StatusIds.Devilment);

    public bool HasStandardFinish(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.StandardFinish);

    public bool HasTechnicalFinish(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.TechnicalFinish);

    #endregion

    #region High-Level Procs (Lv.90+)

    public bool HasLastDanceReady(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.LastDanceReady);

    public bool HasFinishingMoveReady(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.FinishingMoveReady);

    public bool HasDanceOfTheDawnReady(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.DanceOfTheDawnReady);

    #endregion

    #region Partner Buffs

    public bool HasClosedPosition(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.ClosedPosition);

    public bool HasDancePartnerFrom(IBattleChara target, uint sourceId)
        => HasStatusFromSource(target, DNCActions.StatusIds.DancePartner, sourceId);

    #endregion

    #region Utility Buffs

    public bool HasShieldSamba(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.ShieldSamba);

    public bool HasImprovisation(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.Improvisation);

    public bool HasArmsLength(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.ArmsLength);

    public bool HasPeloton(IBattleChara player)
        => HasStatus(player, DNCActions.StatusIds.Peloton);

    #endregion

}
