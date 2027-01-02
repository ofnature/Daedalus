using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public interface IPartyHelper : ISpikeTargetSource
{
    /// <summary>Includes the player; Trust NPCs count when PartyList is empty.</summary>
    int GetPartySize(IPlayerCharacter player, bool includeDead = true);

    IBattleChara? FindTankInParty(IPlayerCharacter player);

    IBattleChara? FindLowestHpPartyMember(IPlayerCharacter player, int healAmount = 0);

    IBattleChara? FindDeadPartyMemberNeedingRaise(IPlayerCharacter player, bool includeAlliance = false);

    /// <summary>Ignores raise range; null when nobody is down.</summary>
    float? DistanceToNearestDeadPartyMember(IPlayerCharacter player);

    /// <summary>Any dead ally carrying an Occult resurrection block, whatever the range.</summary>
    bool AnyDeadAllyResurrectionBlocked(IPlayerCharacter player);

    (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics(IPlayerCharacter player);

    (IBattleChara? target, int count, List<uint> targetIds) FindBestCureIIITarget(IPlayerCharacter player, int healAmount);

    (int count, bool anyHaveRegen, List<(uint entityId, string name)> allTargets, int averageMissingHp)
        CountPartyMembersNeedingAoEHeal(IPlayerCharacter player, int healAmount);

    IBattleChara? FindRegenTarget(IPlayerCharacter player, float tankHpThreshold, float nonTankHpThreshold, float regenRefreshThreshold);

    bool NeedsRegen(IBattleChara target, float hpThreshold, float refreshThreshold);

    /// <summary>Weighted triage by damage intake; healAmount is the minimum missing HP to consider.</summary>
    IBattleChara? FindMostEndangeredPartyMember(
        IPlayerCharacter player,
        IDamageIntakeService damageIntakeService,
        int healAmount = 0,
        IDamageTrendService? damageTrendService = null,
        IShieldTrackingService? shieldTrackingService = null);

    /// <summary>Centered on the player; hpThreshold is a fraction (0.99 = below 99%).</summary>
    int CountInjuredInAoERange(IPlayerCharacter player, float radius, float hpThreshold);

    /// <summary>Living members only.</summary>
    IEnumerable<IBattleChara> GetPartyMembers(IPlayerCharacter player);
}
