using System;

namespace Daedalus.Services;

/// <summary>
/// A hold on every action the rotation would submit, for another plugin that needs the character to stop
/// fighting for a moment (auto-attack continues). It is a lease that lapses <see cref="Lease"/> after the last
/// renewal, and it is owned: only the holder can renew or release it.
/// </summary>
public sealed class ExternalActionHold
{
    public static readonly TimeSpan Lease = TimeSpan.FromSeconds(3);

    private string? _owner;
    private DateTime _until;

    public bool IsHeld(DateTime now) => _owner is not null && now < _until;

    public string? HeldBy(DateTime now) => IsHeld(now) ? _owner : null;

    /// <summary>Take or renew the hold, or release it when <paramref name="hold"/> is false.</summary>
    /// <returns>False only when another plugin holds it; releasing an unheld hold succeeds.</returns>
    public bool Set(string owner, bool hold, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(owner))
            return false;

        if (IsHeld(now) && !string.Equals(_owner, owner, StringComparison.Ordinal))
            return false;

        if (!hold)
        {
            _owner = null;
            _until = default;
            return true;
        }

        _owner = owner;
        _until = now + Lease;
        return true;
    }
}
