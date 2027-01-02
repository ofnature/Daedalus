namespace Daedalus.Rotation.EchidnaCore.Helpers;

/// <summary>
/// Reawaken entry gate: Swiftscaled and Hunter's Instinct must outlast the burst. Not gated on Noxious Gnash,
/// which is per target and reads 0 after a swap in a pack, blocking the burst and overcapping Serpent's Offering.
/// </summary>
public static class EchidnaReawakenPolicy
{
    /// <summary>Covers the Reawaken window as shortened by Swiftscaled.</summary>
    public const float MinBuffSeconds = 10f;

    public static bool BuffsReadyForReawaken(
        bool hasHuntersInstinct,
        float huntersInstinctRemaining,
        bool hasSwiftscaled,
        float swiftscaledRemaining,
        float minBuffSeconds = MinBuffSeconds)
    {
        if (!hasHuntersInstinct || huntersInstinctRemaining < minBuffSeconds)
            return false;
        if (!hasSwiftscaled || swiftscaledRemaining < minBuffSeconds)
            return false;
        return true;
    }
}
