using System.Collections.Generic;

namespace Daedalus.Rotation.Common.Scheduling;

public sealed class SchedulerDispatchResult
{
    public static readonly SchedulerDispatchResult Empty = new()
    {
        Dispatched = false,
        Winner = null,
        GateFailReasons = new List<string>(),
    };

    public required bool Dispatched { get; init; }

    public AbilityBehavior? Winner { get; init; }

    /// <summary>Why each non-winner did not fire, for example "BlastingZone: Cooldown 3.2s". At most 16 entries.</summary>
    public required IReadOnlyList<string> GateFailReasons { get; init; }
}
