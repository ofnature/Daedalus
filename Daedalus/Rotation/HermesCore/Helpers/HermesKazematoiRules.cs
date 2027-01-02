using Daedalus.Services.Positional;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>Kazematoi finisher choice, as RSR's NIN_Reborn GeneralGCD.</summary>
internal static class HermesKazematoiRules
{
    // Armor Crush is the fallback while Kazematoi is below this.
    public const int ArmorCrushFallbackThreshold = 4;

    public static bool ShouldBuildWithArmorCrush(int kazematoi) => kazematoi == 0;

    public static bool ShouldSpendWithAeolian(int kazematoi) => kazematoi > 0;

    public static bool ShouldFallbackArmorCrush(int kazematoi) => kazematoi < ArmorCrushFallbackThreshold;

    /// <summary>Positional for the finisher after Gust Slash.</summary>
    public static PositionalType? GetFinisherPositional(int kazematoi)
    {
        if (ShouldBuildWithArmorCrush(kazematoi))
            return PositionalType.Flank;
        if (ShouldSpendWithAeolian(kazematoi))
            return PositionalType.Rear;
        return null;
    }
}
