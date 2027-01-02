using System;
using System.Collections.Generic;
using Daedalus.Services;

namespace Daedalus.Rotation.Phantom;

/// <summary>
/// Enemies that resisted a debuff-only action. Its gate is "target lacks the debuff", which an immune enemy
/// never gets, so without this the cast repeats for as long as the enemy lives.
/// </summary>
public sealed class ResistedDebuffMemory
{
    private readonly uint _actionId;
    private readonly HashSet<uint> _resisted = [];

    public ResistedDebuffMemory(uint actionId) => _actionId = actionId;

    public int Count => _resisted.Count;

    public void Observe(uint actionId, uint targetEntityId, LocalActionOutcome outcome)
    {
        if (actionId == _actionId
            && outcome is LocalActionOutcome.StatusResisted or LocalActionOutcome.NoEffect)
            _resisted.Add(targetEntityId);
    }

    public bool HasResisted(uint targetEntityId) => _resisted.Contains(targetEntityId);

    /// <summary>Forgets enemies that are gone, so a reused entity id starts fresh.</summary>
    public void Prune(Func<uint, bool> stillAlive)
        => _resisted.RemoveWhere(id => !stillAlive(id));
}
