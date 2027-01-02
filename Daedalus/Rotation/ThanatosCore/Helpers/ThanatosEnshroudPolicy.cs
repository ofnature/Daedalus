using Daedalus.Services.Content;

namespace Daedalus.Rotation.ThanatosCore.Helpers;

internal static class ThanatosEnshroudPolicy
{
    /// <summary>
    /// True when Enshroud should be skipped because every target is about to die. Trials and raids are
    /// never gated; a threshold of 0 disables the gate.
    /// </summary>
    /// <param name="bestTargetHpFraction">HP fraction (0-1) of the healthiest enemy in range; 1 when unknown.</param>
    /// <param name="thresholdPercent">Percent, e.g. 5 = 5%.</param>
    public static bool ShouldSkipForLowHp(EffectiveDutyProfile profile, float bestTargetHpFraction, float thresholdPercent)
    {
        if (thresholdPercent <= 0f)
            return false;

        if (profile is EffectiveDutyProfile.Trial or EffectiveDutyProfile.Raid or EffectiveDutyProfile.HighEndRaid)
            return false;

        return bestTargetHpFraction * 100f < thresholdPercent;
    }
}
