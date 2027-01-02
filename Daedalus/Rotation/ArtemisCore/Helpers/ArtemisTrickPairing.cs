using System;
using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>
/// Pairs the familiar's Trick with the beastmaster's clockwise axe. Trick goes first: finishing with your own
/// instinctual skill grants Mastered Instinct, which Rally spends.
/// </summary>
/// <remarks>
/// The familiar acts some time after Trick is pressed; an axe pressed straight after often resolves first and the
/// combo comes out backwards. So the answer waits for the familiar's action on the action-effect hook, or for
/// <see cref="FallbackAnswerSeconds"/>.
/// </remarks>
public sealed class ArtemisTrickPairing
{
    /// <summary>Answer anyway this long after Trick if the familiar's action was not seen resolving.</summary>
    public const float FallbackAnswerSeconds = 1.5f;

    /// <summary>The Heart from Trick lasts 7 s; the margin keeps a late answer from landing after it fell off.</summary>
    public const float AnswerDeadlineSeconds = BSTActions.HeartDurationSeconds - 0.5f;

    /// <summary>Longest a ready axe waits for the familiar's Trick before going out unpaired; TP held at the cap is lost.</summary>
    public const float MaxHoldForTrickSeconds = 12f;

    /// <summary>Test seam.</summary>
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    private DateTime _trickAt = DateTime.MinValue;
    private bool _familiarActed;
    private DateTime _holdingSince = DateTime.MinValue;

    /// <summary>The colour of the Trick being answered; None when not waiting.</summary>
    public InstinctAffinity PetAffinity { get; private set; } = InstinctAffinity.None;

    /// <summary>A Trick went out, is unanswered, and its window is still open.</summary>
    public bool IsAwaitingAnswer =>
        PetAffinity != InstinctAffinity.None && SecondsSinceTrick < AnswerDeadlineSeconds;

    public InstinctAffinity AnswerAffinity =>
        IsAwaitingAnswer ? BSTActions.NextInCycle(PetAffinity) : InstinctAffinity.None;

    private float SecondsSinceTrick => _trickAt == DateTime.MinValue
        ? float.MaxValue
        : (float)(UtcNow() - _trickAt).TotalSeconds;

    /// <summary>The familiar has acted or the fallback delay has passed, with the window still open.</summary>
    public bool ReadyToAnswer =>
        IsAwaitingAnswer && (_familiarActed || SecondsSinceTrick >= FallbackAnswerSeconds);

    public void OnTrickDispatched(InstinctAffinity petAffinity)
    {
        PetAffinity = petAffinity;
        _trickAt = UtcNow();
        _familiarActed = false;
        _holdingSince = DateTime.MinValue;
    }

    /// <summary>An axe is ready but the Trick is not; true once it has waited <see cref="MaxHoldForTrickSeconds"/>.</summary>
    public bool HoldExpired()
    {
        var now = UtcNow();
        if (_holdingSince == DateTime.MinValue)
            _holdingSince = now;
        return (now - _holdingSince).TotalSeconds >= MaxHoldForTrickSeconds;
    }

    public void ClearHold() => _holdingSince = DateTime.MinValue;

    /// <summary>The familiar's action resolved. The caller filters out its auto-attacks.</summary>
    public void OnFamiliarAction()
    {
        if (IsAwaitingAnswer)
            _familiarActed = true;
    }

    public void OnAnswered()
    {
        PetAffinity = InstinctAffinity.None;
        _trickAt = DateTime.MinValue;
        _familiarActed = false;
    }

    public void Reset()
    {
        PetAffinity = InstinctAffinity.None;
        _trickAt = DateTime.MinValue;
        _familiarActed = false;
        _holdingSince = DateTime.MinValue;
    }

    public string Describe() => !IsAwaitingAnswer
        ? "no Trick pending"
        : $"{PetAffinity} Trick → answer {AnswerAffinity} " +
          (ReadyToAnswer ? "now" : "once the familiar acts") +
          $" ({AnswerDeadlineSeconds - SecondsSinceTrick:0.0}s left)";
}
