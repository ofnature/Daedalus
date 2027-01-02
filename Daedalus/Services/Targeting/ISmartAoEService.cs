using Dalamud.Game.ClientState.Objects.SubKinds;
using Daedalus.Models;

namespace Daedalus.Services.Targeting;

/// <summary>Facing angles for directional (cone and line) AoEs.</summary>
public interface ISmartAoEService
{
    bool IsDirectionalAoE(uint actionId);

    AoEResult FindBestAoETarget(uint actionId, float maxRange, IPlayerCharacter player, bool recordPrediction = true);
}
