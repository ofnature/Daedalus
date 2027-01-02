using System;

namespace Daedalus.Rotation.Common.Scheduling;

/// <summary>Keeps <see cref="HoldCharges"/> charges in reserve while <see cref="InBurst"/> is false.</summary>
public sealed record ChargeHoldPolicy
{
    public required int HoldCharges { get; init; }

    public required Func<IRotationContext, bool> InBurst { get; init; }

    public static ChargeHoldPolicy HoldOneForBurst(Func<IRotationContext, bool> inBurst)
        => new() { HoldCharges = 1, InBurst = inBurst };
}
