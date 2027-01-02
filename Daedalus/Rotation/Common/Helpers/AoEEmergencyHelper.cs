using System;
using Daedalus.Config;
using Daedalus.Rotation.ApolloCore.Helpers;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>True when enough living members are at or below the GCD emergency threshold that every healer should AoE heal.</summary>
// Reads raw HP with no prediction, so a co-healer's heal in flight does not cancel the emergency.
// While true, AoE heal handlers skip their target and co-healer gates and force the AoE reservation.
public static class AoEEmergencyHelper
{
    public static bool IsAoEEmergency(IPartyHelper partyHelper, IPlayerCharacter player, HealingConfig healing) =>
        IsAoEEmergency(partyHelper.GetAllPartyMembers(player), partyHelper.GetPartySize(player), healing);

    public static bool IsAoEEmergency(BasePartyHelper partyHelper, IPlayerCharacter player, HealingConfig healing) =>
        IsAoEEmergency(partyHelper.GetAllPartyMembers(player), partyHelper.GetPartySize(player), healing);

    public static bool IsAoEEmergency(
        System.Collections.Generic.IEnumerable<Dalamud.Game.ClientState.Objects.Types.IBattleChara> members,
        int partySize,
        HealingConfig healing)
    {
        if (!healing.ForceGroupHealsInEmergency)
            return false;

        var threshold = healing.GcdEmergencyThreshold;
        var critical = 0;
        foreach (var member in members)
        {
            if (member.CurrentHp == 0 || member.MaxHp == 0)
                continue;
            if ((float)member.CurrentHp / member.MaxHp <= threshold)
                critical++;
        }

        var required = Math.Max(2, AoEHealTargetHelper.GetEffectiveMinTargets(healing, partySize));
        return critical >= required;
    }
}
