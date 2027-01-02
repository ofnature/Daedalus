using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Positional;

/// <summary>Classifies by the angle between target facing and the direction to the player, as RSR <c>FindEnemyPositional</c>.</summary>
public sealed class PositionalService : IPositionalService
{
    private const float FrontAngleRadians = MathF.PI / 4f;
    private const float RearAngleRadians = MathF.PI * 3f / 4f;

    public PositionalType GetPositional(IBattleChara player, IBattleChara target)
        => ClassifyPositional(player, target);

    public bool IsAtRear(IBattleChara player, IBattleChara target)
        => ClassifyPositional(player, target) == PositionalType.Rear;

    public bool IsAtFlank(IBattleChara player, IBattleChara target)
        => ClassifyPositional(player, target) == PositionalType.Flank;

    public bool IsAtFront(IBattleChara player, IBattleChara target)
        => ClassifyPositional(player, target) == PositionalType.Front;

    public bool HasPositionalImmunity(IBattleChara target)
    {
        if (target is IBattleNpc npc)
            return npc.SubKind == 2;

        return false;
    }

    internal static PositionalType ClassifyPositional(IBattleChara player, IBattleChara target)
    {
        var faceVec = GetFaceVector(target);
        // The game judges positionals on the ground plane, so height is ignored.
        var offset = player.Position - target.Position;
        var dir = new Vector2(offset.X, offset.Z);
        if (dir.LengthSquared() < 1e-6f)
            return PositionalType.Front;

        dir = Vector2.Normalize(dir);
        var face = Vector2.Normalize(new Vector2(faceVec.X, faceVec.Z));

        var dot = Math.Clamp(Vector2.Dot(face, dir), -1f, 1f);
        var angle = MathF.Acos(dot);

        if (angle < FrontAngleRadians)
            return PositionalType.Front;
        if (angle > RearAngleRadians)
            return PositionalType.Rear;
        return PositionalType.Flank;
    }

    internal static Vector3 GetFaceVector(IBattleChara battleChara)
    {
        var rotation = battleChara.Rotation;
        return new Vector3(MathF.Sin(rotation), 0f, MathF.Cos(rotation));
    }
}
