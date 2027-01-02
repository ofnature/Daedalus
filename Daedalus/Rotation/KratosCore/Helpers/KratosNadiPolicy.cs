namespace Daedalus.Rotation.KratosCore.Helpers;

/// <summary>The form a Perfect Balance GCD should take to build the intended Beast Chakra.</summary>
public enum MnkPbForm
{
    OpoOpo,
    Raptor,
    Coeurl,
}

/// <summary>
/// Picks the nadi a Perfect Balance window builds: 3 identical chakra give Lunar, 3 different give Solar,
/// and Phantom Rush needs both, so each window builds the missing one. With no nadi, Solar goes first.
/// </summary>
public static class KratosNadiPolicy
{
    /// <summary>True to build Solar (3 different forms), false for Lunar or Phantom Rush (3 Opo-opo).</summary>
    public static bool ShouldBuildSolar(bool hasLunarNadi, bool hasSolarNadi)
    {
        if (hasLunarNadi && hasSolarNadi) return false;
        if (hasLunarNadi) return true;
        if (hasSolarNadi) return false;
        return true;
    }

    /// <summary>Next form to press under Perfect Balance, given the nadi held and the chakra already built.</summary>
    public static MnkPbForm NextForm(
        bool hasLunarNadi,
        bool hasSolarNadi,
        bool hasOpoChakra,
        bool hasRaptorChakra,
        bool hasCoeurlChakra)
    {
        if (!ShouldBuildSolar(hasLunarNadi, hasSolarNadi))
            return MnkPbForm.OpoOpo;

        if (!hasOpoChakra) return MnkPbForm.OpoOpo;
        if (!hasRaptorChakra) return MnkPbForm.Raptor;
        return MnkPbForm.Coeurl;
    }
}
