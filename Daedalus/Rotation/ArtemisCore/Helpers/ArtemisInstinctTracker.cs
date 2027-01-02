using System;
using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>
/// Tracks the Inner Compass: the last affinity spent, whether the 7 s window is open, the chain length, and
/// whether an affinity would complete an intentional combo (the clockwise successor).
/// </summary>
/// <remarks>
/// The familiar's Trick advances the chain too, with a Heart that depends on the beast (<see cref="RecordUnknown"/>).
/// A longer chain raises combo potency, so keeping it alive matters more than picking the ideal affinity.
/// </remarks>
public sealed class ArtemisInstinctTracker
{
    public const float WindowSeconds = BSTActions.HeartDurationSeconds;

    public const bool WindowSecondsIsConfirmed = true;

    /// <summary>Test seam.</summary>
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    private InstinctAffinity _last = InstinctAffinity.None;
    private DateTime _lastUtc = DateTime.MinValue;
    private int _chainLength;
    private bool _lastIntentional;

    /// <summary>
    /// The last link completed an intentional combo, so the next cannot be intentional: the game lights a half instead
    /// of a Heart, and intentional and instinctual links alternate (from TPLemontFFXIV's combo guide).
    /// </summary>
    public bool LastWasIntentional => IsWindowOpen && _lastIntentional;

    public float SecondsLeft => IsWindowOpen ? WindowSeconds - SecondsSinceLast : 0f;

    /// <summary>The affinity last spent; None when no chain runs or the last link was the familiar's unknown one.</summary>
    public InstinctAffinity LastAffinity => IsWindowOpen ? _last : InstinctAffinity.None;

    /// <summary>A chain is live; a known affinity is not required, since the familiar's links count.</summary>
    public bool IsWindowOpen =>
        _lastUtc != DateTime.MinValue && SecondsSinceLast < WindowSeconds;

    /// <summary>Instinctual skills in the current chain (the number under the Inner Compass); 0 when none.</summary>
    public int ChainLength => IsWindowOpen ? _chainLength : 0;

    /// <summary>Seconds since the last spend; <see cref="float.MaxValue"/> when none.</summary>
    public float SecondsSinceLast => _lastUtc == DateTime.MinValue
        ? float.MaxValue
        : (float)(UtcNow() - _lastUtc).TotalSeconds;

    /// <summary>
    /// The clockwise neighbour that would score an intentional combo next. None when no chain runs, the last affinity
    /// is unknown, or the last link was itself intentional.
    /// </summary>
    public InstinctAffinity PreferredNext => IsWindowOpen && _last != InstinctAffinity.None && !_lastIntentional
        ? BSTActions.NextInCycle(_last)
        : InstinctAffinity.None;

    /// <summary>Spending this affinity now scores an intentional combo. Opening a fresh chain never does.</summary>
    public bool WouldBeIntentional(InstinctAffinity affinity) =>
        affinity != InstinctAffinity.None
        && IsWindowOpen
        && _last != InstinctAffinity.None
        && affinity == PreferredNext;

    /// <summary>Any affinity continues a live chain, in or out of order.</summary>
    public bool WouldCombo(InstinctAffinity affinity) =>
        affinity != InstinctAffinity.None && IsWindowOpen;

    /// <summary>Record a spend whose affinity is known, from the dispatch callback.</summary>
    public void Record(InstinctAffinity affinity)
    {
        if (affinity == InstinctAffinity.None)
            return;

        var intentional = WouldBeIntentional(affinity);
        Advance();
        _last = affinity;
        _lastIntentional = intentional;
    }

    /// <summary>Record a link of unknown affinity (the familiar's Trick): the chain advances, but no next affinity is claimed.</summary>
    public void RecordUnknown()
    {
        Advance();
        _last = InstinctAffinity.None;
        _lastIntentional = false;
    }

    private void Advance()
    {
        _chainLength = IsWindowOpen ? _chainLength + 1 : 1;
        _lastUtc = UtcNow();
    }

    public void Reset()
    {
        _last = InstinctAffinity.None;
        _lastUtc = DateTime.MinValue;
        _chainLength = 0;
        _lastIntentional = false;
    }

    /// <summary>The intentional combo spending this affinity would complete, or None.</summary>
    public IntentionalCombo ComboFrom(InstinctAffinity affinity) =>
        IsWindowOpen && _last != InstinctAffinity.None
            ? BSTActions.ComboFor(_last, affinity)
            : IntentionalCombo.None;

    public string Describe()
    {
        if (!IsWindowOpen)
            return "no chain";

        var head = _last == InstinctAffinity.None ? "familiar (unknown)" : _last.ToString();
        var want = PreferredNext == InstinctAffinity.None ? "any" : PreferredNext.ToString();
        return $"{head} ×{_chainLength} → want {want} ({WindowSeconds - SecondsSinceLast:0.0}s left)";
    }
}
