using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Targeting;

/// <summary>Advisory: rotations call <see cref="ShouldBlockGapCloser"/> before a gap closer and skip it when true.</summary>
public interface IGapCloserSafetyService
{
    /// <summary>Call once per frame with the player's selected target (null when none or not an enemy).</summary>
    void Update(IPlayerCharacter? player, IBattleChara? currentTarget);

    bool ShouldBlockGapCloser(IBattleChara target, IPlayerCharacter player);

    /// <summary>Reason for the last block, for debug display; null when the last call allowed it.</summary>
    string? LastBlockReason { get; }
}
