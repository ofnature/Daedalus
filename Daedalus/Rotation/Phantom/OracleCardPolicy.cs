using Daedalus.Config;

namespace Daedalus.Rotation.Phantom;

public enum OracleDecision
{
    Wait,
    PlayCard,
    CastInvulnerability,
}

/// <summary>
/// If every prediction expires unplayed the prophecy becomes False Prediction, 50,000 potency to self. So past
/// the force-commit point, or on the last card, something is always played, whatever the config or the Starfall
/// safety gate says.
/// </summary>
public static class OracleCardPolicy
{
    /// <summary>The prophecy lasts 30s; commit no later than this many seconds in.</summary>
    public const float ForceCommitSeconds = 20f;

    public const uint JudgmentCard = 41637;
    public const uint CleansingCard = 41638;
    public const uint BlessingCard = 41639;
    public const uint StarfallCard = 41640;

    /// <summary>Self HP fraction above which Starfall's self-damage is survivable.</summary>
    public const float StarfallSafeHpPct = 0.90f;

    /// <summary>Open a prophecy only on a target expected to outlive the latest commit.</summary>
    public const float PredictMinTtkSeconds = ForceCommitSeconds;

    /// <summary>A fresh pull has no time-to-kill yet; a target at or above this HP counts as one.</summary>
    public const float FreshPullHpPct = 0.90f;

    /// <summary>An open prophecy is committed once the target is this close to dying.</summary>
    public const float FightEndingTtkSeconds = 5f;

    /// <summary>
    /// A prophecy opened as the fight ends is the likeliest to expire unplayed, so only open one on a target
    /// that will outlive the window.
    /// </summary>
    public static bool ShouldPredict(bool inCombat, bool hasTarget, float targetTtkSeconds, float targetHpPct)
        => inCombat && hasTarget
           && (targetTtkSeconds == float.MaxValue
               ? targetHpPct >= FreshPullHpPct
               : targetTtkSeconds >= PredictMinTtkSeconds);

    /// <summary>Out of combat, no target, or the target about to die: play whatever is offered.</summary>
    public static bool FightEnding(bool inCombat, bool hasTarget, float targetTtkSeconds)
        => !inCombat || !hasTarget || targetTtkSeconds < FightEndingTtkSeconds;

    /// <summary>Invulnerability keeps HP above 0 for 8s, the only answer to False Prediction.</summary>
    public static bool NeedsInvulnerabilityForFalsePrediction(bool hasFalsePrediction, bool hasInvulnerability)
        => hasFalsePrediction && !hasInvulnerability;

    /// <summary>
    /// A chosen card, or the Invulnerability for Starfall, takes the next weave slot ahead of the job: each card is
    /// offered for only 3-5s, and a job in burst can fill every weave slot until the prophecy expires.
    /// </summary>
    public static bool PreemptsJobWeaves(OracleDecision decision) => decision != OracleDecision.Wait;

    /// <summary>Starfall is pressed once Phantom Rejuvenation has this many seconds left, so the heal lands right after.</summary>
    public const float StarfallBeforeHealSeconds = 4f;

    /// <summary>Starfall is never held into the card's last seconds: a card that rotates away is gone.</summary>
    public const float StarfallCardMarginSeconds = 3f;

    /// <summary>
    /// Starfall costs most of the Oracle's HP, so with Phantom Rejuvenation running it waits until the heal is
    /// about to land, while the card still has time.
    /// </summary>
    public static bool HoldsStarfallForRejuvenation(float rejuvenationSecondsLeft, float cardSecondsLeft)
        => rejuvenationSecondsLeft > StarfallBeforeHealSeconds && cardSecondsLeft > StarfallCardMarginSeconds;

    public static OracleDecision Decide(
        uint cardActionId,
        PhantomConfig cfg,
        bool lastCard,
        float windowElapsedSeconds,
        float selfHpPct,
        float partyAvgHpPct,
        bool invulnBuffUp,
        bool invulnReady,
        bool fightEnding = false,
        float rejuvenationSecondsLeft = 0f,
        float cardSecondsLeft = float.MaxValue)
    {
        var mustCommit = lastCard || windowElapsedSeconds >= ForceCommitSeconds || fightEnding;

        switch (cardActionId)
        {
            case JudgmentCard:
                return cfg.OracleUseJudgment || mustCommit ? OracleDecision.PlayCard : OracleDecision.Wait;

            case CleansingCard:
                return cfg.OracleUseCleansing || mustCommit ? OracleDecision.PlayCard : OracleDecision.Wait;

            case BlessingCard:
                if (mustCommit)
                    return OracleDecision.PlayCard;
                var healNeeded = partyAvgHpPct < cfg.OracleBlessingPartyHpPct || selfHpPct < cfg.OracleBlessingPartyHpPct;
                return cfg.OracleUseBlessing && healNeeded ? OracleDecision.PlayCard : OracleDecision.Wait;

            case StarfallCard:
                if (!mustCommit && HoldsStarfallForRejuvenation(rejuvenationSecondsLeft, cardSecondsLeft))
                    return OracleDecision.Wait;
                if (invulnBuffUp || selfHpPct > StarfallSafeHpPct)
                    return cfg.OracleUseStarfall || mustCommit ? OracleDecision.PlayCard : OracleDecision.Wait;
                if (invulnReady && (mustCommit || (cfg.OracleUseStarfall && cfg.OracleSaveInvulnForStarfall)))
                    return OracleDecision.CastInvulnerability;
                // Unsafe and no invuln: forced play still beats False Prediction.
                return mustCommit ? OracleDecision.PlayCard : OracleDecision.Wait;

            default:
                return OracleDecision.Wait;
        }
    }
}
