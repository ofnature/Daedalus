using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Models;

public enum AoEShape { Circle, Cone, Line }

public readonly record struct AoEResult(
    IBattleNpc? Target,
    int HitCount,
    float OptimalAngle,
    AoEShape Shape);
