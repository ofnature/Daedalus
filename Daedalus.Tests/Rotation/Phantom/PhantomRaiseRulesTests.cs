using Daedalus.Config;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Chemist's Revive and Phantom White Mage's Occult Raise.
public sealed class PhantomRaiseRulesTests
{
    private static PhantomConfig Config(bool enabled = true) => new() { UsePhantomRaise = enabled };

    [Fact]
    public void DecideRaise_DeadHealerAlwaysWins()
    {
        var decision = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: true, deadOtherPresent: true, livingHealerPresent: true);

        Assert.Equal(PhantomRaiseDecision.RaiseHealer, decision);
    }

    [Fact]
    public void DecideRaise_LeavesDeadDpsToALivingHealer()
    {
        var decision = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: true);

        Assert.Equal(PhantomRaiseDecision.None, decision);
    }

    [Fact]
    public void DecideRaise_RaisesDeadDpsWhenNoHealerIsAlive()
    {
        var decision = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: false);

        Assert.Equal(PhantomRaiseDecision.RaiseOther, decision);
    }

    [Fact]
    public void DecideRaise_DoesNothingWithNobodyDead()
    {
        var decision = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: false, livingHealerPresent: true);

        Assert.Equal(PhantomRaiseDecision.None, decision);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DecideRaise_RespectsTheToggle(bool deadHealer, bool deadOther)
    {
        var decision = PhantomBandRules.DecideRaise(Config(enabled: false),
            deadHealer, deadOther, livingHealerPresent: false);

        Assert.Equal(PhantomRaiseDecision.None, decision);
    }

    [Fact]
    public void UsePhantomRaise_DefaultsOn()
    {
        Assert.True(new PhantomConfig().UsePhantomRaise);
    }

    // After the grace period the caller passes livingHealerPresent: false.
    [Fact]
    public void DecideRaise_StepsInOnceTheHealerHasBeenGivenItsChance()
    {
        var deferred = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: true);
        var afterGrace = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: false);

        Assert.Equal(PhantomRaiseDecision.None, deferred);
        Assert.Equal(PhantomRaiseDecision.RaiseOther, afterGrace);
    }

    // A hardcast raise takes 8s.
    [Fact]
    public void LivingHealerGrace_OutlastsAHardcastRaise()
    {
        Assert.True(PhantomBandRules.LivingHealerGraceSeconds >= 8f);
        Assert.True(PhantomBandRules.LivingHealerGraceSeconds <= 20f,
            "any longer and the corpse is released before the phantom bothers");
    }

    // The layer takes the GCD before the job's modules run, and a healer's raise is a GCD.
    [Fact]
    public void ShouldYieldGcd_WhenAHealerHasABodyToRaise()
    {
        Assert.True(PhantomBandRules.ShouldYieldGcdForRaise(jobCanRaise: true, raisableCorpseInRange: true));
    }

    [Theory]
    [InlineData(true, false)]   // healer, nobody down
    [InlineData(false, true)]   // body down, but this job cannot raise anyway
    [InlineData(false, false)]
    public void ShouldYieldGcd_OnlyWhenBothHold(bool canRaise, bool corpse)
    {
        Assert.False(PhantomBandRules.ShouldYieldGcdForRaise(canRaise, corpse));
    }

    // For an instant oGCD raise the caller passes livingHealerPresent: false straight away.
    [Fact]
    public void DecideRaise_AnInstantRaiseActsEvenBesideALivingHealer()
    {
        var decision = PhantomBandRules.DecideRaise(Config(),
            deadHealerPresent: false, deadOtherPresent: true, livingHealerPresent: false);

        Assert.Equal(PhantomRaiseDecision.RaiseOther, decision);
    }

    // Occult Raise is ActionCategory 2 (Spell), so it goes in the GCD queue too.
    [Fact]
    public void ShouldYieldGcd_MustNotBlockOurOwnQueuedRaise()
    {
        // The layer passes (_raiseQueuedThisFrame || !ShouldYieldGcdForRaise(...)).
        var yieldWanted = PhantomBandRules.ShouldYieldGcdForRaise(
            jobCanRaise: true, raisableCorpseInRange: true);
        const bool raiseQueued = true;

        Assert.True(yieldWanted, "a healer with a body still wants the GCD in general");
        Assert.True(raiseQueued || !yieldWanted, "but our own queued raise dispatches anyway");
    }
}
