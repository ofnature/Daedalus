using System;
using Moq;
using Daedalus.Services;
using Daedalus.Services.Prediction;
using Xunit;

namespace Daedalus.Tests.Services.Prediction;

public class DamageIntakeServiceTests
{
    #region RecordDamage Tests

    [Fact]
    public void RecordDamage_PositiveAmount_RecordsDamage()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, 1000);

        var intake = service.GetRecentDamageIntake(1, 5f);
        Assert.Equal(1000, intake);
    }

    [Fact]
    public void RecordDamage_ZeroAmount_DoesNotRecord()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, 0);

        var intake = service.GetRecentDamageIntake(1, 5f);
        Assert.Equal(0, intake);
    }

    [Fact]
    public void RecordDamage_NegativeAmount_DoesNotRecord()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, -500);

        var intake = service.GetRecentDamageIntake(1, 5f);
        Assert.Equal(0, intake);
    }

    [Fact]
    public void RecordDamage_MultipleDamageEvents_AccumulatesTotal()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, 1000);
        service.RecordDamage(1, 500);
        service.RecordDamage(1, 250);

        var intake = service.GetRecentDamageIntake(1, 5f);
        Assert.Equal(1750, intake);
    }

    [Fact]
    public void RecordDamage_DifferentEntities_TrackedSeparately()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, 1000);
        service.RecordDamage(2, 500);

        Assert.Equal(1000, service.GetRecentDamageIntake(1, 5f));
        Assert.Equal(500, service.GetRecentDamageIntake(2, 5f));
    }

    #endregion

    #region GetRecentDamageIntake Tests

    [Fact]
    public void GetRecentDamageIntake_NoRecords_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        var intake = service.GetRecentDamageIntake(999, 5f);

        Assert.Equal(0, intake);
    }

    [Fact]
    public void GetRecentDamageIntake_WithinWindow_ReturnsTotal()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 1000);
        service.RecordDamage(1, 500);

        var intake = service.GetRecentDamageIntake(1, 5f);

        Assert.Equal(1500, intake);
    }

    #endregion

    #region GetDamageRate Tests

    [Fact]
    public void GetDamageRate_NoDamage_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        var rate = service.GetDamageRate(1, 5f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetDamageRate_WithDamage_ReturnsDamagePerSecond()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 5000);

        // 5000 damage over a 5 second window is 1000 DPS.
        var rate = service.GetDamageRate(1, 5f);

        Assert.Equal(1000f, rate);
    }

    [Fact]
    public void GetDamageRate_ZeroWindow_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 5000);

        var rate = service.GetDamageRate(1, 0f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetDamageRate_NegativeWindow_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 5000);

        var rate = service.GetDamageRate(1, -5f);

        Assert.Equal(0f, rate);
    }

    #endregion

    #region GetPartyDamageIntake Tests

    [Fact]
    public void GetPartyDamageIntake_NoDamage_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        var total = service.GetPartyDamageIntake(5f);

        Assert.Equal(0, total);
    }

    [Fact]
    public void GetPartyDamageIntake_MultipleEntities_ReturnsSumOfAll()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 1000);
        service.RecordDamage(2, 500);
        service.RecordDamage(3, 250);

        var total = service.GetPartyDamageIntake(5f);

        Assert.Equal(1750, total);
    }

    #endregion

    #region GetPartyDamageRate Tests

    [Fact]
    public void GetPartyDamageRate_NoDamage_ReturnsZero()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        var rate = service.GetPartyDamageRate(5f);

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void GetPartyDamageRate_WithDamage_ReturnsPartyDps()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 2500);
        service.RecordDamage(2, 2500);

        // 5000 total damage over a 5 second window is 1000 party DPS.
        var rate = service.GetPartyDamageRate(5f);

        Assert.Equal(1000f, rate);
    }

    #endregion

    #region Clear Tests

    [Fact]
    public void Clear_RemovesAllRecords()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 1000);
        service.RecordDamage(2, 500);

        service.Clear();

        Assert.Equal(0, service.GetRecentDamageIntake(1, 5f));
        Assert.Equal(0, service.GetRecentDamageIntake(2, 5f));
        Assert.Equal(0, service.GetPartyDamageIntake(5f));
    }

    [Fact]
    public void ClearEntity_RemovesOnlySpecificEntity()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);
        service.RecordDamage(1, 1000);
        service.RecordDamage(2, 500);

        service.ClearEntity(1);

        Assert.Equal(0, service.GetRecentDamageIntake(1, 5f));
        Assert.Equal(500, service.GetRecentDamageIntake(2, 5f));
    }

    #endregion

    #region Event Integration Tests

    [Fact]
    public void OnDamageReceived_RecordsDamageFromEvent()
    {
        var combatEventService = new Mock<ICombatEventService>();
        Action<uint, int>? damageHandler = null;

        combatEventService.SetupAdd(x => x.OnDamageReceived += It.IsAny<Action<uint, int>>())
            .Callback<Action<uint, int>>(handler => damageHandler = handler);

        var service = new DamageIntakeService(combatEventService.Object);

        damageHandler?.Invoke(1, 1500);

        var intake = service.GetRecentDamageIntake(1, 5f);
        Assert.Equal(1500, intake);
    }

    [Fact]
    public void Dispose_UnsubscribesFromEvents()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.Dispose();

        combatEventService.VerifyRemove(
            x => x.OnDamageReceived -= It.IsAny<Action<uint, int>>(),
            Times.Once);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void RecordDamage_LargeAmount_HandlesCorrectly()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        service.RecordDamage(1, 50000);

        Assert.Equal(50000, service.GetRecentDamageIntake(1, 5f));
    }

    [Fact]
    public void RecordDamage_ManyRecords_HandlesMaxEntriesLimit()
    {
        var combatEventService = new Mock<ICombatEventService>();
        var service = new DamageIntakeService(combatEventService.Object);

        // More than MaxEntriesPerEntity (100).
        for (var i = 0; i < 150; i++)
        {
            service.RecordDamage(1, 100);
        }

        // Only the latest 100 entries are kept: 10000, not 15000.
        var intake = service.GetRecentDamageIntake(1, 60f); // Large window to get all
        Assert.Equal(10000, intake);
    }

    #endregion
}
