using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Services.Action;
using Daedalus.Services.Healing;
using Daedalus.Services.Healing.Models;
using Daedalus.Services.Healing.Strategies;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Services.Healing.Strategies;

/// <summary>
/// Cure I only below Lv.30 (Freecure no longer exists); when Cure II would overheal, nothing is selected, since
/// small deficits belong to lilies, oGCDs and Regen.
/// </summary>
public class TieredHealSelectionStrategyTests
{
    [Fact]
    public void TieredStrategy_StrategyName_ReturnsTierBased()
    {
        var strategy = new TieredHealSelectionStrategy();

        Assert.Equal("Tier-Based", strategy.StrategyName);
    }

    [Fact]
    public void TieredStrategy_ImplementsInterface()
    {
        var strategy = new TieredHealSelectionStrategy();

        Assert.IsAssignableFrom<IHealSelectionStrategy>(strategy);
    }

    [Fact]
    public void SingleHeal_Lv92_BigDeficit_SelectsCureII_NeverCure()
    {
        var (action, _, reason) = SelectAt(level: 92, missingHp: 60_000);

        Assert.NotNull(action);
        Assert.Equal(WHMActions.CureII.ActionId, action!.ActionId);
        Assert.Contains("Cure II", reason);
    }

    [Fact]
    public void SingleHeal_Lv92_SmallDeficit_SelectsNothing_NotCureI()
    {
        var (action, _, _) = SelectAt(level: 92, missingHp: 1_000);

        Assert.Null(action);
    }

    [Fact]
    public void SingleHeal_Lv92_MpConservation_StillNeverSelectsCureI()
    {
        var (action, _, _) = SelectAt(level: 92, missingHp: 60_000, mpConservation: true);

        Assert.NotNull(action);
        Assert.Equal(WHMActions.CureII.ActionId, action!.ActionId);
    }

    [Fact]
    public void SingleHeal_BelowLv30_SelectsCureI()
    {
        var (action, _, reason) = SelectAt(level: 25, missingHp: 100_000);

        Assert.NotNull(action);
        Assert.Equal(WHMActions.Cure.ActionId, action!.ActionId);
        Assert.Contains("Cure", reason);
    }

    // Low-level HP pools are tiny next to Cure II and pre-50 kits have no lilies or oGCD heals, so below the
    // forced threshold an overhealing heal fires anyway.

    [Fact]
    public void SingleHeal_Lv34_TankAt55Percent_OverhealAccepted()
    {
        // 5,000 max HP, 2,250 missing (55%): the Cure II estimate exceeds the deficit.
        var (action, _, reason) = SelectAt(level: 34, missingHp: 2_250, maxHp: 5_000);

        Assert.NotNull(action);
        Assert.Equal(WHMActions.CureII.ActionId, action!.ActionId);
        Assert.Contains("forced", reason);
    }

    [Fact]
    public void SingleHeal_Lv34_TankAt90Percent_StillSelectsNothing()
    {
        var (action, _, _) = SelectAt(level: 34, missingHp: 500, maxHp: 5_000);

        Assert.Null(action);
    }

    [Fact]
    public void SingleHeal_Lv92_SmallDeficitHighHp_ForcedPathDoesNotRegress()
    {
        var (action, _, _) = SelectAt(level: 92, missingHp: 1_000);

        Assert.Null(action);
    }

    // Level-synced, Cure II passes a raw MinLevel check but the ActionManager reports it not learned.

    [Fact]
    public void SingleHeal_Lv34_CureIISyncedOut_FallsBackToCureI()
    {
        var (action, _, reason) = SelectAt(
            level: 34, missingHp: 1_300, maxHp: 1_600,
            notLearned: new[] { WHMActions.CureII.ActionId });

        Assert.NotNull(action);
        Assert.Equal(WHMActions.Cure.ActionId, action!.ActionId);
        Assert.Contains("synced", reason);
    }

    [Fact]
    public void SingleHeal_Lv34_NothingSyncedOut_StillPrefersCureII()
    {
        var (action, _, _) = SelectAt(level: 34, missingHp: 1_300, maxHp: 1_600);

        Assert.NotNull(action);
        Assert.Equal(WHMActions.CureII.ActionId, action!.ActionId);
    }

    private static (Daedalus.Models.Action.ActionDefinition? action, int healAmount, string reason)
        SelectAt(byte level, int missingHp, bool mpConservation = false, uint maxHp = 200_000,
            uint[]? notLearned = null)
    {
        var player = MockBuilders.CreateMockPlayerCharacter(level: level);
        var target = new Mock<IBattleChara>();
        target.Setup(x => x.MaxHp).Returns(maxHp);
        target.Setup(x => x.CurrentHp).Returns((uint)(maxHp - missingHp));

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        foreach (var syncedOutId in notLearned ?? System.Array.Empty<uint>())
            actionService.Setup(x => x.IsActionLearned(syncedOutId)).Returns(false);
        var enablement = new Mock<ISpellEnablementService>();
        enablement.Setup(x => x.IsSpellEnabled(It.IsAny<uint>())).Returns(true);
        var evaluator = new SpellCandidateEvaluator(actionService.Object, enablement.Object);

        var context = new HealSelectionContext
        {
            Player = player.Object,
            Target = target.Object,
            Mind = 3000,
            Det = 2000,
            Wd = 130,
            MissingHp = missingHp,
            HpPercent = (maxHp - (float)missingHp) / maxHp,
            LilyCount = 0,                    // Tier 1 skipped
            BloodLilyCount = 0,
            IsWeaveWindow = false,
            HasFreecure = false,
            HasRegen = true,                  // Tier 2 skipped
            RegenRemaining = 15f,
            IsInMpConservationMode = mpConservation,
            LilyStrategy = LilyGenerationStrategy.Balanced,
            CombatDuration = 60f,
            Config = new HealingConfig(),
        };

        var strategy = new TieredHealSelectionStrategy();
        return strategy.SelectBestSingleHeal(context, evaluator);
    }
}
