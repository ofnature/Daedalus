using System;
using System.Numerics;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Services.Positional;

public readonly record struct MeleeApproachStandRequest(
    Vector3 PlayerPosition,
    float PlayerHitboxRadius,
    Vector3 TargetPosition,
    float TargetHitboxRadius,
    float GcdRemainingSeconds = float.NaN,
    float StandRadiusOffset = PositionalMovementConstants.DefaultStandRadiusOffset);

public readonly record struct PositionalStandRequest(
    Vector3 PlayerPosition,
    float PlayerHitboxRadius,
    Vector3 TargetPosition,
    float TargetHitboxRadius,
    float TargetRotationRadians,
    PositionalType RequiredPositional,
    float GcdRemainingSeconds = float.NaN,
    float StandRadiusOffset = PositionalMovementConstants.DefaultStandRadiusOffset,
    float FloorY = float.NaN,
    /// <summary>When above 0, aims this far inside the flank/rear boundary instead of the arc centre.</summary>
    float BoundaryBiasRadians = 0f);

/// <summary>
/// Rear and flank stand points with horizontal travel clamped to the GCD movement budget. No navmesh snap.
/// NaN GCD time means unknown.
/// </summary>
public static class PositionalStandCalculator
{
    public static Vector3 Calculate(in PositionalStandRequest request)
    {
        var ideal = ComputeIdealStandPoint(in request);
        var distToIdeal = HorizontalDistance(request.PlayerPosition, ideal);
        var maxMove = ComputeMaxHorizontalMoveYalms(distToIdeal, request.GcdRemainingSeconds);
        var clamped = ClampHorizontalDisplacement(request.PlayerPosition, ideal, maxMove);
        var floorY = float.IsNaN(request.FloorY) ? request.TargetPosition.Y : request.FloorY;
        return SnapToFloorPlane(clamped, floorY);
    }

    /// <summary>
    /// Stand points for the required arc in preference order: the <see cref="Calculate"/> anchor, the mirror
    /// anchor, then the arc centre(s). Each gets the same budget clamp.
    /// </summary>
    public static Vector3[] CalculateCandidates(in PositionalStandRequest request)
    {
        var directions = GetCandidateDirections(in request);
        var result = new Vector3[directions.Length];
        var standDistance = request.TargetHitboxRadius + request.StandRadiusOffset;
        var floorY = float.IsNaN(request.FloorY) ? request.TargetPosition.Y : request.FloorY;

        for (var i = 0; i < directions.Length; i++)
        {
            var ideal = request.TargetPosition + directions[i] * standDistance;
            var distToIdeal = HorizontalDistance(request.PlayerPosition, ideal);
            var maxMove = ComputeMaxHorizontalMoveYalms(distToIdeal, request.GcdRemainingSeconds);
            result[i] = SnapToFloorPlane(
                ClampHorizontalDisplacement(request.PlayerPosition, ideal, maxMove), floorY);
        }

        return result;
    }

    /// <summary>Distance to the nearer of the two boundary anchors; the single ideal at bias 0.</summary>
    public static float ComputeMinAnchorDistance(in PositionalStandRequest request)
    {
        if (request.BoundaryBiasRadians <= 0f)
            return ComputeIdealHorizontalDistance(in request);

        var standDistance = request.TargetHitboxRadius + request.StandRadiusOffset;
        var directions = GetCandidateDirections(in request);

        // Arc centres are hazard refuges, not home: drift still pulls the toon back to a boundary.
        var min = float.MaxValue;
        for (var i = 0; i < 2 && i < directions.Length; i++)
        {
            var ideal = request.TargetPosition + directions[i] * standDistance;
            min = MathF.Min(min, HorizontalDistance(request.PlayerPosition, ideal));
        }

        return min;
    }

    /// <summary>Stand point on the player-target line at max melee, clamped to one GCD of movement.</summary>
    public static Vector3 CalculateMeleeApproach(in MeleeApproachStandRequest request)
    {
        var ideal = ComputeMeleeApproachPoint(in request);
        var distToIdeal = HorizontalDistance(request.PlayerPosition, ideal);
        var maxMove = ComputeMaxHorizontalMoveYalms(distToIdeal, request.GcdRemainingSeconds);
        var clamped = ClampHorizontalDisplacement(request.PlayerPosition, ideal, maxMove);
        return SnapToFloorPlane(clamped, request.TargetPosition.Y);
    }

    /// <summary>The point on the target-to-player bearing at max melee, inward or outward.</summary>
    public static Vector3 CalculateMaxMeleeBackoff(in MeleeApproachStandRequest request)
    {
        var toPlayer = request.PlayerPosition - request.TargetPosition;
        toPlayer.Y = 0f;

        var standDistance = MaxMeleeStandDistance(request.TargetHitboxRadius, request.PlayerHitboxRadius);
        var dist = toPlayer.Length();
        var dir = dist < 1e-6f ? Vector3.UnitZ : toPlayer / dist;

        var ideal = request.TargetPosition + dir * standDistance;
        return SnapToFloorPlane(ideal, request.TargetPosition.Y);
    }

    /// <summary>Distance to the ideal stand point before the budget clamp.</summary>
    public static float ComputeIdealHorizontalDistance(in PositionalStandRequest request)
    {
        var ideal = ComputeIdealStandPoint(in request);
        return HorizontalDistance(request.PlayerPosition, ideal);
    }

    public static float ComputeMaxHorizontalMoveYalms(float distToIdeal, float gcdRemainingSeconds)
    {
        float budget;
        if (float.IsNaN(gcdRemainingSeconds))
        {
            budget = PositionalMovementConstants.MaxMoveYalmsPerGcdWindow;
        }
        else
        {
            var window = gcdRemainingSeconds - PositionalMovementConstants.GcdClipBufferSeconds;
            budget = MathF.Max(0f, window) * PositionalMovementConstants.MoveSpeedYalmsPerSecond;
        }

        return MathF.Min(distToIdeal, budget);
    }

    public static Vector3 SnapToFloorPlane(Vector3 position, float floorY)
        => new(position.X, floorY, position.Z);

    public static float EstimateMoveDurationSeconds(float horizontalDistanceYalms)
    {
        if (horizontalDistanceYalms <= 0f)
            return 0f;

        return horizontalDistanceYalms / PositionalMovementConstants.MoveSpeedYalmsPerSecond;
    }

    /// <summary>Centre-to-centre distance at safe max melee.</summary>
    public static float MaxMeleeStandDistance(float targetHitboxRadius, float playerHitboxRadius)
        => targetHitboxRadius + playerHitboxRadius
           + PositionalMovementConstants.MeleeActionRangeYalms
           - PositionalMovementConstants.MaxMeleeSafetyBufferYalms;

    private static Vector3 ComputeMeleeApproachPoint(in MeleeApproachStandRequest request)
    {
        var toPlayer = request.PlayerPosition - request.TargetPosition;
        toPlayer.Y = 0f;

        var dist = toPlayer.Length();
        var standDistance = MaxMeleeStandDistance(request.TargetHitboxRadius, request.PlayerHitboxRadius);
        if (dist <= standDistance + 0.25f)
            return request.PlayerPosition;

        if (dist < 1e-6f)
            return request.TargetPosition + Vector3.UnitZ * standDistance;

        var dir = toPlayer / dist;
        return request.TargetPosition + dir * standDistance;
    }

    private static Vector3 ComputeIdealStandPoint(in PositionalStandRequest request)
    {
        var direction = GetStandDirectionUnit(
            request.TargetRotationRadians,
            request.RequiredPositional,
            request.TargetPosition,
            request.PlayerPosition,
            request.BoundaryBiasRadians);

        var standDistance = request.TargetHitboxRadius + request.StandRadiusOffset;
        return request.TargetPosition + direction * standDistance;
    }

    /// <summary>
    /// Unit direction from the target to the ideal stand point. With a bias it aims beside the flank/rear
    /// boundary on the player's side, so flank and rear stands sit close together.
    /// </summary>
    private static Vector3 GetStandDirectionUnit(
        float targetRotation,
        PositionalType positional,
        Vector3 targetPosition,
        Vector3 playerPosition,
        float boundaryBiasRadians = 0f)
    {
        if (boundaryBiasRadians > 0f)
        {
            var toPlayer = playerPosition - targetPosition;
            toPlayer.Y = 0f;
            var playerOnRight = toPlayer.LengthSquared() >= 1e-6f
                && Vector3.Dot(DirectionFromRotation(targetRotation + MathF.PI / 2f), toPlayer) >= 0f;
            var sideSign = playerOnRight ? 1f : -1f;

            // The flank/rear boundary on the player's side is at ±3π/4 from the target's facing.
            var boundaryBase = targetRotation + sideSign * (3f * MathF.PI / 4f);
            return positional == PositionalType.Rear
                ? DirectionFromRotation(boundaryBase + sideSign * boundaryBiasRadians)
                : DirectionFromRotation(boundaryBase - sideSign * boundaryBiasRadians);
        }

        if (positional == PositionalType.Rear)
            return DirectionFromRotation(targetRotation + MathF.PI);

        var flankRight = DirectionFromRotation(targetRotation + MathF.PI / 2f);
        var flankLeft = DirectionFromRotation(targetRotation - MathF.PI / 2f);

        var toPlayerVec = playerPosition - targetPosition;
        toPlayerVec.Y = 0f;
        if (toPlayerVec.LengthSquared() < 1e-6f)
            return flankRight;

        return Vector3.Dot(flankRight, toPlayerVec) >= Vector3.Dot(flankLeft, toPlayerVec)
            ? flankRight
            : flankLeft;
    }

    /// <summary>Index 0 must equal <see cref="GetStandDirectionUnit"/>; callers rely on 0 and 1 being the boundary anchors.</summary>
    private static Vector3[] GetCandidateDirections(in PositionalStandRequest request)
    {
        var rot = request.TargetRotationRadians;
        var bias = request.BoundaryBiasRadians;

        var toPlayer = request.PlayerPosition - request.TargetPosition;
        toPlayer.Y = 0f;
        var playerOnRight = toPlayer.LengthSquared() >= 1e-6f
            && Vector3.Dot(DirectionFromRotation(rot + MathF.PI / 2f), toPlayer) >= 0f;
        var s = playerOnRight ? 1f : -1f;

        if (bias > 0f)
        {
            if (request.RequiredPositional == PositionalType.Rear)
            {
                return new[]
                {
                    DirectionFromRotation(rot + s * ((3f * MathF.PI / 4f) + bias)),
                    DirectionFromRotation(rot - s * ((3f * MathF.PI / 4f) + bias)),
                    DirectionFromRotation(rot + MathF.PI),
                };
            }

            return new[]
            {
                DirectionFromRotation(rot + s * ((3f * MathF.PI / 4f) - bias)),
                DirectionFromRotation(rot - s * ((3f * MathF.PI / 4f) - bias)),
                DirectionFromRotation(rot + s * (MathF.PI / 2f)),
                DirectionFromRotation(rot - s * (MathF.PI / 2f)),
            };
        }

        if (request.RequiredPositional == PositionalType.Rear)
            return new[] { DirectionFromRotation(rot + MathF.PI) };

        return new[]
        {
            DirectionFromRotation(rot + s * (MathF.PI / 2f)),
            DirectionFromRotation(rot - s * (MathF.PI / 2f)),
        };
    }

    private static Vector3 DirectionFromRotation(float rotationRadians)
        => new(MathF.Sin(rotationRadians), 0f, MathF.Cos(rotationRadians));

    private static Vector3 ClampHorizontalDisplacement(Vector3 from, Vector3 to, float maxDistance)
    {
        var delta = to - from;
        delta.Y = 0f;

        var length = delta.Length();
        if (length <= maxDistance || length < 1e-6f)
            return to;

        var scaled = delta / length * maxDistance;
        return new Vector3(from.X + scaled.X, to.Y, from.Z + scaled.Z);
    }

    private static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        var dx = a.X - b.X;
        var dz = a.Z - b.Z;
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}
