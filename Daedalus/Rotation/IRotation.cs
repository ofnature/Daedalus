using Dalamud.Game.ClientState.Objects.SubKinds;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation;

public interface IRotation
{
    string Name { get; }

    /// <summary>Job ids this rotation runs for, base class included (WHM and CNJ).</summary>
    uint[] SupportedJobIds { get; }

    /// <summary>Called every frame while the rotation is active.</summary>
    void Execute(IPlayerCharacter player);

    /// <summary>Called on zone change; reset per-instance state here (for example so Kardia is re-applied).</summary>
    void OnTerritoryChanged(ushort territoryType) { }

    DebugState DebugState { get; }
}
