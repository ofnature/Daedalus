using Daedalus.Data;

namespace Daedalus.Tests.Data;

/// <summary>The coordinated cooldown tables must hold the ids of the actions they name.</summary>
public class CoordinatedCooldownsTests
{
    [Fact]
    public void PartyMitigations_HoldDarkMissionaryAndHeartOfLight()
    {
        Assert.Contains(DRKActions.DarkMissionary.ActionId, CoordinatedCooldowns.PartyMitigations);
        Assert.Contains(GNBActions.HeartOfLight.ActionId, CoordinatedCooldowns.PartyMitigations);
        Assert.True(CoordinatedCooldowns.DefaultRecastTimes.ContainsKey(DRKActions.DarkMissionary.ActionId));
        Assert.True(CoordinatedCooldowns.DefaultRecastTimes.ContainsKey(GNBActions.HeartOfLight.ActionId));
    }

    [Fact]
    public void PartyMitigations_LeaveOutShadowedVigilAndTrajectory()
    {
        Assert.DoesNotContain(DRKActions.ShadowedVigil.ActionId, CoordinatedCooldowns.PartyMitigations);
        Assert.DoesNotContain(GNBActions.Trajectory.ActionId, CoordinatedCooldowns.PartyMitigations);
    }

    [Fact]
    public void ShadowedVigil_IsAPersonalDefensive()
    {
        Assert.Equal(ActionIds.ShadowedVigil, DRKActions.ShadowedVigil.ActionId);
        Assert.True(CoordinatedCooldowns.IsPersonalDefensive(DRKActions.ShadowedVigil.ActionId));
    }

    [Fact]
    public void PrimalWrath_IsNotAPersonalDefensive()
    {
        Assert.False(CoordinatedCooldowns.IsPersonalDefensive(WARActions.PrimalWrath.ActionId));
    }
}
