using System;

namespace Daedalus.Services.Positional;

/// <summary>
/// Movement hold for hardcast raises: while active the plugin pump pauses BMR AI movement, whose micro-moves
/// would otherwise block the cast. Expiry-driven so an abandoned raise cannot leave movement paused.
/// Our own vNav paths are not paused.
/// </summary>
public static class RaiseCastHold
{
    private static DateTime _holdUntilUtc = DateTime.MinValue;

    /// <summary>Extends the hold; safe to call every frame.</summary>
    public static void Request(float seconds)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        if (until > _holdUntilUtc)
            _holdUntilUtc = until;
    }

    public static bool Active => DateTime.UtcNow < _holdUntilUtc;

    public static void Clear() => _holdUntilUtc = DateTime.MinValue;
}
