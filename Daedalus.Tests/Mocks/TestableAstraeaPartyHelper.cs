using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Config;
using Daedalus.Rotation.AstraeaCore.Helpers;
using Daedalus.Services;
using Daedalus.Services.Prediction;

namespace Daedalus.Tests.Mocks;

/// <summary>Returns a fixed party from GetAllPartyMembers; needs AstraeaPartyHelper to stay unsealed.</summary>
public sealed class TestableAstraeaPartyHelper : AstraeaPartyHelper
{
    private readonly List<IBattleChara> _members;

    public TestableAstraeaPartyHelper(IEnumerable<IBattleChara> members, Configuration? config = null)
        : base(
            // A bare Mock<IObjectTable> returns a null enumerator, which throws in any code that iterates it.
            MockBuilders.CreateMockObjectTable().Object,
            new Mock<IPartyList>().Object,
            CreateHpPredictionService(),
            config ?? new Configuration(),
            new AstraeaStatusHelper())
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

        combatEventsMock.SetupAdd(x => x.OnLocalPlayerHealLanded += It.IsAny<Action<uint>>());
        combatEventsMock.SetupRemove(x => x.OnLocalPlayerHealLanded -= It.IsAny<Action<uint>>());

        combatEventsMock.Setup(x => x.GetShadowHp(It.IsAny<uint>(), It.IsAny<uint>()))
            .Returns((uint _, uint hp) => hp);

        return new HpPredictionService(combatEventsMock.Object, new Configuration());
    }
}
