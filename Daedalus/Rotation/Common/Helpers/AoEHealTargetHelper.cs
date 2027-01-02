using Daedalus.Config;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>With auto-adjust on, parties of 4 or fewer need 2 AoE heal targets and parties of 8 or more need 3.</summary>
public static class AoEHealTargetHelper
{
    public const int DungeonPartySizeMax = 4;
    public const int RaidPartySizeMin = 8;
    public const int DungeonMinTargets = 2;
    public const int RaidMinTargets = 3;

    public static int GetEffectiveMinTargets(HealingConfig healing, int partySize)
    {
        if (!healing.AutoAdjustAoEHealMinTargetsByPartySize)
            return healing.AoEHealMinTargets;

        return partySize switch
        {
            <= DungeonPartySizeMax => DungeonMinTargets,
            >= RaidPartySizeMin => RaidMinTargets,
            _ => healing.AoEHealMinTargets,
        };
    }
}
