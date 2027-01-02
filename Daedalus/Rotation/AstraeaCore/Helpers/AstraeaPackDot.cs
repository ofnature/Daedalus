namespace Daedalus.Rotation.AstraeaCore.Helpers;

/// <summary>
/// When Combust is worth a GCD in a pack that Gravity would hit instead. Gravity is about twice a Combust
/// tick at every rank, so Combust wins on a mob that lives past about 6.5 s per enemy Gravity would hit.
/// </summary>
public static class AstraeaPackDot
{
    /// <summary>Gravity divided by one Combust tick, times the 3 s tick: seconds of life per enemy hit.</summary>
    public const float SecondsPerEnemyHit = 6.5f;

    /// <summary>Every Combust rank lasts 30 s.</summary>
    public const float DotDurationSeconds = 30f;

    /// <summary>How long a mob must live for Combust to beat a Gravity hitting <paramref name="hits"/> enemies.</summary>
    public static float BreakEvenSeconds(int hits) => SecondsPerEnemyHit * hits;
}
