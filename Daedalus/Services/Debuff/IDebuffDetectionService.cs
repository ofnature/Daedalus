using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Debuff;

public interface IDebuffDetectionService
{
    /// <summary>Can Esuna remove it.</summary>
    bool IsDispellable(uint statusId);

    /// <summary>A beneficial status (StatusCategory 1) a dispel can remove, such as an enemy buff for Quelling Wave.</summary>
    bool IsDispellableBuff(uint statusId) => false;

    DebuffPriority GetDebuffPriority(uint statusId);

    (uint statusId, DebuffPriority priority, float remainingTime) FindHighestPriorityDebuff(IBattleChara target);
}
