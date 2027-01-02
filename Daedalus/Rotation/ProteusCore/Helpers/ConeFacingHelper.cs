using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Rotation.ProteusCore.Helpers;

/// <summary>
/// Facing check for self-anchored cones (Breath of Magic 10y, Bad Breath 8y): the game does not
/// auto-face the enemy for spells cast on self.
/// </summary>
public static class ConeFacingHelper
{
    /// <summary>cos(60°), narrower than the real cone arcs (about 90°) so a pass always hits.</summary>
    private const float MinFacingDot = 0.5f;

    public static bool IsFacing(IPlayerCharacter player, IGameObject target)
    {
        var dir = target.Position - player.Position;
        dir.Y = 0f;
        if (dir.LengthSquared() < 0.04f)
            return true; // standing on top of it, any facing hits

        // Rotation 0 = +Z; forward = (sin, 0, cos).
        var forward = new Vector3(System.MathF.Sin(player.Rotation), 0f, System.MathF.Cos(player.Rotation));
        return Vector3.Dot(Vector3.Normalize(dir), forward) >= MinFacingDot;
    }
}
