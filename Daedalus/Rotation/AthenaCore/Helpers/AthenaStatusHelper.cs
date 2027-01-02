using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.AthenaCore.Helpers;

public sealed class AthenaStatusHelper : BaseStatusHelper
{
    #region Buff Checks

    public bool HasRecitation(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.RecitationStatusId);
    }

    public bool HasEmergencyTactics(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.EmergencyTacticsStatusId);
    }

    public bool HasDissipation(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.DissipationStatusId);
    }

    public bool HasSeraphism(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.SeraphismStatusId);
    }

    public bool HasImpactImminent(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.ImpactImminentStatusId);
    }

    public bool HasProtraction(IPlayerCharacter player)
    {
        return HasStatus(player, SCHActions.ProtractionStatusId);
    }

    #endregion

    #region Target Shield Checks

    public bool HasGalvanize(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, SCHActions.GalvanizeStatusId);
    }

    public bool HasCatalyze(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, SCHActions.CatalyzeStatusId);
    }

    public bool HasExcogitation(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, SCHActions.ExcogitationStatusId);
    }

    public bool HasFeyUnion(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, SCHActions.FeyUnionStatusId);
    }

    /// <summary>
    /// Fey Union tether, read on the Scholar: status 1222 is the Scholar's side, 1223 the linked member's.
    /// 1224 is Earthly Dominance, a boss status.
    /// </summary>
    public bool HasFeyUnionActive(IPlayerCharacter player)
    {
        const ushort FeyUnionSelfStatusId = 1222;
        return HasStatus(player, FeyUnionSelfStatusId);
    }

    public float GetGalvanizeDuration(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return 0f;

        return GetStatusRemaining(battleChara, SCHActions.GalvanizeStatusId);
    }

    public float GetExcogitationDuration(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return 0f;

        return GetStatusRemaining(battleChara, SCHActions.ExcogitationStatusId);
    }

    #endregion

    #region Enemy Debuff Checks

    public bool HasChainStratagem(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, SCHActions.ChainStratagemStatusId);
    }

    public bool HasOurDot(IPlayerCharacter player, IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        if (battleChara.StatusList == null)
            return false;

        foreach (var status in battleChara.StatusList)
        {
            if (status.SourceId != player.EntityId)
                continue;

            if (status.StatusId is 179 or 189 or 1895) // Bio, Bio II, Biolysis
                return true;
        }

        return false;
    }

    public float GetDotDuration(IPlayerCharacter player, IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return 0f;

        if (battleChara.StatusList == null)
            return 0f;

        foreach (var status in battleChara.StatusList)
        {
            if (status.SourceId != player.EntityId)
                continue;

            if (status.StatusId is 179 or 189 or 1895) // Bio, Bio II, Biolysis
                return status.RemainingTime;
        }

        return 0f;
    }

    #endregion
}
