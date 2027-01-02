using System;
using System.Collections.Generic;

namespace Daedalus.Services.Occult;

/// <summary>
/// Cross-toon "heal me to full" requests. Deep Freeze's Doom (status 1769) is dispelled only at 100% HP,
/// so a Doomed toon at 90% is in more danger than a healthy one at 40%.
/// Static because rotations read a config copy.
/// </summary>
public static class DoomTopOffWatch
{
    /// <summary>The Doom lasts 10s; the request outlives it slightly so the heal lands.</summary>
    public const double RequestTtlSeconds = 12.0;

    private static readonly Dictionary<string, DateTime> _requests = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object _lock = new();

    internal static Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

    /// <summary>
    /// Wired to the LAN bus. Args: character name, reason for the chat line.
    /// </summary>
    public static Action<string, string>? OnLocalRequest { get; set; }

    /// <summary>
    /// Records locally and broadcasts. Used by Deep Freeze and the Oracle's False Prediction.
    /// </summary>
    public static void RequestTopOff(string characterName, string reason = "Deep Freeze cast — DOOM")
    {
        if (string.IsNullOrWhiteSpace(characterName))
            return;

        Record(characterName);
        OnLocalRequest?.Invoke(characterName, reason);
    }

    /// <summary>Records without broadcasting, for the LAN receive path.</summary>
    public static void Record(string characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
            return;

        lock (_lock)
            _requests[characterName] = UtcNow().AddSeconds(RequestTtlSeconds);
    }

    public static bool NeedsTopOff(string characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
            return false;

        lock (_lock)
            return _requests.TryGetValue(characterName, out var until) && UtcNow() < until;
    }

    public static void Clear(string characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
            return;

        lock (_lock)
            _requests.Remove(characterName);
    }

    public static IReadOnlyList<string> ActiveRequests()
    {
        lock (_lock)
        {
            var now = UtcNow();
            var live = new List<string>();
            foreach (var kv in _requests)
            {
                if (now < kv.Value)
                    live.Add(kv.Key);
            }

            return live;
        }
    }

    internal static void Reset()
    {
        lock (_lock)
            _requests.Clear();
        OnLocalRequest = null;
        UtcNow = () => DateTime.UtcNow;
    }
}
