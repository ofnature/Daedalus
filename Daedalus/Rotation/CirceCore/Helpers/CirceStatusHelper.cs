using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.CirceCore.Helpers;

public sealed class CirceStatusHelper : BaseStatusHelper
{
    #region Core Buffs

    public bool HasDualcast(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.Dualcast);

    public float GetDualcastRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.Dualcast);

    #endregion

    #region Proc Buffs

    public bool HasVerfireReady(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.VerfireReady);

    public float GetVerfireRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.VerfireReady);

    public bool HasVerstoneReady(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.VerstoneReady);

    public float GetVerstoneRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.VerstoneReady);

    #endregion

    #region Damage Buffs

    public bool HasEmbolden(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.Embolden);

    public float GetEmboldenRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.Embolden);

    public bool HasManafication(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.Manafication);

    public float GetManaficationRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.Manafication);

    public bool HasAcceleration(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.Acceleration);

    public float GetAccelerationRemaining(IBattleChara player)
        => GetStatusRemaining(player, RDMActions.StatusIds.Acceleration);

    #endregion

    #region Special Ability Buffs

    public bool HasThornedFlourish(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.ThornedFlourish);

    public bool HasGrandImpactReady(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.GrandImpactReady);

    public bool HasMagickedSwordplay(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.MagickedSwordplay);

    public bool HasPrefulgenceReady(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.PrefulgenceReady);

    #endregion

    #region Defensive Buffs

    public bool HasMagickBarrier(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.MagickBarrier);

    public bool HasSurecast(IBattleChara player)
        => HasStatus(player, RDMActions.StatusIds.Surecast);

    #endregion

    #region Instant Cast Check

    public bool HasAnyInstantCast(IBattleChara player)
        => HasDualcast(player) || HasSwiftcast(player) || HasAcceleration(player);

    #endregion

}
