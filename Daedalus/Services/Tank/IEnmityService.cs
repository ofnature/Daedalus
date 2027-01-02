using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Tank;

public interface IEnmityService
{
    /// <summary>1 is highest; 0 when the player is not on the list.</summary>
    int GetEnmityPosition(IBattleChara target, uint playerEntityId);

    bool IsMainTankOn(IBattleChara target, uint playerEntityId);

    bool HasCoTankAggro(IBattleChara target, uint playerEntityId);

    /// <summary>Entity id of the player with top enmity; 0 when none.</summary>
    uint GetMainTankId(IBattleChara target);

    bool IsLosingAggro(IBattleChara target, uint playerEntityId, float threshold = 0.9f);

    /// <summary>True when the target is focused on someone other than the player; an idle mob with no target does not count.</summary>
    bool HasLostAggroToOther(IBattleChara target, uint playerEntityId);
}
