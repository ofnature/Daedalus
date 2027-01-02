using System;
using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>Which Battlehorn to blow when no familiar is out. Which beasts sit on the horns stays the player's choice.</summary>
public static class ArtemisFamiliarKeeper
{
    /// <summary>No horn to blow this frame.</summary>
    public const int None = -1;

    /// <summary>A fresh beast takes a moment to appear, and the object table drops entries around zone changes.</summary>
    public const double GoneGraceSeconds = 1.5;

    /// <summary>The horn is a one-second cast and the beast appears after it, so a working try looks failed for that long.</summary>
    public const double RetrySeconds = 3.0;

    /// <summary>Gap after a press the game refused; long, because each refusal is an error toast.</summary>
    public const double RefusedRetrySeconds = 15.0;

    /// <summary>Nothing may have been pressed for this long before a horn goes out (an action's lock is about 0.6 s).</summary>
    public const double HornAfterActionSeconds = 0.7;

    /// <summary>
    /// The game will take a horn press now. A horn pressed while another press is going out is refused, so: no
    /// animation lock, nothing pressed in the last <see cref="HornAfterActionSeconds"/>, and not in the GCD queue window.
    /// </summary>
    public static bool CanPressHornNow(float animationLockRemaining, double secondsSinceLastAction, float gcdRemaining)
        => animationLockRemaining <= FFXIVConstants.WeaveWindowBuffer
           && secondsSinceLastAction >= HornAfterActionSeconds
           && !(gcdRemaining > 0f && gcdRemaining <= FFXIVTimings.QueueWindow);

    /// <summary>The usual gap after the first refusal (most likely a colliding press), the long one from the second in a row.</summary>
    public static double RefusedBackoffSeconds(int refusalsInARow)
        => refusalsInARow <= 1 ? RetrySeconds : RefusedRetrySeconds;

    /// <summary>What a wanted horn is waiting for, or null when nothing holds it; first reason only, for the log.</summary>
    public static string? HornWait(
        bool dead, bool moving, bool mounted, bool casting, bool bestiaryOpen, bool pressable, bool anyHornReady)
        => dead ? "you are down"
            : !anyHornReady ? "no horn is ready"
            : moving ? "you are moving (the horn is a cast)"
            : mounted ? "you are mounted"
            : casting ? "you are casting"
            : bestiaryOpen ? "the Bestiary is open"
            : !pressable ? "another press is still going out"
            : null;

    /// <summary>
    /// Gap between presses of the pre-fight Borrow: long enough for a summoned beast to appear and no more, so the
    /// sequence fits inside <see cref="PullHoldSeconds"/>.
    /// </summary>
    public const double PreBorrowGapSeconds = 2.0;

    /// <summary>
    /// The next ready horn after the out one whose beast no later battle needs, to bring out in place of the one
    /// being kept; or <see cref="None"/>.
    /// </summary>
    public static int PickSpareHorn(
        bool wanted, bool canAct, double secondsSinceTry, int outSlot, ReadOnlySpan<bool> usable, ReadOnlySpan<bool> spare)
    {
        if (!wanted || !canAct || secondsSinceTry < RetrySeconds)
            return None;

        var start = outSlot >= 0 && outSlot < usable.Length ? outSlot + 1 : 0;
        for (var i = 0; i < usable.Length; i++)
        {
            var slot = (start + i) % usable.Length;
            if (slot != outSlot && usable[slot] && spare[slot])
                return slot;
        }

        return None;
    }

    /// <summary>The longest a boss pull waits for the first beast and the pre-fight Borrow.</summary>
    public const double PullHoldSeconds = 15.0;

    /// <summary>
    /// Hold a Crucible boss pull on a degree or Legendary run until the first beast is out and the pre-fight Borrow is
    /// done or cannot be; released after <see cref="PullHoldSeconds"/> regardless.
    /// </summary>
    public static bool HoldsThePull(bool onBoard, bool degreeOrLegendary, bool keepFamiliarOut, bool settled, double secondsHeld)
        => onBoard && degreeOrLegendary && keepFamiliarOut && !settled && secondsHeld < PullHoldSeconds;

    public enum PreBorrowStep
    {
        None,

        SummonBeast,

        Borrow,

        /// <summary>Blow the first horn, so the fight opens on the planned beast.</summary>
        SummonOpener,
    }

    /// <summary>
    /// The horn to Borrow from before a board fight, or <see cref="None"/>: the first Beastkin on a horn after the first,
    /// else the first Vilekin. The first horn opens the fight, so it is never used. Matches the BMRV/fuurie D3 pre-pull Borrow.
    /// </summary>
    public static int PickPreBorrowSlot(ReadOnlySpan<Daedalus.Data.BeastClassification> kins)
    {
        for (var i = 1; i < kins.Length; i++)
        {
            if (kins[i] == Daedalus.Data.BeastClassification.Beastkin)
                return i;
        }

        for (var i = 1; i < kins.Length; i++)
        {
            if (kins[i] == Daedalus.Data.BeastClassification.Vilekin)
                return i;
        }

        return None;
    }

    /// <summary>The card a pre-borrow from this kin puts on Beast Mode (0 for a kin it never picks).</summary>
    public static uint PreBorrowCard(Daedalus.Data.BeastClassification kin) => kin switch
    {
        Daedalus.Data.BeastClassification.Beastkin => Daedalus.Data.BSTActions.BeastskinId,
        Daedalus.Data.BeastClassification.Vilekin => Daedalus.Data.BSTActions.VileskinId,
        _ => 0,
    };

    /// <summary>
    /// A Beast Mode card the pre-borrow must not replace: a defensive skin, or Soul Crush / Quelling Wave kept for an
    /// interrupt or a dispel.
    /// </summary>
    public static bool HoldsCardWorthKeeping(uint beastModeId)
        => beastModeId is Daedalus.Data.BSTActions.BeastskinId or Daedalus.Data.BSTActions.VileskinId
            or Daedalus.Data.BSTActions.ScaleskinId or Daedalus.Data.BSTActions.SoulCrushId
            or Daedalus.Data.BSTActions.QuellingWaveId;

    /// <summary>
    /// The pre-fight Borrow, one step a frame between board fights: call the pre-borrow beast, Borrow, then call the
    /// first horn back. <paramref name="outSlot"/> is the horn of the familiar out, <see cref="None"/> when none is.
    /// </summary>
    public static PreBorrowStep NextPreBorrowStep(
        bool wanted, bool canAct, int preSlot, int outSlot, bool cardHeld, bool borrowReady)
    {
        if (!wanted || !canAct || preSlot == None)
            return PreBorrowStep.None;
        // Borrowed from the first horn itself: it stays out, since calling it again would wipe the Kinship just taken.
        if (cardHeld || !borrowReady)
            return outSlot == preSlot && preSlot != 0 ? PreBorrowStep.SummonOpener : PreBorrowStep.None;
        return outSlot == preSlot ? PreBorrowStep.Borrow : PreBorrowStep.SummonBeast;
    }

    /// <summary>
    /// The horn last out, forgotten between fights on a Crucible board: the horn setter reorders the horns per battle
    /// and the next fight must open on the first one.
    /// </summary>
    public static int LastOutBetweenFights(int lastOutSlot, bool onBoard, bool inCombat)
        => onBoard && !inCombat ? None : lastOutSlot;

    /// <summary>The horn to blow, or <see cref="None"/>.</summary>
    /// <param name="canAct">Alive, standing still, on foot and not already casting; the horn is a cast.</param>
    /// <param name="lastOutSlot">The horn whose beast was out last, or <see cref="None"/> when unknown.</param>
    /// <param name="usable">Per horn: a beast is assigned, the horn is learned, and the game says it is ready.</param>
    public static int PickHorn(
        bool enabled, bool hasFamiliar, bool canAct, double secondsGone, double secondsSinceTry,
        int lastOutSlot, ReadOnlySpan<bool> usable)
    {
        if (!enabled || hasFamiliar || !canAct
            || secondsGone < GoneGraceSeconds || secondsSinceTry < RetrySeconds)
            return None;

        // The last beast comes back if its horn allows. In combat a horn's cooldown starts when its beast retreats,
        // so after a Parting Blow the next horn in line goes.
        var first = lastOutSlot >= 0 && lastOutSlot < usable.Length ? lastOutSlot : 0;
        for (var i = 0; i < usable.Length; i++)
        {
            var slot = (first + i) % usable.Length;
            if (usable[slot])
                return slot;
        }

        return None;
    }

    /// <summary>
    /// The next ready horn after <paramref name="outSlot"/>, blown to swap a falling familiar out while Parting Blow is
    /// on its 10 s cooldown; or <see cref="None"/>.
    /// </summary>
    public static int PickSwapHorn(bool wanted, bool canAct, double secondsSinceTry, int outSlot, ReadOnlySpan<bool> usable)
    {
        if (!wanted || !canAct || secondsSinceTry < RetrySeconds)
            return None;

        var start = outSlot >= 0 && outSlot < usable.Length ? outSlot + 1 : 0;
        for (var i = 0; i < usable.Length; i++)
        {
            var slot = (start + i) % usable.Length;
            if (slot != outSlot && usable[slot])
                return slot;
        }

        return None;
    }

    /// <summary>
    /// The roster is known and a Wespe sits in a horn other than the out one, ready or not (a Wespe from an earlier
    /// fight may still be cooling at a boss pull). The Mantis holds its Soundwave for it.
    /// </summary>
    public static bool WespeInRoster(bool rosterKnown, int outSlot, ReadOnlySpan<uint> beasts)
    {
        if (!rosterKnown)
            return false;
        for (var i = 0; i < beasts.Length; i++)
        {
            if (i != outSlot && beasts[i] == Daedalus.Rotation.ArtemisCore.Modules.DamageModule.WespeBestiaryNo)
                return true;
        }

        return false;
    }

    /// <summary>
    /// The roster is known and a Wespe sits in a ready horn other than <paramref name="outSlot"/>, so the beasts ahead of
    /// it are cycled out to bring its Final Sting. <paramref name="beasts"/> are the horns' Bestiary numbers.
    /// </summary>
    public static bool WespeWaiting(bool rosterKnown, int outSlot, ReadOnlySpan<uint> beasts, ReadOnlySpan<bool> usable)
    {
        if (!rosterKnown)
            return false;
        for (var i = 0; i < beasts.Length && i < usable.Length; i++)
        {
            if (i != outSlot && usable[i] && beasts[i] == Daedalus.Rotation.ArtemisCore.Modules.DamageModule.WespeBestiaryNo)
                return true;
        }

        return false;
    }

    /// <summary>
    /// The roster is known and no horn but <paramref name="outSlot"/> is ready, so a retreat now would leave the
    /// beastmaster alone until a horn comes back (a horn's cooldown starts when its beast retreats). False while unread.
    /// </summary>
    public static bool NoReplacementHorn(bool rosterKnown, int outSlot, ReadOnlySpan<bool> usable)
    {
        if (!rosterKnown)
            return false;
        for (var i = 0; i < usable.Length; i++)
        {
            if (i != outSlot && usable[i])
                return false;
        }

        return true;
    }
}
