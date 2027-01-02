namespace Daedalus.Services.Occult;

/// <summary>
/// Matches the game's <c>DynamicEventState</c> byte values; do not renumber.
/// </summary>
public enum CriticalEncounterStage : byte
{
    Inactive = 0,

    /// <summary>The only stage that can still be joined.</summary>
    Register = 1,

    /// <summary>Registration closed, fight about to start.</summary>
    Warmup = 2,

    Battle = 3,
}

/// <summary>
/// A live Critical Encounter, read from the Occult director's dynamic-event container.
/// </summary>
/// <param name="SecondsLeft">Seconds left in the current stage.</param>
/// <param name="MaxParticipants">0 when the game did not report a cap.</param>
/// <param name="Progress">0 outside Battle.</param>
public readonly record struct CriticalEncounterState(
    string Name,
    CriticalEncounterStage Stage,
    uint SecondsLeft,
    byte Participants,
    byte MaxParticipants,
    byte Progress,
    int StartTimestamp = 0)
{
    /// <summary>
    /// Longer than any real CE stage; a bigger value is not a countdown.
    /// </summary>
    internal const uint MaxPlausibleSeconds = 3600;

    /// <summary>
    /// <c>SecondsLeft</c> reads 0 during Register, so then the countdown is the gap to
    /// <c>StartTimestamp</c>, the Unix second the battle begins. Implausible values show no timer.
    /// </summary>
    internal static uint ResolveSecondsLeft(uint secondsLeft, int startTimestamp, long nowUnix)
    {
        if (secondsLeft > 0)
            return secondsLeft <= MaxPlausibleSeconds ? secondsLeft : 0;

        if (startTimestamp <= 0)
            return 0;

        var untilStart = startTimestamp - nowUnix;
        return untilStart > 0 && untilStart <= MaxPlausibleSeconds ? (uint)untilStart : 0;
    }

    public bool CanJoin => Stage == CriticalEncounterStage.Register;

    public bool IsSealed => Stage is CriticalEncounterStage.Warmup or CriticalEncounterStage.Battle;

    public string StageLabel => Stage switch
    {
        CriticalEncounterStage.Register => "JOIN NOW",
        CriticalEncounterStage.Warmup => "starting",
        CriticalEncounterStage.Battle => "in progress",
        _ => "inactive",
    };

    /// <summary>m:ss, or empty when there is no timer.</summary>
    public string TimeLeftLabel => SecondsLeft == 0
        ? string.Empty
        : $"{SecondsLeft / 60}:{SecondsLeft % 60:D2}";

    /// <summary>"12/32" with a known cap, "12" without, empty when nobody is in.</summary>
    public string ParticipantsLabel => Participants == 0 && MaxParticipants == 0
        ? string.Empty
        : MaxParticipants > 0
            ? $"{Participants}/{MaxParticipants}"
            : Participants.ToString();
}
