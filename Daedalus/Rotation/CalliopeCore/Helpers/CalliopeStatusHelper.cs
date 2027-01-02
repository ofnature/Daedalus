using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.CalliopeCore.Helpers;

public sealed class CalliopeStatusHelper : BaseStatusHelper
{
    #region Self Buffs

    /// <summary>Hawk's Eye is the Straight Shot Ready status.</summary>
    public bool HasHawksEye(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.StraightShotReady);

    public bool HasRagingStrikes(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.RagingStrikes);

    public float GetRagingStrikesRemaining(IBattleChara player)
        => GetStatusRemaining(player, BRDActions.StatusIds.RagingStrikes);

    public bool HasBattleVoice(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.BattleVoice);

    public bool HasBarrage(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.Barrage);

    public bool HasRadiantFinale(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.RadiantFinale);

    public bool HasBlastArrowReady(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.BlastArrowReady);

    public bool HasResonantArrowReady(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.ResonantArrowReady);

    public bool HasRadiantEncoreReady(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.RadiantEncoreReady);

    #endregion

    #region Song Buffs

    public bool HasWanderersMinuet(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.WanderersMinuet);

    public bool HasMagesBallad(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.MagesBallad);

    public bool HasArmysPaeon(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.ArmysPaeon);

    #endregion

    #region Target DoTs

    public bool HasCausticBite(IBattleChara target, uint sourceId)
        => HasStatusFromSource(target, BRDActions.StatusIds.CausticBite, sourceId) ||
           HasStatusFromSource(target, BRDActions.StatusIds.VenomousBite, sourceId);

    public float GetCausticBiteRemaining(IBattleChara target, uint sourceId)
    {
        var caustic = GetStatusRemainingFromSource(target, BRDActions.StatusIds.CausticBite, sourceId);
        if (caustic > 0) return caustic;
        return GetStatusRemainingFromSource(target, BRDActions.StatusIds.VenomousBite, sourceId);
    }

    public bool HasStormbite(IBattleChara target, uint sourceId)
        => HasStatusFromSource(target, BRDActions.StatusIds.Stormbite, sourceId) ||
           HasStatusFromSource(target, BRDActions.StatusIds.Windbite, sourceId);

    public float GetStormbiteRemaining(IBattleChara target, uint sourceId)
    {
        var storm = GetStatusRemainingFromSource(target, BRDActions.StatusIds.Stormbite, sourceId);
        if (storm > 0) return storm;
        return GetStatusRemainingFromSource(target, BRDActions.StatusIds.Windbite, sourceId);
    }

    #endregion

    #region Role Buffs

    public bool HasTroubadour(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.Troubadour);

    public bool HasNaturesMinne(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.NaturesMinne);

    public bool HasArmsLength(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.ArmsLength);

    public bool HasPeloton(IBattleChara player)
        => HasStatus(player, BRDActions.StatusIds.Peloton);

    #endregion

}
