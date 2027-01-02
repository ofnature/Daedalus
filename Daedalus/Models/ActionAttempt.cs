using System;

namespace Daedalus.Models;

public enum ActionResult
{
    Success,
    NoTarget,
    ActionNotReady,
    Failed,
    NotInCombat,
    OutOfRange,
    NotEnoughMp,
    OnCooldown,
    NotLearned,
    InvalidTarget,
    Unknown
}

public sealed class ActionAttempt
{
    public DateTime Timestamp { get; init; }
    public string SpellName { get; init; } = string.Empty;
    public uint ActionId { get; init; }
    public string? TargetName { get; init; }
    public uint? TargetHp { get; init; }
    public ActionResult Result { get; init; }
    public byte PlayerLevel { get; init; }
    public string? FailureReason { get; init; }
    public float TimeSinceLastCast { get; init; }
    public uint? StatusCode { get; init; }

    /// <summary>
    /// For AoE actions: live hostile NPCs within the radius of the primary target at commit time,
    /// as a circle (cones and lines over-count). Null for non-AoE.
    /// </summary>
    public int? AoeTargetCount { get; init; }

    public static ActionResult StatusCodeToResult(uint statusCode) => statusCode switch
    {
        0 => ActionResult.Success,
        _ => ActionResult.ActionNotReady
    };

    public static string StatusCodeDescription(uint statusCode) => statusCode switch
    {
        0 => "Ready",
        _ => $"Status {statusCode}"
    };
}
