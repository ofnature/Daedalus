using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>One assigned Battlehorn slot. Classification decides which Borrow the beast can lend.</summary>
/// <param name="PactNameId">The beast's XBMPet RowId from <c>ActionManager.BeastmasterPets</c>, 0 for an empty slot;
/// the same id <c>XBMManager.IsPetUnlocked</c> takes.</param>
public readonly record struct BattlehornSlot(
    uint PactNameId,
    string Name,
    BeastClassification Classification)
{
    public bool IsEmpty => PactNameId == 0;

    public static readonly BattlehornSlot Empty = new(0, string.Empty, BeastClassification.Unknown);
}

/// <summary>The three assigned Battlehorns, which one is active, and the once-per-summon budget.</summary>
/// <remarks>
/// <c>BattlehornReader</c> fills it from <c>ActionManager.BeastmasterPets</c>. Slots carry only the XBMPet RowId:
/// name and classification stay blank because the only sheet naming them is evaluation-only.
/// </remarks>
public sealed class ArtemisBattlehornState
{
    public const int SlotCount = 3;

    /// <summary>False until the roster has been read; consumers report "unknown" rather than "no beasts" while false.</summary>
    public bool IsPopulatedFromGame { get; private set; }

    private readonly BattlehornSlot[] _slots =
        [BattlehornSlot.Empty, BattlehornSlot.Empty, BattlehornSlot.Empty];

    private int _activeIndex = -1;

    public BattlehornSlot? Active =>
        _activeIndex >= 0 && _activeIndex < SlotCount && !_slots[_activeIndex].IsEmpty
            ? _slots[_activeIndex]
            : null;

    public BattlehornSlot this[int index] =>
        index >= 0 && index < SlotCount ? _slots[index] : BattlehornSlot.Empty;

    public bool TemperedReleaseAvailable { get; private set; }

    public bool BorrowAvailable { get; private set; }

    public void SetRoster(BattlehornSlot slot0, BattlehornSlot slot1, BattlehornSlot slot2)
    {
        _slots[0] = slot0;
        _slots[1] = slot1;
        _slots[2] = slot2;
        IsPopulatedFromGame = true;
    }

    /// <summary>A beast came out; resets the once-per-summon budget.</summary>
    public void OnSummoned(int slotIndex)
    {
        _activeIndex = slotIndex;
        TemperedReleaseAvailable = true;
        BorrowAvailable = true;
    }

    public void OnRetreated()
    {
        _activeIndex = -1;
        TemperedReleaseAvailable = false;
        BorrowAvailable = false;
    }

    public void MarkTemperedReleaseUsed() => TemperedReleaseAvailable = false;

    public void MarkBorrowUsed() => BorrowAvailable = false;

    public void Reset()
    {
        _slots[0] = _slots[1] = _slots[2] = BattlehornSlot.Empty;
        _activeIndex = -1;
        TemperedReleaseAvailable = false;
        BorrowAvailable = false;
        IsPopulatedFromGame = false;
    }

    /// <summary>Debug readout. Both facts come from live game state: this object's own flags only move when a cast is witnessed.</summary>
    /// <param name="familiarOut">Name of the familiar in the world, null when none is out.</param>
    /// <param name="oneWithNature">The player has One with Nature: Tempered Release / Borrow not yet spent.</param>
    public string Describe(string? familiarOut, bool oneWithNature)
    {
        if (!IsPopulatedFromGame)
            return "Battlehorns: unknown (roster not read yet)";

        if (familiarOut is null)
            return "Battlehorns: none out";

        return $"Battlehorns: {familiarOut} out"
             + $", Tempered Release / Borrow {(oneWithNature ? "ready" : "spent")}";
    }
}
