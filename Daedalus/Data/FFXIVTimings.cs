namespace Daedalus.Data;

/// <summary>FFXIV combat timing constants, in seconds.</summary>
public static class FFXIVTimings
{
    public const float GcdBase = 2.5f;

    public const float GcdMinimum = 1.5f;

    public const float AnimationLockBase = 0.7f;

    public const float AnimationLockInstant = 0.1f;

    /// <summary>Window before the GCD ends in which actions can be queued.</summary>
    public const float QueueWindow = 0.5f;

    /// <summary>~30Hz.</summary>
    public const float ServerTickRate = 0.033f;

    public const float LatencyEstimate = 0.075f;

    /// <summary>Typical delay from cast completion to effect application.</summary>
    public const float ActionEffectDelay = 0.6f;

    /// <summary>Time available for one oGCD after an instant GCD.</summary>
    public const float SingleWeaveWindow = 0.7f;

    /// <summary>Shortest GCD that fits a safe double weave.</summary>
    public const float DoubleWeaveThreshold = 2.1f;

    /// <summary>An oGCD is skipped if GcdRemaining &lt; AnimationLock + this.</summary>
    public const float ClipPreventionBuffer = 0.1f;

    /// <summary>Time from cast completion to the HP change being visible.</summary>
    public const float HealEffectDelay = 0.5f;

    /// <summary>DoT/HoT tick interval.</summary>
    public const float RegenTickRate = 3.0f;

    /// <summary>Wait after casting a heal before the next heal decision.</summary>
    public const float HealProtectionWindow = 1.0f;

    /// <summary>Timeout for a pending heal whose effect never lands (e.g. an interrupted cast).</summary>
    public const float HpPredictionTimeoutSeconds = 2.0f;

    /// <summary>Seconds between repeated error log messages.</summary>
    public const int ErrorThrottleSeconds = 10;

    /// <summary>Squared distance above which the player counts as moving.</summary>
    public const float MovementThresholdSquared = 0.001f;
}
