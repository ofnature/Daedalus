using System.Collections.Generic;

namespace Daedalus.Services.Action;

/// <summary>
/// The Blue Mage active spell set. A learned spell outside the set cannot be cast. When slot data is unavailable,
/// <see cref="IsSlotted"/> returns true so the rotation falls back to learned-only gating.
/// </summary>
public interface IBluLoadoutService
{
    /// <summary>True when the active set was read (player is BLU).</summary>
    bool HasSlotData { get; }

    IReadOnlyCollection<uint> SlottedActionIds { get; }

    int SlottedCount { get; }

    bool IsSlotted(uint actionId);

    /// <summary>Per frame; throttled inside.</summary>
    void Update();

    /// <summary>
    /// Replaces the set with the game's <c>SetBlueMageActions</c>: 24 entries, 0 for empty. Fails while Aetheric
    /// Mimicry is up. The caller checks out of combat, outside instanced duties, on BLU.
    /// </summary>
    bool TryApplyLoadout(uint[] slots);

    /// <summary>
    /// Queues an apply driven by <see cref="Update"/>, removing Aetheric Mimicry first. Auto-mimicry holds while
    /// <see cref="IsApplyPending"/>.
    /// </summary>
    void RequestApplyLoadout(uint[] slots);

    bool IsApplyPending { get; }

    bool WaitingOnMimicry { get; }

    /// <summary>Outcome of the last requested apply, or null while none or pending.</summary>
    string? LastApplyResult { get; }
}
