using Daedalus.Config;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// A prophecy left to expire becomes False Prediction (50,000 potency to self), so past the
// force-commit point a card is played whatever the config and the Starfall safety gate say.
public class OracleCardPolicyTests
{
    private static PhantomConfig Cfg() => new();

    private static OracleDecision Decide(
        uint card, PhantomConfig cfg, bool lastCard = false, float elapsed = 5f,
        float selfHp = 1f, float partyAvg = 1f, bool invulnUp = false, bool invulnReady = false)
        => OracleCardPolicy.Decide(card, cfg, lastCard, elapsed, selfHp, partyAvg, invulnUp, invulnReady);

    [Fact]
    public void JudgmentAndCleansing_CommitOnOffer()
    {
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.JudgmentCard, Cfg()));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.CleansingCard, Cfg()));
    }

    [Fact]
    public void DisabledCard_StillPlaysWhenForced_NeverFalsePrediction()
    {
        var cfg = Cfg();
        cfg.OracleUseJudgment = false;
        cfg.OracleUseCleansing = false;
        cfg.OracleUseBlessing = false;
        cfg.OracleUseStarfall = false;

        Assert.Equal(OracleDecision.Wait, Decide(OracleCardPolicy.JudgmentCard, cfg));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.JudgmentCard, cfg, lastCard: true));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.CleansingCard, cfg, elapsed: 25f));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.BlessingCard, cfg, elapsed: 25f));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.StarfallCard, cfg, lastCard: true, selfHp: 1f));
    }

    [Fact]
    public void Blessing_HeldUntilHealNeeded_ThenPlays()
    {
        Assert.Equal(OracleDecision.Wait, Decide(OracleCardPolicy.BlessingCard, Cfg(), partyAvg: 0.95f, selfHp: 0.95f));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.BlessingCard, Cfg(), partyAvg: 0.40f));
    }

    [Fact]
    public void Starfall_SafeAtHighHpOrUnderInvuln()
    {
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.95f));
        Assert.Equal(OracleDecision.PlayCard, Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.30f, invulnUp: true));
    }

    [Fact]
    public void Starfall_UnsafeWithInvulnReady_CastsInvulnFirst()
    {
        Assert.Equal(OracleDecision.CastInvulnerability,
            Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.50f, invulnReady: true));
        Assert.Equal(OracleDecision.CastInvulnerability,
            Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.50f, invulnReady: true, lastCard: true));
    }

    [Fact]
    public void Starfall_ForcedWithNoInvuln_FiresAnyway_BetterThanCertainDeath()
    {
        Assert.Equal(OracleDecision.PlayCard,
            Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.30f, lastCard: true, invulnReady: false));
        Assert.Equal(OracleDecision.PlayCard,
            Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.30f, elapsed: 25f, invulnReady: false));
        Assert.Equal(OracleDecision.Wait,
            Decide(OracleCardPolicy.StarfallCard, Cfg(), selfHp: 0.30f, elapsed: 5f, invulnReady: false));
    }

    [Fact]
    public void ForceCommitPoint_LeavesLandingMargin()
    {
        // The prophecy lasts 30s, so committing by 25s leaves time to land the action.
        Assert.True(OracleCardPolicy.ForceCommitSeconds <= 25f);
    }

    [Fact]
    public void ACardChosenForPlayTakesTheWeaveSlotBeforeTheJob()
        => Assert.True(OracleCardPolicy.PreemptsJobWeaves(OracleDecision.PlayCard));

    [Fact]
    public void SoDoesTheInvulnerabilityThatMakesStarfallSafe()
        => Assert.True(OracleCardPolicy.PreemptsJobWeaves(OracleDecision.CastInvulnerability));

    [Fact]
    public void ACardBeingWaitedOutTakesNothingFromTheJob()
        => Assert.False(OracleCardPolicy.PreemptsJobWeaves(OracleDecision.Wait));

    [Fact]
    public void TheLastCardOfTheRecordedProphecyIsOneThatPreempts()
    {
        var decision = OracleCardPolicy.Decide(
            OracleCardPolicy.CleansingCard, new Daedalus.Config.PhantomConfig(), lastCard: true, windowElapsedSeconds: 11f,
            selfHpPct: 0.6f, partyAvgHpPct: 0.9f, invulnBuffUp: false, invulnReady: false);
        Assert.Equal(OracleDecision.PlayCard, decision);
        Assert.True(OracleCardPolicy.PreemptsJobWeaves(decision));
    }
}
