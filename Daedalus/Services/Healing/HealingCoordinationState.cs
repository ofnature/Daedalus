using System.Collections.Generic;
using Daedalus.Services.Party;

namespace Daedalus.Services.Healing;

/// <summary>
/// Per-frame heal target reservations so two handlers do not heal the same target. Cleared at the start of each
/// HealingModule.TryExecute; remote reservations come through <see cref="IPartyCoordinationService"/>.
/// </summary>
public sealed class HealingCoordinationState
{
    private readonly HashSet<uint> _reservedTargets = new();

    private bool _aoEHealReservedThisFrame;

    public bool TryReserveTarget(uint entityId)
    {
        return _reservedTargets.Add(entityId);
    }

    /// <summary>Fails when another instance holds the target; broadcasts only when <paramref name="healAmount"/> is positive.</summary>
    /// <param name="castTimeMs">0 for instant.</param>
    public bool TryReserveTarget(uint entityId, IPartyCoordinationService? partyCoord, int healAmount = 0, uint actionId = 0, int castTimeMs = 0)
    {
        if (partyCoord?.IsTargetReservedByOther(entityId) == true)
            return false;

        var reserved = _reservedTargets.Add(entityId);
        if (reserved && partyCoord != null && healAmount > 0)
        {
            partyCoord.ReserveTarget(entityId, healAmount, actionId, castTimeMs);
        }

        return reserved;
    }

    public bool IsTargetReserved(uint entityId)
    {
        return _reservedTargets.Contains(entityId);
    }

    public bool IsTargetReserved(uint entityId, IPartyCoordinationService? partyCoord)
    {
        return _reservedTargets.Contains(entityId)
            || partyCoord?.IsTargetReservedByOther(entityId) == true;
    }

    public void Clear()
    {
        _reservedTargets.Clear();
        _aoEHealReservedThisFrame = false;
    }

    /// <param name="castTimeMs">0 for instant.</param>
    /// <param name="force">Emergency bypass of local and remote reservations; with the whole party critical the dedup
    /// would leave one healer waiting out the reservation window.</param>
    public bool TryReserveAoEHeal(IPartyCoordinationService? partyCoord, uint actionId, int healPotency, int castTimeMs, bool force = false)
    {
        if (!force)
        {
            if (_aoEHealReservedThisFrame)
                return false;

            if (partyCoord?.IsAoEHealReservedByOther() == true)
                return false;
        }

        _aoEHealReservedThisFrame = true;

        partyCoord?.ReserveAoEHeal(actionId, healPotency, castTimeMs);

        return true;
    }

    public bool IsAoEHealReserved(IPartyCoordinationService? partyCoord)
    {
        return _aoEHealReservedThisFrame || partyCoord?.IsAoEHealReservedByOther() == true;
    }

    public int ReservedCount => _reservedTargets.Count;
}
