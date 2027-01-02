using System;

namespace Daedalus.Models.Action;

/// <summary>Raised by ActionService after a successful UseAction; feeds the action feed overlay.</summary>
public readonly record struct ActionExecutedEvent(
    uint ActionId,
    string ActionName,
    bool IsGcd,
    DateTime TimestampUtc);
