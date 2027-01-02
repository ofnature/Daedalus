using Daedalus.Config;
using Daedalus.Rotation.Phantom;
using System;
using System.IO;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

public class VariantBandRulesTests
{
    private static VariantConfig Cfg() => new();

    [Fact]
    public void Cure_FiresBelowConfiguredThreshold()
    {
        Assert.True(VariantBandRules.ShouldCure(Cfg(), 0.50f));   // default 0.60
        Assert.False(VariantBandRules.ShouldCure(Cfg(), 0.70f));
    }

    [Fact]
    public void SpiritDart_IsDotMaintenance_NotOnCooldownSpam()
    {
        Assert.True(VariantBandRules.ShouldMaintainDart(Cfg(), 0f, float.MaxValue));
        Assert.True(VariantBandRules.ShouldMaintainDart(Cfg(), 2f, float.MaxValue));
        Assert.False(VariantBandRules.ShouldMaintainDart(Cfg(), 25f, float.MaxValue));

        var off = Cfg();
        off.UseSpiritDart = false;
        Assert.False(VariantBandRules.ShouldMaintainDart(off, 0f, float.MaxValue));
    }

    [Fact]
    public void SpiritDart_TtkGate_SkipsDyingTargets_FailsOpenWhenUnknown()
    {
        Assert.False(VariantBandRules.ShouldMaintainDart(Cfg(), 0f, targetTtkSeconds: 4f));
        Assert.True(VariantBandRules.ShouldMaintainDart(Cfg(), 0f, targetTtkSeconds: 30f));
        // MaxValue is an unknown TTK.
        Assert.True(VariantBandRules.ShouldMaintainDart(Cfg(), 0f, targetTtkSeconds: float.MaxValue));
    }

    [Fact]
    public void Rampart_PacedByItsBuff_UnlessSpamEnabled()
    {
        Assert.True(VariantBandRules.ShouldRampart(Cfg(), inCombat: true, buffActive: false));
        Assert.False(VariantBandRules.ShouldRampart(Cfg(), inCombat: true, buffActive: true));
        Assert.False(VariantBandRules.ShouldRampart(Cfg(), inCombat: false, buffActive: false));

        var spam = Cfg();
        spam.RampartSpamOnCooldown = true;
        Assert.True(VariantBandRules.ShouldRampart(spam, inCombat: true, buffActive: true));
    }

    [Fact]
    public void Raise_DeadHealer_AlwaysRaised()
    {
        Assert.Equal(VariantRaiseDecision.RaiseHealer,
            VariantBandRules.DecideRaise(Cfg(), deadHealerPresent: true, deadOtherPresent: false, livingHealerPresent: false));
        Assert.Equal(VariantRaiseDecision.RaiseHealer,
            VariantBandRules.DecideRaise(Cfg(), deadHealerPresent: true, deadOtherPresent: true, livingHealerPresent: true));
    }

    [Fact]
    public void Raise_DeadDps_LeftToTheLivingHealer()
    {
        Assert.Equal(VariantRaiseDecision.None,
            VariantBandRules.DecideRaise(Cfg(), deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: true));
    }

    // After the grace period the caller passes livingHealerPresent: false.
    [Fact]
    public void Raise_DeadDps_VariantStepsInOnceTheHealerHasHadItsChance()
    {
        var deferred = VariantBandRules.DecideRaise(
            Cfg(), deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: true);
        var afterGrace = VariantBandRules.DecideRaise(
            Cfg(), deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: false);

        Assert.Equal(VariantRaiseDecision.None, deferred);
        Assert.Equal(VariantRaiseDecision.RaiseOther, afterGrace);
    }

    [Fact]
    public void LivingHealerGrace_OutlastsAHardcastRaiseButNotTheCorpse()
    {
        Assert.True(VariantBandRules.LivingHealerGraceSeconds >= 8f,
            "shorter than an 8s hardcast raise and it races the healer");
        Assert.True(VariantBandRules.LivingHealerGraceSeconds <= 20f,
            "any longer and the corpse is released before the variant raise bothers");
    }

    [Fact]
    public void LivingHealerGrace_MatchesThePhantomLayer()
        => Assert.Equal(PhantomBandRules.LivingHealerGraceSeconds, VariantBandRules.LivingHealerGraceSeconds);

    // VariantActionLayer cannot be built in a test, so its wiring is checked in the source.
    [Fact]
    public void TheLayerDecaysTheLivingHealerFlagAfterTheGrace()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());

        Assert.Matches(
            @"SecondsDown\(deadOther\.GameObjectId\)\s*>\s*VariantBandRules\.LivingHealerGraceSeconds",
            source);
        Assert.Contains("livingHealer = false;", source);
        Assert.Contains("waiting on the healer", source);
    }


    // Variant Raise (29731) is one action used in every variant duty, so it has no per-tier ids.
    [Fact]
    public void Raise_IsOneActionReusedAcrossEveryVariantDuty()
    {
        var raise = VariantActionData.Get(VariantAction.Raise);
        Assert.Single(raise.ActionIds);
        Assert.Equal(29731u, raise.ActionIds[0]);

        Assert.Single(VariantActionData.Get(VariantAction.Ultimatum).ActionIds);

        // These three have a separate id per duty tier.
        foreach (var kind in new[] { VariantAction.Cure, VariantAction.SpiritDart, VariantAction.Rampart })
            Assert.Equal(3, VariantActionData.Get(kind).ActionIds.Length);
    }

    [Fact]
    public void TheLayerSaysWhenRaiseWasNotSelectedForTheRun()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());
        Assert.Contains("Variant Raise was not selected for this run", source);
    }


    // Variant Cure is a 30y targeted heal, so the threshold is asked per member.
    [Theory]
    [InlineData(0.59f, true)]
    [InlineData(0.20f, true)]
    [InlineData(0.60f, false)]
    [InlineData(1.00f, false)]
    public void Cure_AsksTheThresholdOfWhicheverMemberIsOffered(float hpPct, bool expected)
        => Assert.Equal(expected, VariantBandRules.ShouldCure(Cfg(), hpPct));

    [Fact]
    public void Cure_TargetsAnyoneByDefaultAndSelfOnlyWhenAsked()
    {
        var cfg = Cfg();
        Assert.False(cfg.CureSelfOnly);
        Assert.True(VariantBandRules.CureTargetAllowed(cfg, isSelf: true));
        Assert.True(VariantBandRules.CureTargetAllowed(cfg, isSelf: false));

        cfg.CureSelfOnly = true;
        Assert.True(VariantBandRules.CureTargetAllowed(cfg, isSelf: true));
        Assert.False(VariantBandRules.CureTargetAllowed(cfg, isSelf: false));
    }

    // A push without a target goes to self.
    [Fact]
    public void TheLayerPushesCureAtATarget()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());
        Assert.Matches(@"TryPush\(ctx, VariantAction\.Cure, PrioCure, target\.GameObjectId, target\)", source);
    }

    // Sustained Damage stacks per source. Status.SourceId is the EntityId, not the GameObjectId.
    [Fact]
    public void SpiritDart_OwnershipIsCheckedAgainstTheEntityId()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());

        Assert.Matches(@"status\.SourceId == ctx\.Player\.EntityId", source);
        Assert.DoesNotMatch(@"status\.SourceId == ctx\.Player\.GameObjectId", source);
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(VariantBandRules.DartRefreshSeconds - 0.1f, true)]
    [InlineData(VariantBandRules.DartRefreshSeconds, false)]
    [InlineData(25f, false)]
    public void SpiritDart_RefreshesOnlyNearTheEnd(float remaining, bool expected)
        => Assert.Equal(expected, VariantBandRules.ShouldMaintainDart(Cfg(), remaining, targetTtkSeconds: 60f));

    [Theory]
    [InlineData(VariantBandRules.DartMinTtkSeconds - 0.1f, false)]
    [InlineData(VariantBandRules.DartMinTtkSeconds, true)]
    [InlineData(float.MaxValue, true)]   // unknown TTK
    public void SpiritDart_RespectsTheTimeToKillGate(float ttk, bool expected)
        => Assert.Equal(expected, VariantBandRules.ShouldMaintainDart(Cfg(), dotRemainingSeconds: 0f, targetTtkSeconds: ttk));


    // The layer takes the GCD before the job's modules run, and a healer's raise is a GCD.
    [Theory]
    [InlineData(true, true, true)]     // healer with a body in range
    [InlineData(true, false, false)]   // healer, nothing to raise
    [InlineData(false, true, false)]   // this job cannot raise
    [InlineData(false, false, false)]
    public void YieldsTheGcdOnlyWhenTheJobItselfCanRaiseSomebody(
        bool jobCanRaise, bool corpseInRange, bool expected)
        => Assert.Equal(expected, VariantBandRules.ShouldYieldGcdForRaise(jobCanRaise, corpseInRange));

    // Both dispatch sites honour the yield but let the layer's own queued raise through.
    [Fact]
    public void BothGcdDispatchSitesHonourTheYield()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());

        var guarded = System.Text.RegularExpressions.Regex.Matches(
            source,
            @"CanExecuteGcd && \(_raiseQueuedThisFrame \|\| !RaisePendingForJob\(ctx\)\)").Count;
        Assert.Equal(2, guarded);

        Assert.DoesNotMatch(@"if \(_actionService\.CanExecuteGcd\)\s*?
\s*_scheduler\.DispatchGcd", source);
    }


    // The scheduler sorts ascending, so the lower number wins.
    [Fact]
    public void RaiseOutranksCureInTheLayersQueue()
    {
        var source = File.ReadAllText(VariantLayerSourcePath());

        var raise = int.Parse(System.Text.RegularExpressions.Regex
            .Match(source, @"PrioRaise = (\d+);").Groups[1].Value);
        var cure = int.Parse(System.Text.RegularExpressions.Regex
            .Match(source, @"PrioCure = (\d+);").Groups[1].Value);

        Assert.True(raise < cure, $"Raise ({raise}) must sort ahead of Cure ({cure})");
    }

    private static string VariantLayerSourcePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Daedalus", "Rotation", "Phantom", "VariantActionLayer.cs");
    }

    [Fact]
    public void Raise_DeadDps_NoHealerAlive_VariantRaiseFallsBackIn()
    {
        Assert.Equal(VariantRaiseDecision.RaiseOther,
            VariantBandRules.DecideRaise(Cfg(), deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: false));
    }

    [Fact]
    public void Raise_DisabledInConfig_NeverFires()
    {
        var cfg = Cfg();
        cfg.UseRaise = false;

        Assert.Equal(VariantRaiseDecision.None,
            VariantBandRules.DecideRaise(cfg, deadHealerPresent: true, deadOtherPresent: true, livingHealerPresent: false));
    }
}
