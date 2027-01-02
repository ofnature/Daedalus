using System;

namespace Daedalus.Services.Targeting;

/// <summary>The boss engine's view on targets over any strategy: never a forbidden enemy, and its priority list first.</summary>
public static class FightTargetHints
{
    public static bool IsForbidden(ulong id, ulong[]? forbidden)
    {
        if (id == 0 || forbidden == null)
            return false;
        foreach (var f in forbidden)
            if (f == id)
                return true;
        return false;
    }

    /// <summary>Restore the hard target dropped for being forbidden once it is off the list and nothing else was targeted; a reflecting enemy must come back or auto-attacks never resume.</summary>
    public static bool ShouldRestore(ulong hardId, ulong droppedId, ulong[]? forbidden)
        => hardId == 0 && droppedId != 0 && !IsForbidden(droppedId, forbidden);

    /// <summary>The Bone Bishop of the First Board's first battle (BNpcName).</summary>
    public const uint BoneBishopNameId = 14532;

    /// <summary>The priority list with <paramref name="firstId"/> at its head (0: unchanged). The Bone Bishop must die before the Bone Knight, which the engine otherwise ranks first.</summary>
    public static ulong[] KillFirst(ulong[] priority, ulong firstId)
    {
        if (firstId == 0 || (priority.Length > 0 && priority[0] == firstId))
            return priority;

        var others = 0;
        foreach (var id in priority)
        {
            if (id != firstId)
                others++;
        }

        var ordered = new ulong[1 + others];
        ordered[0] = firstId;
        var at = 1;
        foreach (var id in priority)
        {
            if (id != firstId)
                ordered[at++] = id;
        }

        return ordered;
    }

    /// <summary>The first priority id that <paramref name="resolve"/> turns into a usable target, in the engine's order.</summary>
    public static T? FirstPreferred<T>(ulong[]? priority, Func<ulong, T?> resolve) where T : class
    {
        if (priority == null)
            return null;
        foreach (var id in priority)
            if (resolve(id) is { } t)
                return t;
        return null;
    }
}
