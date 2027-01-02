using System;
using Daedalus.Config;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace Daedalus.Rotation.AsclepiusCore.Helpers;

/// <summary>AoE heal metrics for the Sage handlers.</summary>
public static class AsclepiusPartyMetrics
{
    /// <summary>Priority of AoE heals in an AoE emergency: after the emergency Swiftcast (4), before single-target triage (10).</summary>
    public const int AoEEmergencyPriority = 5;

    public static (float avgHpPercent, float lowestHpPercent, int injuredCount) GetAoEHealMetrics(
        IPartyHelper partyHelper,
        IPlayerCharacter player)
    {
        if (partyHelper is AsclepiusPartyHelper sageParty)
            return sageParty.GetAoEHealMetrics(player);

        return partyHelper.CalculatePartyHealthMetrics(player);
    }

    public static bool IsAoEEmergency(IPartyHelper partyHelper, IPlayerCharacter player, HealingConfig healing) =>
        AoEEmergencyHelper.IsAoEEmergency(partyHelper, player, healing);
}
