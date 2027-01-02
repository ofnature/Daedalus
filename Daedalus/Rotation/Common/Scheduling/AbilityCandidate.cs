using System;
using System.Numerics;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.Common.Scheduling;

internal readonly struct AbilityCandidate
{
    public required AbilityBehavior Behavior { get; init; }
    public required ulong TargetId { get; init; }
    public required int Priority { get; init; }
    public required int InsertionOrder { get; init; }
    public Action<IRotationContext>? OnDispatched { get; init; }

    /// <summary>When set, dispatch goes through <c>ExecuteGroundTargetedOgcd</c>. oGCD candidates only.</summary>
    public Vector3? GroundPosition { get; init; }
}
