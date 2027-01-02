using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Services.Tank;

namespace Daedalus.Rotation.Common.Helpers;

public static class TankRoleHelper
{
    /// <summary>
    /// The override if set; otherwise true without a co-tank, else whether the player tops enmity on the current target.
    /// </summary>
    public static bool ResolveIsMainTank(
        bool? isMainTankOverride,
        IBattleChara? currentTarget,
        uint playerEntityId,
        bool hasCoTank,
        IEnmityService enmityService)
    {
        if (isMainTankOverride.HasValue)
            return isMainTankOverride.Value;

        if (!hasCoTank)
            return true;

        return currentTarget != null && enmityService.IsMainTankOn(currentTarget, playerEntityId);
    }
}
