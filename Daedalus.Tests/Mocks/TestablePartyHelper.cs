using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Config;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Services;
using Daedalus.Services.Prediction;

namespace Daedalus.Tests.Mocks;

/// <summary>Returns a fixed party from GetAllPartyMembers; needs PartyHelper to stay unsealed.</summary>
public sealed class TestableApolloPartyHelper : PartyHelper
{
    private readonly List<IBattleChara> _members;

    public TestableApolloPartyHelper(IEnumerable<IBattleChara> members, Configuration? config = null)
        : base(
            new Mock<IObjectTable>().Object,
            new Mock<IPartyList>().Object,
            CreateHpPredictionService(),
            config ?? new Configuration())
    {
        _members = members.ToList();
    }

    public override IEnumerable<IBattleChara> GetAllPartyMembers(
        IPlayerCharacter player, bool includeDead = false)
    {
        // includeDead is ignored so tests exercise the callers' own dead-member guards.
        return _members;
    }

    private static HpPredictionService CreateHpPredictionService()
    {
        var combatEventsMock = new Mock<ICombatEventService>();

        // So the constructor's event subscription does not throw.
        combatEventsMock.SetupAdd(x => x.OnLocalPlayerHealLanded += It.IsAny<Action<uint>>());
        combatEventsMock.SetupRemove(x => x.OnLocalPlayerHealLanded -= It.IsAny<Action<uint>>());

        // Shadow HP = current HP.
        combatEventsMock.Setup(x => x.GetShadowHp(It.IsAny<uint>(), It.IsAny<uint>()))
            .Returns((uint _, uint hp) => hp);

        return new HpPredictionService(combatEventsMock.Object, new Configuration());
    }
}
