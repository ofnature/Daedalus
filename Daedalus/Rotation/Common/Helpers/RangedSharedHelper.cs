using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Shared role-action behavior for physical ranged DPS (BRD/MCH/DNC).
/// </summary>
public static class RangedSharedHelper
{
    private const uint PelotonStatusId = 1199;

    /// <summary>
    /// True while Shield Samba, Troubadour or Tactician is on the player; they do not stack, so another press is wasted.
    /// </summary>
    public static bool HasRangedPartyMitigation(Dalamud.Game.ClientState.Objects.Types.IBattleChara player)
        => BaseStatusHelper.HasStatus(player, Daedalus.Data.DNCActions.StatusIds.ShieldSamba)
           || BaseStatusHelper.HasStatus(player, Daedalus.Data.BRDActions.StatusIds.Troubadour)
           || BaseStatusHelper.HasStatus(player, Daedalus.Data.MCHActions.StatusIds.Tactician);

    /// <summary>
    /// Casts Peloton out of combat while moving. Cast directly: the scheduler's oGCD dispatch runs in combat only,
    /// and the game cancels Peloton on engage.
    /// </summary>
    public static void TryCastPeloton(
        Configuration config,
        IActionService actionService,
        IPlayerCharacter player,
        bool inCombat,
        bool isMoving)
    {
        if (inCombat) return;
        if (!config.RangedShared.EnablePeloton) return;
        if (!isMoving) return;
        if (player.Level < RoleActions.Peloton.MinLevel) return;
        if (HasStatus(player, PelotonStatusId)) return;
        if (!actionService.IsActionReady(RoleActions.Peloton.ActionId)) return;

        actionService.ExecuteOgcd(RoleActions.Peloton, player.GameObjectId);
    }

    private static bool HasStatus(IBattleChara player, uint statusId)
    {
        var list = player.StatusList;
        if (list == null)
            return false;
        foreach (var status in list)
        {
            if (status != null && status.StatusId == statusId)
                return true;
        }
        return false;
    }
}
