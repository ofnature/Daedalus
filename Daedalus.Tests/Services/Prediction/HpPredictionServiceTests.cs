using System;
using System.Collections.Generic;
using Moq;
using Daedalus.Services;
using Daedalus.Services.Prediction;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Services.Prediction;

public sealed class HpPredictionServiceTests : IDisposable
{
    private readonly Mock<ICombatEventService> _mockCombatEvent;
    private readonly Configuration _configuration;
    private readonly HpPredictionService _service;

    public HpPredictionServiceTests()
    {
        _mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        _configuration = MockBuilders.CreateDefaultConfiguration();
        // Off unless a test turns it on.
        _configuration.Healing.EnableCritVarianceReduction = false;
        _service = new HpPredictionService(_mockCombatEvent.Object, _configuration);
    }

    public void Dispose()
    {
        _service.Dispose();
    }

    #region Basic HP Prediction

    [Fact]
    public void GetPredictedHp_NoPendingHeals_ReturnsShadowHp()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        // The mock passes current HP through as shadow HP.
        Assert.Equal(currentHp, result);
    }

    [Fact]
    public void GetPredictedHp_WithPendingHeal_AddsAmount()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        _service.RegisterPendingHeal(entityId, healAmount);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(currentHp + (uint)healAmount, result);
    }

    [Fact]
    public void GetPredictedHp_ClampsAtMaxHp_NeverExceeds()
    {
        const uint entityId = 1;
        const uint currentHp = 9000;
        const uint maxHp = 10000;
        const int healAmount = 5000; // Would exceed max

        _service.RegisterPendingHeal(entityId, healAmount);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(maxHp, result);
    }

    [Fact]
    public void GetPredictedHp_ClampsAtZero_NeverNegative()
    {
        const uint entityId = 1;
        const uint currentHp = 1000;
        const uint maxHp = 10000;

        _service.RegisterPendingHeal(entityId, -5000);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(0u, result);
    }

    [Theory]
    [InlineData(10000, 10000, 1.0f)]   // Full HP
    [InlineData(5000, 10000, 0.5f)]    // Half HP
    [InlineData(2500, 10000, 0.25f)]   // Quarter HP
    [InlineData(0, 10000, 0.0f)]       // Dead
    public void GetPredictedHpPercent_CalculatesCorrectly(uint currentHp, uint maxHp, float expected)
    {
        const uint entityId = 1;

        var result = _service.GetPredictedHpPercent(entityId, currentHp, maxHp);

        Assert.Equal(expected, result, precision: 3);
    }

    [Fact]
    public void GetPredictedHpPercent_ZeroMaxHp_ReturnsZero()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 0;

        var result = _service.GetPredictedHpPercent(entityId, currentHp, maxHp);

        Assert.Equal(0f, result);
    }

    #endregion

    #region Pending Heal Registration

    [Fact]
    public void RegisterPendingHeal_StoresCorrectly()
    {
        const uint entityId = 1;
        const int healAmount = 3000;

        _service.RegisterPendingHeal(entityId, healAmount);

        Assert.True(_service.HasPendingHeals);
        Assert.Equal(healAmount, _service.GetPendingHealAmount(entityId));
    }

    [Fact]
    public void RegisterPendingHeal_MultipleDifferentTargets_AccumulatesSeparately()
    {
        const uint entityId1 = 1;
        const uint entityId2 = 2;

        _service.RegisterPendingHeal(entityId1, 1000);
        _service.RegisterPendingHeal(entityId2, 2000);

        Assert.Equal(1000, _service.GetPendingHealAmount(entityId1));
        Assert.Equal(2000, _service.GetPendingHealAmount(entityId2));
    }

    [Fact]
    public void RegisterPendingHeal_SameTarget_AccumulatesHeals()
    {
        const uint entityId = 1;

        _service.RegisterPendingHeal(entityId, 1000);
        _service.RegisterPendingHeal(entityId, 2000);

        Assert.Equal(3000, _service.GetPendingHealAmount(entityId));
    }

    [Fact]
    public void RegisterPendingAoEHeal_StoresMultipleTargets()
    {
        var targetIds = new uint[] { 1, 2, 3, 4 };
        const int healAmount = 1500;

        _service.RegisterPendingAoEHeal(targetIds, healAmount);

        Assert.True(_service.HasPendingHeals);
        foreach (var targetId in targetIds)
        {
            Assert.Equal(healAmount, _service.GetPendingHealAmount(targetId));
        }
    }

    [Fact]
    public void RegisterPendingAoEHeal_AccumulatesWithPrevious()
    {
        _service.RegisterPendingHeal(1, 5000);

        _service.RegisterPendingAoEHeal(new uint[] { 1, 2 }, 1000);

        Assert.Equal(6000, _service.GetPendingHealAmount(1));
        Assert.Equal(1000, _service.GetPendingHealAmount(2));
    }

    [Fact]
    public void ClearPendingHeals_RemovesAll()
    {
        _service.RegisterPendingAoEHeal(new uint[] { 1, 2, 3 }, 1000);
        Assert.True(_service.HasPendingHeals);

        _service.ClearPendingHeals();

        Assert.False(_service.HasPendingHeals);
        Assert.Equal(0, _service.GetPendingHealAmount(1));
        Assert.Equal(0, _service.GetPendingHealAmount(2));
        Assert.Equal(0, _service.GetPendingHealAmount(3));
    }

    [Fact]
    public void ClearPendingHeals_ByTargetId_OnlyClearsSpecificTarget()
    {
        _service.RegisterPendingHeal(1, 1000);
        _service.RegisterPendingHeal(2, 2000);
        _service.RegisterPendingHeal(3, 3000);
        Assert.True(_service.HasPendingHeals);

        _service.ClearPendingHeals(2);

        Assert.True(_service.HasPendingHeals);
        Assert.Equal(1000, _service.GetPendingHealAmount(1));
        Assert.Equal(0, _service.GetPendingHealAmount(2));
        Assert.Equal(3000, _service.GetPendingHealAmount(3));
    }

    [Fact]
    public void GetPendingHealAmount_MissingTarget_ReturnsZero()
    {
        var result = _service.GetPendingHealAmount(999);

        Assert.Equal(0, result);
    }

    #endregion

    #region State Queries

    [Fact]
    public void HasPendingHeals_WithHeals_ReturnsTrue()
    {
        _service.RegisterPendingHeal(1, 1000);

        Assert.True(_service.HasPendingHeals);
    }

    [Fact]
    public void HasPendingHeals_Empty_ReturnsFalse()
    {
        Assert.False(_service.HasPendingHeals);
    }

    [Fact]
    public void GetAllPendingHeals_ReturnsSnapshot()
    {
        _service.RegisterPendingAoEHeal(new uint[] { 1, 2, 3 }, 1000);

        var result = _service.GetAllPendingHeals();

        Assert.Equal(3, result.Count);
        Assert.Equal(1000, result[1]);
        Assert.Equal(1000, result[2]);
        Assert.Equal(1000, result[3]);
    }

    [Fact]
    public void GetAllPendingHeals_WithAccumulatedHeals_ReturnsSums()
    {
        _service.RegisterPendingHeal(1, 1000);
        _service.RegisterPendingHeal(1, 2000);
        _service.RegisterPendingHeal(2, 500);

        var result = _service.GetAllPendingHeals();

        Assert.Equal(2, result.Count);
        Assert.Equal(3000, result[1]);
        Assert.Equal(500, result[2]);
    }

    #endregion

    #region Timeout Logic

    [Fact]
    public void GetPredictedHp_WithinTimeout_RetainsPending()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        _service.RegisterPendingHeal(entityId, healAmount);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(currentHp + (uint)healAmount, result);
        Assert.True(_service.HasPendingHeals);
    }

    [Fact]
    public void GetPredictedHp_AfterTimeout_IgnoresPending()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        var fakeTime = DateTime.UtcNow;
        using var service = new HpPredictionService(_mockCombatEvent.Object, _configuration, null, null, () => fakeTime);

        service.RegisterPendingHeal(entityId, healAmount);

        // Past the 3 second HpPredictionTimeoutSeconds.
        fakeTime = fakeTime.AddSeconds(4);

        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(currentHp, result);
    }

    [Fact]
    public void GetPredictedHp_WithMultiplePendingHeals_SumsAll()
    {
        const uint entityId = 1;
        const uint currentHp = 3000;
        const uint maxHp = 10000;

        _service.RegisterPendingHeal(entityId, 2000); // GCD heal
        _service.RegisterPendingHeal(entityId, 1500); // oGCD heal

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(6500u, result); // 3000 + 2000 + 1500
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void GetPredictedHp_EntityIdZero_HandlesGracefully()
    {
        const uint entityId = 0;
        const uint currentHp = 5000;
        const uint maxHp = 10000;

        _service.RegisterPendingHeal(entityId, 1000);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(6000u, result);
    }

    [Fact]
    public void GetPredictedHp_LargeHealAmount_ClampsCorrectly()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 100000; // Large but won't overflow

        _service.RegisterPendingHeal(entityId, healAmount);

        var result = _service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(maxHp, result);
    }

    [Fact]
    public void RegisterPendingAoEHeal_EmptyList_NoError()
    {
        var emptyList = Array.Empty<uint>();

        _service.RegisterPendingAoEHeal(emptyList, 1000);

        Assert.False(_service.HasPendingHeals);
    }

    [Fact]
    public void GetPredictedHp_UsesShadowHp_NotCurrentHp()
    {
        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint shadowHp = 4000; // Lower than current (took damage)
        const uint maxHp = 10000;

        var mockWithShadow = MockBuilders.CreateMockCombatEventService(
            (id, fallback) => id == entityId ? shadowHp : fallback);
        var configNoVariance = MockBuilders.CreateDefaultConfiguration();
        configNoVariance.Healing.EnableCritVarianceReduction = false;
        using var serviceWithShadow = new HpPredictionService(mockWithShadow.Object, configNoVariance);

        var result = serviceWithShadow.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(shadowHp, result);
    }

    [Fact]
    public void GetPredictedHp_ShadowHpPlusPending_ClampsCorrectly()
    {
        const uint entityId = 1;
        const uint currentHp = 9000;
        const uint shadowHp = 8500;
        const uint maxHp = 10000;
        const int healAmount = 3000;

        var mockWithShadow = MockBuilders.CreateMockCombatEventService(
            (id, fallback) => id == entityId ? shadowHp : fallback);
        var configNoVariance = MockBuilders.CreateDefaultConfiguration();
        configNoVariance.Healing.EnableCritVarianceReduction = false;
        using var serviceWithShadow = new HpPredictionService(mockWithShadow.Object, configNoVariance);

        serviceWithShadow.RegisterPendingHeal(entityId, healAmount);

        // 8500 + 3000 = 11500, clamped to 10000.
        var result = serviceWithShadow.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(maxHp, result);
    }

    #endregion

    #region Event Subscription

    [Fact]
    public void OnLocalPlayerHealLanded_ClearsPendingHealsForTarget()
    {
        _service.RegisterPendingHeal(1, 1000);
        _service.RegisterPendingHeal(2, 2000);
        Assert.True(_service.HasPendingHeals);

        _mockCombatEvent.Raise(x => x.OnLocalPlayerHealLanded += null, 1u);

        Assert.True(_service.HasPendingHeals); // Still has heals for target 2
        Assert.Equal(0, _service.GetPendingHealAmount(1));
        Assert.Equal(2000, _service.GetPendingHealAmount(2));
    }

    [Fact]
    public void OnLocalPlayerHealLanded_ClearsAllHealsForTarget()
    {
        _service.RegisterPendingHeal(1, 1000);
        _service.RegisterPendingHeal(1, 2000);
        _service.RegisterPendingHeal(1, 500);
        Assert.Equal(3500, _service.GetPendingHealAmount(1));

        _mockCombatEvent.Raise(x => x.OnLocalPlayerHealLanded += null, 1u);

        Assert.Equal(0, _service.GetPendingHealAmount(1));
    }

    #endregion

    #region Crit Variance Reduction

    [Fact]
    public void GetPredictedHp_WithCritVarianceEnabled_ReducesPendingHeals()
    {
        var mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.EnableCritVarianceReduction = true;
        config.Healing.CritVarianceReduction = 0.10f; // 10% reduction

        using var service = new HpPredictionService(mockCombatEvent.Object, config);

        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        service.RegisterPendingHeal(entityId, healAmount);

        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        // Reduced by 10%: 5000 + 2000 * 0.9 = 6800.
        Assert.Equal(6800u, result);
    }

    [Fact]
    public void GetPredictedHp_WithCritVarianceDisabled_NoReduction()
    {
        var mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.EnableCritVarianceReduction = false;
        config.Healing.CritVarianceReduction = 0.10f; // 10% reduction (should be ignored)

        using var service = new HpPredictionService(mockCombatEvent.Object, config);

        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        service.RegisterPendingHeal(entityId, healAmount);

        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        // No reduction: 5000 + 2000 = 7000.
        Assert.Equal(7000u, result);
    }

    [Fact]
    public void GetPredictedHp_WithCritVariance_NoPendingHeals_NoChange()
    {
        var mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.EnableCritVarianceReduction = true;
        config.Healing.CritVarianceReduction = 0.10f;

        using var service = new HpPredictionService(mockCombatEvent.Object, config);

        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;

        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(currentHp, result);
    }

    [Fact]
    public void GetPredictedHp_WithCritVariance_MultiplePendingHeals_ReducesSum()
    {
        var mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.EnableCritVarianceReduction = true;
        config.Healing.CritVarianceReduction = 0.08f; // 8% reduction (default)

        using var service = new HpPredictionService(mockCombatEvent.Object, config);

        const uint entityId = 1;
        const uint currentHp = 3000;
        const uint maxHp = 10000;

        service.RegisterPendingHeal(entityId, 2000); // GCD heal
        service.RegisterPendingHeal(entityId, 1000); // oGCD heal
        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        // 3000 pending reduced by 8%: 3000 + 3000 * 0.92 = 5760.
        Assert.Equal(5760u, result);
    }

    [Theory]
    [InlineData(0.0f, 7000u)]  // No reduction
    [InlineData(0.08f, 6840u)] // 8% reduction (default)
    [InlineData(0.15f, 6700u)] // 15% reduction
    [InlineData(0.25f, 6500u)] // 25% reduction (max)
    public void GetPredictedHp_WithCritVariance_DifferentRates_ReducesCorrectly(float varianceRate, uint expected)
    {
        var mockCombatEvent = MockBuilders.CreateMockCombatEventService();
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.EnableCritVarianceReduction = true;
        config.Healing.CritVarianceReduction = varianceRate;

        using var service = new HpPredictionService(mockCombatEvent.Object, config);

        const uint entityId = 1;
        const uint currentHp = 5000;
        const uint maxHp = 10000;
        const int healAmount = 2000;

        service.RegisterPendingHeal(entityId, healAmount);

        var result = service.GetPredictedHp(entityId, currentHp, maxHp);

        Assert.Equal(expected, result);
    }

    #endregion
}
