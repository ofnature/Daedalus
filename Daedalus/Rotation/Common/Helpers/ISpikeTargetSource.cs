using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Party-helper surface the shared healer helpers use, so they also work against mocks.</summary>
public interface ISpikeTargetSource
{
    IEnumerable<IBattleChara> GetAllPartyMembers(IPlayerCharacter player, bool includeDead = false);

    float GetHpPercent(IBattleChara target);

    IBattleChara? FindMostEndangeredPartyMember(
        IPlayerCharacter player,
        IDamageIntakeService damageIntakeService,
        int healAmount = 0,
        IDamageTrendService? damageTrendService = null,
        IShieldTrackingService? shieldTrackingService = null,
        float rangeSquared = 900f);
}
