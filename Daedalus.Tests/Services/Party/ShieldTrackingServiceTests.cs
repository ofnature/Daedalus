using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Models;
using Daedalus.Services.Party;
using Xunit;

namespace Daedalus.Tests.Services.Party;

/// <summary>The mocked party list is empty, so Update() leaves every dictionary empty.</summary>
public class ShieldTrackingServiceTests
{
    private static ShieldTrackingService CreateService()
    {
        var objectTable = new Mock<IObjectTable>();
        objectTable.Setup(x => x.LocalPlayer).Returns((IPlayerCharacter?)null);

        var partyList = new Mock<IPartyList>();
        partyList.Setup(x => x.Length).Returns(0);
        partyList.Setup(x => x.GetEnumerator())
                 .Returns(Enumerable.Empty<IPartyMember>().GetEnumerator());

        var log = new Mock<IPluginLog>();

        return new ShieldTrackingService(objectTable.Object, partyList.Object, log.Object);
    }

    [Fact]
    public void GetShields_UnknownTarget_ReturnsEmptyList()
    {
        var service = CreateService();

        var result = service.GetShields(99u);

        Assert.Empty(result);
    }

    [Fact]
    public void GetMitigations_UnknownTarget_ReturnsEmptyList()
    {
        var service = CreateService();

        var result = service.GetMitigations(99u);

        Assert.Empty(result);
    }

    [Fact]
    public void GetTotalShieldValue_UnknownTarget_ReturnsZero()
    {
        var service = CreateService();

        var result = service.GetTotalShieldValue(99u);

        Assert.Equal(0, result);
    }

    [Fact]
    public void GetCombinedMitigation_UnknownTarget_ReturnsZero()
    {
        var service = CreateService();

        var result = service.GetCombinedMitigation(99u);

        Assert.Equal(0f, result);
    }

    [Fact]
    public void HasAnyShield_UnknownTarget_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.HasAnyShield(99u);

        Assert.False(result);
    }

    [Fact]
    public void HasShield_UnknownTarget_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.HasShield(99u, ShieldStatusIds.DivineBenison);

        Assert.False(result);
    }

    [Fact]
    public void HasAnyMitigation_UnknownTarget_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.HasAnyMitigation(99u);

        Assert.False(result);
    }

    [Fact]
    public void IsInvulnerable_UnknownTarget_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.IsInvulnerable(99u);

        Assert.False(result);
    }

    [Fact]
    public void GetEffectiveHp_UnknownTarget_ReturnsCurrentHp()
    {
        var service = CreateService();

        var result = service.GetEffectiveHp(99u, 50000u);

        Assert.Equal(50000u, result);
    }

    [Fact]
    public void GetEffectiveHpWithPending_UnknownTarget_ReturnsCurrentHpPlusPending()
    {
        var service = CreateService();

        var result = service.GetEffectiveHpWithPending(99u, 1000u, 500);

        Assert.Equal(1500u, result);
    }

    [Fact]
    public void GetEffectiveHpWithPending_NegativePending_ClampsToZero()
    {
        var service = CreateService();

        // 100 + (-200) clamps to 0.
        var result = service.GetEffectiveHpWithPending(99u, 100u, -200);

        Assert.Equal(0u, result);
    }

    [Fact]
    public void GetAllShields_EmptyState_ReturnsEmptyDictionary()
    {
        var service = CreateService();

        var result = service.GetAllShields();

        Assert.Empty(result);
    }

    [Fact]
    public void GetAllMitigations_EmptyState_ReturnsEmptyDictionary()
    {
        var service = CreateService();

        var result = service.GetAllMitigations();

        Assert.Empty(result);
    }

    [Fact]
    public void Clear_AlreadyEmpty_DoesNotThrow()
    {
        var service = CreateService();

        var ex = Record.Exception(() => service.Clear());
        Assert.Null(ex);
    }

    [Fact]
    public void Update_NoPartyNoLocalPlayer_LeavesStateEmpty()
    {
        var service = CreateService();

        service.Update();

        Assert.Empty(service.GetAllShields());
        Assert.Empty(service.GetAllMitigations());
    }

    [Fact]
    public void MultiplicativeMitigationFormula_Math_IsCorrect()
    {
        // 20% and 30% stack multiplicatively: 1 - (0.80 * 0.70) = 0.44.
        var rampart  = MitigationValues.GetMitigationPercent(MitigationStatusIds.Rampart);   // 0.20
        var sentinel = MitigationValues.GetMitigationPercent(MitigationStatusIds.Sentinel);  // 0.30
        var combined = 1f - (1f - rampart) * (1f - sentinel);
        Assert.Equal(0.44f, combined, precision: 5);
    }

    [Fact]
    public void MitigationValues_GetMitigationPercent_Rampart_ReturnsPointTwo()
    {
        var result = MitigationValues.GetMitigationPercent(MitigationStatusIds.Rampart);
        Assert.Equal(0.20f, result, precision: 5);
    }

    [Fact]
    public void MitigationValues_GetMitigationPercent_UnknownStatus_ReturnsZero()
    {
        var result = MitigationValues.GetMitigationPercent(999999u);
        Assert.Equal(0f, result);
    }

    [Fact]
    public void MitigationValues_GetMitigationPercent_HallowedGround_ReturnsOne()
    {
        var result = MitigationValues.GetMitigationPercent(MitigationStatusIds.HallowedGround);
        Assert.Equal(1.00f, result, precision: 5);
    }
}
