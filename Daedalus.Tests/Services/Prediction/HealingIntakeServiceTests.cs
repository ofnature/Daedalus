using System;
using Moq;
using Daedalus.Services;
using Daedalus.Services.Prediction;
using Xunit;

namespace Daedalus.Tests.Services.Prediction;

public class HealingIntakeServiceTests
{
    #region RecordHealing Tests

    [Fact]
    public void RecordHealing_PositiveAmount_RecordsHealing()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, 1000);

        var intake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(1000, intake);
    }

    [Fact]
    public void RecordHealing_ZeroAmount_DoesNotRecord()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, 0);

        var intake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(0, intake);
    }

    [Fact]
    public void RecordHealing_NegativeAmount_DoesNotRecord()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, -500);

        var intake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(0, intake);
    }

    [Fact]
    public void RecordHealing_MultipleHealingEvents_AccumulatesTotal()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, 1000);
        service.RecordHealing(1, 500);
        service.RecordHealing(1, 250);

        var intake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(1750, intake);
    }

    [Fact]
    public void RecordHealing_DifferentEntities_TrackedSeparately()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, 1000);
        service.RecordHealing(2, 500);

        Assert.Equal(1000, service.GetRecentHealingIntake(1, 5f));
        Assert.Equal(500, service.GetRecentHealingIntake(2, 5f));
    }

    #endregion

    #region GetRecentHealingIntake Tests

    [Fact]
    public void GetRecentHealingIntake_NoRecords_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        var intake = service.GetRecentHealingIntake(999, 5f);

        Assert.Equal(0, intake);
    }

    [Fact]
    public void GetRecentHealingIntake_WithinWindow_ReturnsTotal()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 1000);
        service.RecordHealing(1, 500);

        var intake = service.GetRecentHealingIntake(1, 5f);

        Assert.Equal(1500, intake);
    }

    #endregion

    #region GetHealingRate Tests

    [Fact]
    public void GetHealingRate_NoHealing_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        var rate = service.GetHealingRate(1, 5f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetHealingRate_WithHealing_ReturnsHealingPerSecond()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 5000);

        // 5000 healing over a 5 second window is 1000 HPS.
        var rate = service.GetHealingRate(1, 5f);

        Assert.Equal(1000f, rate);
    }

    [Fact]
    public void GetHealingRate_ZeroWindow_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 5000);

        var rate = service.GetHealingRate(1, 0f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetHealingRate_NegativeWindow_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 5000);

        var rate = service.GetHealingRate(1, -5f);

        Assert.Equal(0f, rate);
    }

    #endregion

    #region GetPartyHealingIntake Tests

    [Fact]
    public void GetPartyHealingIntake_NoHealing_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        var total = service.GetPartyHealingIntake(5f);

        Assert.Equal(0, total);
    }

    [Fact]
    public void GetPartyHealingIntake_MultipleEntities_ReturnsSumOfAll()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 1000);
        service.RecordHealing(2, 500);
        service.RecordHealing(3, 250);

        var total = service.GetPartyHealingIntake(5f);

        Assert.Equal(1750, total);
    }

    #endregion

    #region GetPartyHealingRate Tests

    [Fact]
    public void GetPartyHealingRate_NoHealing_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        var rate = service.GetPartyHealingRate(5f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetPartyHealingRate_WithHealing_ReturnsPartyHps()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 2500);
        service.RecordHealing(2, 2500);

        // 5000 total healing over a 5 second window is 1000 party HPS.
        var rate = service.GetPartyHealingRate(5f);

        Assert.Equal(1000f, rate);
    }

    #endregion

    #region Clear Tests

    [Fact]
    public void Clear_RemovesAllRecords()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 1000);
        service.RecordHealing(2, 500);

        service.Clear();

        Assert.Equal(0, service.GetRecentHealingIntake(1, 5f));
        Assert.Equal(0, service.GetRecentHealingIntake(2, 5f));
        Assert.Equal(0, service.GetPartyHealingIntake(5f));
    }

    [Fact]
    public void ClearEntity_RemovesOnlySpecificEntity()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);
        service.RecordHealing(1, 1000);
        service.RecordHealing(2, 500);

        service.ClearEntity(1);

        Assert.Equal(0, service.GetRecentHealingIntake(1, 5f));
        Assert.Equal(500, service.GetRecentHealingIntake(2, 5f));
    }

    #endregion

    #region Event Integration Tests

    [Fact]
    public void OnAnyHealReceived_RecordsHealingFromEvent()
    {
        var combatEventService = new Mock<ICombatEventService>();
        Action<uint, uint, int>? healHandler = null;

        combatEventService.SetupAdd(x => x.OnAnyHealReceived += It.IsAny<Action<uint, uint, int>>())
            .Callback<Action<uint, uint, int>>(handler => healHandler = handler);

        var service = new HealingIntakeService(combatEventService.Object);

        // (healerId, targetId, amount)
        healHandler?.Invoke(100, 1, 1500);

        var intake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(1500, intake);
    }

    [Fact]
    public void OnAnyHealReceived_TracksHealingByTarget_NotByHealer()
    {
        var combatEventService = new Mock<ICombatEventService>();
        Action<uint, uint, int>? healHandler = null;

        combatEventService.SetupAdd(x => x.OnAnyHealReceived += It.IsAny<Action<uint, uint, int>>())
            .Callback<Action<uint, uint, int>>(handler => healHandler = handler);

        var service = new HealingIntakeService(combatEventService.Object);

        healHandler?.Invoke(100, 1, 1000); // Healer 100 heals target 1
        healHandler?.Invoke(200, 1, 500);  // Healer 200 heals target 1

        var targetIntake = service.GetRecentHealingIntake(1, 5f);
        Assert.Equal(1500, targetIntake);

        // Healing is tracked by target, so healers have no records.
        Assert.Equal(0, service.GetRecentHealingIntake(100, 5f));
        Assert.Equal(0, service.GetRecentHealingIntake(200, 5f));
    }

    [Fact]
    public void Dispose_UnsubscribesFromEvents()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.Dispose();

        combatEventService.VerifyRemove(
            x => x.OnAnyHealReceived -= It.IsAny<Action<uint, uint, int>>(),
            Times.Once);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void RecordHealing_LargeAmount_HandlesCorrectly()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        service.RecordHealing(1, 50000);

        Assert.Equal(50000, service.GetRecentHealingIntake(1, 5f));
    }

    [Fact]
    public void RecordHealing_ManyRecords_HandlesMaxEntriesLimit()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new HealingIntakeService(combatEventService.Object);

        // More than MaxEntriesPerEntity (100).
        for (var i = 0; i < 150; i++)
        {
            service.RecordHealing(1, 100);
        }

        // Only the latest 100 entries are kept: 10000, not 15000.
        var intake = service.GetRecentHealingIntake(1, 60f); // Large window to get all
        Assert.Equal(10000, intake);
    }

    #endregion
}
