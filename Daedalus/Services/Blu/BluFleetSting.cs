using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Services.Blu;

/// <summary>
/// Fleet Final Sting planning, deterministic on every machine. Stingers needed = ceil(bossHp / (est × safety)).
/// The tank never stings, and one healer-mimic is kept back to raise with Angel Whisper.
/// </summary>
public static class BluFleetStingPlanner
{
    /// <summary>0.75 plans about 33% more stingers than the floor.</summary>
    public const float DefaultSafetyFactor = 0.75f;

    /// <summary>Each stinger fires index × this many seconds after the signal, so later toons abort on a dead boss.</summary>
    public const double StaggerSeconds = 3.0;

    /// <summary>
    /// <paramref name="estStingDamage"/> of 0 or less (uncalibrated) plans every eligible toon. Non-healers sting
    /// first in SenderId order, healers last.
    /// </summary>
    public static IReadOnlyList<string> Plan(
        long bossCurrentHp,
        float estStingDamage,
        float safetyFactor,
        IReadOnlyList<BluPeerCapability> bluRoster)
    {
        if (bossCurrentHp <= 0)
            return [];

        var capable = bluRoster
            .Where(p => p.SenderId.Length > 0 && p.Has(BluCapabilities.FinalSting))
            .DistinctBy(p => p.SenderId)
            .ToList();
        if (capable.Count == 0)
            return [];

        // Healers sort last, so removing the last entry reserves a healer.
        var ordered = capable
            .OrderBy(p => p.Has(BluCapabilities.HealerRole) ? 1 : 0)
            .ThenBy(p => p.SenderId, StringComparer.Ordinal)
            .Select(p => p.SenderId)
            .ToList();
        if (capable.Any(p => p.Has(BluCapabilities.HealerRole)) && ordered.Count > 1)
            ordered.RemoveAt(ordered.Count - 1);

        var needed = estStingDamage <= 0f
            ? ordered.Count
            : (int)Math.Ceiling(bossCurrentHp / (double)(estStingDamage * Math.Clamp(safetyFactor, 0.1f, 1f)));

        return ordered.Take(Math.Clamp(needed, 1, ordered.Count)).ToList();
    }
}

/// <summary>
/// Static bridge for an armed fleet-sting order, because rotations cannot see the bus. The plugin arms it from the
/// ExecuteSting broadcast and refreshes the local toon's slot every pump tick; dead stingers drop out and later
/// indexes shift up.
/// </summary>
public static class BluFleetStingCommand
{
    private const double OrderLifetimeSeconds = 90.0;

    private static ulong _targetId;
    private static string[] _originalOrder = [];
    private static DateTime _armedUtc = DateTime.MinValue;

    // The local toon's slot in the alive-filtered order.
    private static int _mySlotIndex = -1;

    /// <summary>Replaces any previous order.</summary>
    public static void Arm(ulong targetId, string[] orderedStingers, DateTime utcNow)
    {
        _targetId = targetId;
        _originalOrder = orderedStingers;
        _armedUtc = utcNow;
        _mySlotIndex = -1; // pump recomputes next tick
    }

    public static void Clear()
    {
        _targetId = 0;
        _originalOrder = [];
        _armedUtc = DateTime.MinValue;
        _mySlotIndex = -1;
    }

    public static IReadOnlyList<string> OriginalOrder => _originalOrder;

    public static bool IsArmed(DateTime utcNow)
        => _targetId != 0 && (utcNow - _armedUtc).TotalSeconds <= OrderLifetimeSeconds;

    /// <summary>-1 = not a stinger.</summary>
    public static void SetMySlot(int slotIndex) => _mySlotIndex = slotIndex;

    /// <summary>True when this toon holds a slot in a live order; fires at signal + slot × 3 s.</summary>
    public static bool TryGetMyOrder(DateTime utcNow, out ulong targetId, out DateTime fireAtUtc, out int slot)
    {
        targetId = _targetId;
        slot = _mySlotIndex;
        if (!IsArmed(utcNow) || _mySlotIndex < 0)
        {
            fireAtUtc = DateTime.MaxValue; // disarmed: MinValue+negative would underflow
            return false;
        }
        fireAtUtc = _armedUtc.AddSeconds(_mySlotIndex * BluFleetStingPlanner.StaggerSeconds);
        return true;
    }
}
