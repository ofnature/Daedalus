using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Tests.Rotation.Common.Helpers;

/// <summary>
/// Covers the pure status-id predicate; StatusList cannot be mocked.
/// </summary>
public class HealerPartyHelperTests
{
    [Theory]
    [InlineData(82u, "Hallowed Ground (PLD invuln)")]
    [InlineData(409u, "Holmgang (WAR invuln)")]
    [InlineData(810u, "Living Dead (DRK invuln)")]
    [InlineData(1836u, "Superbolide (GNB invuln)")]
    [InlineData(1220u, "Excogitation (SCH delayed heal)")]
    [InlineData(2685u, "Catharsis of Corundum (GNB delayed heal)")]
    public void IsNoHealStatusId_RecognizedStatuses_ReturnsTrue(uint statusId, string description)
    {
        Assert.True(HealerPartyHelper.IsNoHealStatusId(statusId),
            $"Expected {description} (ID {statusId}) to be flagged as a NoHeal status");
    }

    [Theory]
    [InlineData(0u)]                  // no status
    [InlineData(148u)]                 // Raise — raise target, not invuln
    [InlineData(2656u)]                // Transcendent — handled separately (HasTranscendent)
    [InlineData(1174u)]                // Divine Veil — PLD shield, still allow heals
    [InlineData(1191u)]                // Stoneskin — old shield, still allow heals
    [InlineData(86u)]                  // Dia (WHM DoT — wrong direction entirely)
    public void IsNoHealStatusId_UnrelatedStatuses_ReturnsFalse(uint statusId)
    {
        Assert.False(HealerPartyHelper.IsNoHealStatusId(statusId));
    }

    [Fact]
    public void IsNoHealStatusId_BoundariesAroundHallowedGround()
    {
        // Neighbours of Hallowed Ground (82).
        Assert.False(HealerPartyHelper.IsNoHealStatusId(81u));
        Assert.True(HealerPartyHelper.IsNoHealStatusId(82u));
        Assert.False(HealerPartyHelper.IsNoHealStatusId(83u));
    }

    [Fact]
    public void IsNoHealStatusId_WalkingDead_NotInList()
    {
        // Living Dead (810) becomes Walking Dead (811), during which the DRK must be healed to full.
        Assert.True(HealerPartyHelper.IsNoHealStatusId(810u));
        Assert.False(HealerPartyHelper.IsNoHealStatusId(811u));
    }
}
