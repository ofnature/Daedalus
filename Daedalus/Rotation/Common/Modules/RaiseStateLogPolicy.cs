namespace Daedalus.Rotation.Common.Modules;

/// <summary>Whether a raise-state change is worth a Debug Log line.</summary>
public static class RaiseStateLogPolicy
{
    /// <summary>
    /// States meaning nobody needs a raise. The execute path and the debug-state pass each write one
    /// every frame, so they alternate constantly.
    /// </summary>
    public static bool IsResting(string? state)
        => string.IsNullOrEmpty(state) || state is "No target" or "Disabled" or "None needed";

    /// <summary>
    /// Returns whether to log and the next dedupe key. A resting state clears the key: storing it would
    /// make the alternating resting states log every frame.
    /// </summary>
    public static (bool ShouldLog, string? NextKey) Decide(string? state, string? lastLogged)
    {
        if (IsResting(state))
            return (false, null);

        if (string.Equals(state, lastLogged, System.StringComparison.Ordinal))
            return (false, lastLogged);

        return (true, state);
    }
}
