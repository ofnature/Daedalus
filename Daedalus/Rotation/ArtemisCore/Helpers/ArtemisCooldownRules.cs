using System;
using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>What to do with the Beast Mode button this frame.</summary>
public enum BeastModeUse
{
    None,

    /// <summary>On ourselves (the skins, Seedsower, Scouring Ash).</summary>
    Self,

    /// <summary>At the enemy (Soul Crush).</summary>
    Enemy,
}

public enum ShieldChargeUse
{
    None,

    /// <summary>Rush to a target that is a run away.</summary>
    GapClose,

    /// <summary>In melee, with a charge to spare.</summary>
    Damage,
}

/// <summary>
/// When the Beastmaster's other buttons go out: Rally, Rallying Cheer, Shield Charge, Borrow, Beast Mode, and the
/// Crucible's Snarl, Challenge, Parting Blow and release rules. Without a gauge, "the axes are off cooldown and still
/// refused" stands in for "out of TP".
/// </summary>
public static class ArtemisCooldownRules
{
    /// <summary>How long an axe or Trick must sit refused but off cooldown to count as out of TP (animation locks are not).</summary>
    public const double StarvedSeconds = 1.0;

    /// <summary>Mastered Instinct to bank before Rally while pairing with Trick: Rally is 40 TP plus 70 per diamond.</summary>
    public const int RallyMinMastered = 2;

    public const int MaxMastered = 3;

    /// <summary>Reach of the axes; inside it Shield Charge has nowhere to carry the beastmaster.</summary>
    public const float MeleeYalms = 3f;

    public const float SeedsowerYalms = 6f;

    /// <summary>Below this the defensive skins are worth pressing.</summary>
    public const float SkinHpPct = 0.80f;

    /// <summary>
    /// Rally (Lv28) refills TP right after an axe has emptied the bar. While pairing it waits for
    /// <see cref="RallyMinMastered"/> (our own count); with no pairing no diamonds are coming.
    /// </summary>
    public static bool ShouldRally(
        bool enabled, bool ready, double axeStarvedSeconds, bool pairing, int masteredEstimate)
        => enabled && ready && axeStarvedSeconds >= StarvedSeconds
           && (!pairing || masteredEstimate >= RallyMinMastered);

    /// <summary>Level at which 250 TP turns the axes into their upgraded forms (trait Instinctual Mastery).</summary>
    public const byte UpgradeLevel = 50;

    /// <summary>At 50 all three diamonds (40 + 3 x 70 = 250 upgrades the axes); below it two is a full-strength axe.</summary>
    public static int RallyMinMasteredFor(byte level) => level >= UpgradeLevel ? MaxMastered : RallyMinMastered;

    /// <summary>
    /// Rally from the gauge: only below 100 TP. With a familiar it waits for the diamonds, and at level 50 also for a lit
    /// half: Rally is the middle step of the infinitive combo, and rallied earlier the 250 TP axe is spent lighting the half.
    /// </summary>
    /// <remarks>
    /// With no familiar but diamonds banked, the beast is usually between swaps, so Rally waits up to
    /// <see cref="RallyHoldForFamiliarSeconds"/> for it.
    /// </remarks>
    public static bool ShouldRallyFromGauge(
        bool enabled, bool ready, int tp, int masteredInstinct, byte level, bool hasFamiliar, bool halfLit = false,
        double secondsWithoutFamiliar = double.MaxValue)
        => enabled && ready && tp < ArtemisGauge.MinSpendTp
           && (hasFamiliar
               ? masteredInstinct >= RallyMinMasteredFor(level) && (level < UpgradeLevel || halfLit)
               : masteredInstinct == 0 || secondsWithoutFamiliar >= RallyHoldForFamiliarSeconds);

    public const double RallyHoldForFamiliarSeconds = 20;

    /// <summary>
    /// The infinitive combo's window is open: level 50, half the Compass lit, and 250 TP in hand or three diamonds and
    /// Rally ready. For its 7 s nothing but Rally and the finisher goes out.
    /// </summary>
    public static bool InfinitiveWindowOpen(byte level, ArtemisGauge gauge, bool rallyReady)
        => level >= UpgradeLevel
           && gauge.HasHalf
           && (gauge.Tp >= ArtemisGauge.MaxTp || (gauge.MasteredInstinct >= MaxMastered && rallyReady));

    /// <summary>Rallying Cheer from the gauge: the familiar is out and cannot afford a Trick.</summary>
    public static bool ShouldRallyingCheerFromGauge(bool enabled, bool ready, bool hasFamiliar, int petTp)
        => enabled && ready && hasFamiliar && petTp < ArtemisGauge.MinSpendTp;

    /// <summary>
    /// The level 50 finisher: with half the centre lit and 250 TP, the other half's upgraded skill completes
    /// Universality. Returns the base axe to press (the game substitutes the upgrade), or None.
    /// </summary>
    /// <remarks>
    /// Of each pair of upgrades one rushes 25y at the target; the other does the same damage in place, so those are
    /// chosen: Calamity through Gale Axe, Risen Fall through Spinning Axe.
    /// </remarks>
    public static InstinctAffinity FinisherAxe(byte level, ArtemisGauge gauge)
    {
        if (level < UpgradeLevel || gauge.Tp < ArtemisGauge.MaxTp)
            return InstinctAffinity.None;

        return gauge.Affinity switch
        {
            InstinctAffinity.Sunstrider => InstinctAffinity.Volant,    // Gale Axe -> Calamity (Moonstalker)
            InstinctAffinity.Moonstalker => InstinctAffinity.Eldritch, // Spinning Axe -> Risen Fall (Sunstrider)
            _ => InstinctAffinity.None,
        };
    }

    /// <summary>The clockwise neighbour of the lit Heart, which completes an intentional combo; None when no Heart is lit.</summary>
    public static InstinctAffinity AnswerFromGauge(ArtemisGauge gauge)
        => gauge.HasHeart ? BSTActions.NextInCycle(gauge.Affinity) : InstinctAffinity.None;

    /// <summary>Second Board final boss: Loosefrox, the worm Chewchum, and the small bombs (BNpcBase ids).</summary>
    public const uint LoosefroxBaseId = 0x4C65, ChewchumBaseId = 0x4C66, SmallBombBaseId = 0x4C69;

    /// <summary>Loosefrox's Gobbieboom Barrage that drops the small bombs (3 s cast; the bombs appear about 4 s after it starts).</summary>
    public const uint SmallBombBarrageCastId = 50446;

    /// <summary>The hold lasts this long after the Barrage cast ends, bridging the gap before the bombs appear.</summary>
    public const double BarrageBridgeSeconds = 3;

    /// <summary>
    /// The bomb push: a small bomb knocked into Chewchum's quicksand stuns it, and every damaging hit rolls a bomb 4 y
    /// away from the hitter. From the Barrage cast until no small bomb is targetable or Minerva puts Chewchum first, the
    /// familiar is sent away and only the 1-2-3 combo goes out; Minerva picks the target. Only while Minerva runs this
    /// fight's module.
    /// </summary>
    public static bool HoldsForBombPush(
        bool onBoard, string fightModule, double secondsSinceBarrageCast, bool smallBombsUp, bool wormFirst)
        => onBoard && fightModule == MinervaLoosefroxModule && !wormFirst
           && (smallBombsUp || secondsSinceBarrageCast <= BarrageBridgeSeconds);

    /// <summary>Minerva's module for this fight, by type name (its own spelling).</summary>
    public const string MinervaLoosefroxModule = "LooserfroxInkyjots";

    /// <summary>
    /// A link held for its partner goes out anyway once the live chain has this little of its 7 s left, rather than
    /// let it lapse; pressing late gives the familiar time to reach its Trick.
    /// </summary>
    public const float ChainSaveSeconds = 2f;

    public static bool SavesChain(bool chainLive, float secondsLeft) => chainLive && secondsLeft <= ChainSaveSeconds;

    /// <summary>
    /// The colour of your link that keeps a live chain going: with a Heart lit, its clockwise neighbour; with none, the
    /// colour just before the familiar's Trick so the Trick after it is intentional. Otherwise any ready axe, or None.
    /// </summary>
    public static InstinctAffinity ExtensionAffinity(
        InstinctAffinity litHeart, InstinctAffinity petTrick, Func<InstinctAffinity, bool> ready)
    {
        var preferred = IsHeart(litHeart) ? BSTActions.NextInCycle(litHeart) : BSTActions.PreviousInCycle(petTrick);
        if (preferred != InstinctAffinity.None && ready(preferred))
            return preferred;

        foreach (var affinity in HeartOrder)
            if (ready(affinity))
                return affinity;
        return InstinctAffinity.None;
    }

    /// <summary>
    /// The familiar's Trick would complete an intentional combo now (the lit Heart is just before its colour), so it goes
    /// at once without waiting for an axe; the familiar finishing a combo banks Natural Instinct.
    /// </summary>
    public static bool TrickWouldBeIntentional(InstinctAffinity litHeart, InstinctAffinity petTrick)
        => IsHeart(litHeart) && petTrick != InstinctAffinity.None && BSTActions.NextInCycle(litHeart) == petTrick;

    /// <summary>
    /// The level 50 infinity line (TPLemontFFXIV's board guides): with two diamonds and a pet charge, answer the Trick
    /// with the colour just before it, Rallying Cheer, the same Trick again (intentional, lights the half), Rally, then
    /// the other half's skill. Needs Rally, Rallying Cheer and the pet charge (Cheer's 30 + 70 reaches a Trick).
    /// </summary>
    public static bool UsesInfinityLine(byte level, ArtemisGauge gauge, bool rallyReady, bool cheerReady)
        => level >= UpgradeLevel && gauge.MasteredInstinct == MaxMastered - 1 && gauge.NaturalInstinct >= 1
           && rallyReady && cheerReady;

    /// <summary>On the infinity line Rallying Cheer is kept to pay for the second Trick.</summary>
    public static bool HoldsCheerForInfinityLine(bool lineActive, InstinctAffinity litHeart, InstinctAffinity petTrick)
        => lineActive && !TrickWouldBeIntentional(litHeart, petTrick);

    private static bool IsHeart(InstinctAffinity a)
        => a is InstinctAffinity.Volant or InstinctAffinity.Rampant or InstinctAffinity.Durant or InstinctAffinity.Eldritch;

    private static readonly InstinctAffinity[] HeartOrder =
        [InstinctAffinity.Volant, InstinctAffinity.Rampant, InstinctAffinity.Durant, InstinctAffinity.Eldritch];

    /// <summary>The Compass moved since Trick was sent: the familiar's skill has landed.</summary>
    public static bool GaugeMovedSinceTrick(ArtemisGauge atTrick, ArtemisGauge now)
        => now.ChainCount != atTrick.ChainCount || now.Affinity != atTrick.Affinity;

    /// <summary>Rallying Cheer (Lv40) refills the familiar's TP, which Trick spends.</summary>
    public static bool ShouldRallyingCheer(bool enabled, bool ready, bool hasFamiliar, double trickStarvedSeconds)
        => enabled && ready && hasFamiliar && trickStarvedSeconds >= StarvedSeconds;

    /// <summary>Beyond this edge distance the target is a run away and Shield Charge closes it.</summary>
    public const float ShieldChargeGapYalms = 5f;

    /// <summary>
    /// Shield Charge (Lv24, 3 charges from Lv36): gap close when the target is 5-20y off and the dash is safe; damage in
    /// melee only while a charge stays banked for the next gap.
    /// </summary>
    public static ShieldChargeUse DecideShieldCharge(
        bool enabled, bool gapCloseEnabled, bool ready, int charges, float edgeDistanceYalms, float rangeYalms, bool dashSafe)
    {
        if (!enabled || !ready || charges <= 0)
            return ShieldChargeUse.None;

        if (edgeDistanceYalms >= ShieldChargeGapYalms)
            return gapCloseEnabled && dashSafe && edgeDistanceYalms <= rangeYalms ? ShieldChargeUse.GapClose : ShieldChargeUse.None;

        return edgeDistanceYalms <= MeleeYalms && charges >= 2 ? ShieldChargeUse.Damage : ShieldChargeUse.None;
    }

    /// <summary>
    /// Borrow (Lv22) takes the familiar's Kinship, turning Beast Mode into that kin's action. It needs One with Nature,
    /// like Tempered Release, so it never goes ahead of a release still owed.
    /// </summary>
    public static bool ShouldBorrow(bool enabled, bool ready, bool hasFamiliar, bool releaseOwed)
        => enabled && ready && hasFamiliar && !releaseOwed;

    // Crucible tanking: HP does not refill between a board's battles. The beastmaster's death ends the run, a
    // familiar's costs one beast of the roster, so the familiar tanks (Snarl on cooldown, its Cover takes all the
    // beastmaster's damage for 45 s) and Challenge only rescues a familiar about to fall.

    /// <summary>A familiar under this much HP on a board is about to fall: spend it before it does.</summary>
    public const float FamiliarFallingHpPct = 0.20f;

    /// <summary>The falling line's floor above Standard, where familiars drop from 20% to 0 before a Parting Blow lands.</summary>
    public const float DegreeFallingHpPct = 0.35f;

    /// <summary>The falling line's floor for the board's degree (0 Standard, 1-3 First-Third Degree).</summary>
    public static float FallingFloor(int degree) => degree > 0 ? DegreeFallingHpPct : FamiliarFallingHpPct;

    /// <summary>
    /// Crucible: the familiar is about to fall, so its Tempered Release and then Parting Blow go first. Parting Blow
    /// retreats the familiar, which keeps its last HP for later. 0 HP is already fallen.
    /// </summary>
    /// <remarks>
    /// Not while the beastmaster is critical (the familiar's Cover is all that protects them), not with a tankbuster or
    /// coverable raidwide due (it is kept to take it), and not when no other horn is ready (<paramref name="replacementReady"/>).
    /// <paramref name="fallingLine"/> is <see cref="FallingLine"/>.
    /// </remarks>
    public static bool IsFamiliarFalling(
        bool enabled, bool onBoard, float familiarHpPct, float selfHpPct = 1f, float secondsUntilTankbuster = float.MaxValue,
        float fallingLine = FamiliarFallingHpPct, float secondsUntilRaidwide = float.MaxValue, bool replacementReady = true)
        => enabled && onBoard && familiarHpPct > 0f && familiarHpPct < fallingLine
           && replacementReady
           && selfHpPct > SelfCriticalHpPct
           && secondsUntilTankbuster > TankbusterLeadSeconds
           && secondsUntilRaidwide > RaidwideLeadSeconds;

    /// <summary>A raidwide due within this many seconds is Snarled onto any standing familiar, whose Cover takes the beastmaster's share.</summary>
    public const float RaidwideLeadSeconds = 10f;

    /// <summary>
    /// Raidwides Cover does not take, by action id (Durga's Atomic Ray, Second Master's Board). Knockback raidwides are
    /// not here: their damage is covered, only the push is not.
    /// </summary>
    public static readonly System.Collections.Generic.IReadOnlySet<uint> UncoverableRaidwides =
        new System.Collections.Generic.HashSet<uint> { 49272 };

    /// <summary>
    /// <paramref name="seconds"/>, or <see cref="float.MaxValue"/> when the boss engine names an uncoverable raidwide
    /// (<paramref name="actionId"/> 0 means not named and reads as coverable).
    /// </summary>
    public static float CoverableRaidwideSeconds(float seconds, uint actionId)
        => UncoverableRaidwides.Contains(actionId) ? float.MaxValue : seconds;

    /// <summary>Retreat with room for this many of the biggest recent hits still to land.</summary>
    public const float FallingHitMargin = 1.5f;

    /// <summary>Retreat with this many seconds of HP left at the current loss rate (a weave slot plus the order).</summary>
    public const float FallingLeadSeconds = 4f;

    /// <summary>The falling line is never raised past this.</summary>
    public const float FallingLineMax = 0.5f;

    /// <summary>
    /// Where "falling" starts: the floor, raised to <see cref="FallingHitMargin"/> of the biggest recent hit and to
    /// <see cref="FallingLeadSeconds"/> of HP at the current loss rate, capped at <see cref="FallingLineMax"/>.
    /// </summary>
    public static float FallingLine(float biggestRecentHitPct, float lossPerSecond, float floor = FamiliarFallingHpPct)
        => System.Math.Min(FallingLineMax, System.Math.Max(floor,
            System.Math.Max(biggestRecentHitPct * FallingHitMargin, lossPerSecond * FallingLeadSeconds)));

    /// <summary>A tankbuster due within this many seconds is Snarled onto any standing familiar (Minerva warns 4.5-8.7 s ahead).</summary>
    public const float TankbusterLeadSeconds = 10f;

    /// <summary>
    /// Parting Blow (and Wespe's Final Sting) when chosen, or when the familiar is falling. The setting counts off a
    /// board only; on a board the board's own rules decide.
    /// </summary>
    public static bool AllowsPartingBlow(bool enabled, bool familiarFalling, bool onBoard = false)
        => (enabled && !onBoard) || familiarFalling;

    /// <summary>
    /// This fight gets the Wespe's Final Sting and the cycle that brings it out: on the First Board only the Ogre and the
    /// final boss, elsewhere every fight, and every fight on a degree above Standard.
    /// </summary>
    public static bool WespeStingFight(int boardIndex, bool ogreFight, bool finalBoss, int degree = 0)
        => degree > 0 || boardIndex != Daedalus.Data.CrucibleAutoPilotRules.FirstBoardIndex || ogreFight || finalBoss;

    /// <summary>On a degree above Standard, Final Sting goes as soon as the Wespe is out rather than at the 30% kill line.</summary>
    public static bool StingsAtOnce(int degree) => degree > 0;

    /// <summary>In the Bone Knight fight a returning Wespe comes out only once his Forward Guard has been seen: its second sting is for him.</summary>
    public static bool CyclesToWespeInKnightFight(bool knightFight, bool guardSeen) => !knightFight || guardSeen;

    /// <summary>
    /// A falling familiar whose Parting Blow is on cooldown is swapped out with another horn instead.
    /// <paramref name="familiarFalling"/> already requires a replacement horn to be ready.
    /// </summary>
    public static bool ShouldSwapOutFalling(bool familiarFalling, bool partingBlowReady) => familiarFalling && !partingBlowReady;

    /// <summary>
    /// On a board, Parting Blow the familiar out (after its Tempered Release, which the caller waits for) to bring the
    /// next horn, until the Wespe is out. Never with no other horn ready, or with a raidwide, tankbuster or wisp due.
    /// </summary>
    public static bool CyclesToWespe(
        bool onBoard, bool wespeWaiting, bool wespeOut, bool replacementReady, float secondsUntilRaidwide,
        float secondsUntilTankbuster)
        => onBoard && wespeWaiting && !wespeOut && replacementReady
           && secondsUntilRaidwide > RaidwideLeadSeconds && secondsUntilTankbuster > TankbusterLeadSeconds;

    /// <summary>Challenge only to save a familiar this low, and only while the beastmaster is above <see cref="ChallengeMinSelfHpPct"/>.</summary>
    public const float ChallengeFamiliarBelowHpPct = 0.25f;

    public const float ChallengeMinSelfHpPct = 0.70f;

    /// <summary>The same line as "falling", so a familiar is always either Snarled or spent.</summary>
    public const float SnarlMinFamiliarHpPct = FamiliarFallingHpPct;

    /// <summary>At or below this the beastmaster is critical: Snarl onto any familiar still standing.</summary>
    public const float SelfCriticalHpPct = 0.30f;

    /// <summary>
    /// Crucible: the enemy turned onto a familiar about to fall, so Challenge takes it back (top enmity for 30 s; also
    /// ends the familiar's Cover).
    /// </summary>
    public static bool ShouldChallenge(
        bool enabled, bool onBoardInBattle, bool ready, bool hasFamiliar, bool enemyOnFamiliar, float familiarHpPct, float selfHpPct)
        => enabled && onBoardInBattle && ready && hasFamiliar
           && enemyOnFamiliar
           && familiarHpPct < ChallengeFamiliarBelowHpPct
           && selfHpPct >= ChallengeMinSelfHpPct;

    /// <summary>Crucible: Snarl whenever ready and the familiar can still soak (Threaten 15 s, Cover 45 s).</summary>
    public static bool ShouldSnarl(
        bool enabled, bool onBoardInBattle, bool ready, bool hasFamiliar, float familiarHpPct, float selfHpPct = 1f,
        float secondsUntilTankbuster = float.MaxValue, float fallingLine = SnarlMinFamiliarHpPct,
        float secondsUntilRaidwide = float.MaxValue)
        => enabled && onBoardInBattle && ready && hasFamiliar
           && (familiarHpPct >= fallingLine
               || (familiarHpPct > 0f && (selfHpPct <= SelfCriticalHpPct
                                          || secondsUntilTankbuster <= TankbusterLeadSeconds
                                          || secondsUntilRaidwide <= RaidwideLeadSeconds)));

    /// <summary>
    /// Legendary with the beastmaster tanking: Challenge whenever the enemy is not on the beastmaster, so no familiar takes
    /// a hit and Selfless holds. Not while critical: then Snarl's Cover saves the run and Challenge would end it.
    /// </summary>
    public static bool ShouldChallengeToTank(bool enabled, bool onBoardInBattle, bool ready, bool enemyOnBeastmaster, float selfHpPct)
        => enabled && onBoardInBattle && ready && !enemyOnBeastmaster && selfHpPct > SelfCriticalHpPct;

    /// <summary>Third Board's Siren Piece, her Crawling Piece add (BNpcName rows) and her Summon cast (2.7 s).</summary>
    public const uint SirenNameId = 14583, CrawlingPieceNameId = 14586, SirenSummonActionId = 48567;

    /// <summary>
    /// First Master's Board's Morbol Piece and its Seedling Pieces (BNpcName rows). Seedlings come in waves, and every hit
    /// of theirs stacks a Poison (5141) that outlives them.
    /// </summary>
    public const uint MorbolPieceNameId = 14599, SeedlingPieceNameId = 14600;

    /// <summary>
    /// First Master's Board's Treant Piece and its Slug Pieces (BNpcName rows). Six slugs per wave, spread over about 20
    /// yalms; they hold about 5 s, then crawl in.
    /// </summary>
    public const uint TreantPieceNameId = 14618, SlugPieceNameId = 14619;

    /// <summary>
    /// A wisp reaches the Ogre and blows up (whole arena, Vulnerability Up on whoever it hits) this long after it appears,
    /// wherever it starts.
    /// </summary>
    public const double WispWalkSeconds = 19.0;

    /// <summary>The familiar's Cover on the beastmaster (from Snarl): it takes their damage, and their debuffs with it.</summary>
    public const uint CoveredStatusId = 2413;

    /// <summary>Seconds until the first of these wisps (seconds since each appeared) blows up; MaxValue with none.</summary>
    public static float WispArrivalSeconds(IEnumerable<double> secondsSinceAppeared)
    {
        var soonest = float.MaxValue;
        foreach (var age in secondsSinceAppeared)
            soonest = System.Math.Min(soonest, (float)System.Math.Max(0.0, WispWalkSeconds - age));
        return soonest;
    }

    /// <summary>
    /// Snarl so the familiar's Cover is up when a wisp blows up, so the Vulnerability Up lands on the familiar (one on
    /// the beastmaster costs Unbeastable). Only within the raidwide lead, and when the current Cover would not last.
    /// </summary>
    public static bool ShouldSnarlForWisp(
        bool enabled, bool ready, bool familiarOut, float familiarHpPct, float wispIn, float coverLeft)
        => enabled && ready && familiarOut && familiarHpPct > 0f
           && wispIn <= RaidwideLeadSeconds && coverLeft < wispIn + 1f;

    /// <summary>
    /// First Board's Bone Knight (BNpcName), his Forward Guard cast and its Directional Parry status: it blocks everything
    /// from the front and faces whoever holds him, but not the familiar's damage.
    /// </summary>
    public const uint BoneKnightNameId = 14531, ForwardGuardCastId = 46864, ForwardGuardStatusId = 680;

    /// <summary>Guard up: Snarl at the Bone Knight unless he is on the familiar, so he turns and the beastmaster hits his back.</summary>
    public static bool ShouldSnarlBoneKnight(bool enabled, bool ready, bool familiarOut, float familiarHpPct, bool knightOnFamiliar)
        => enabled && ready && familiarOut && familiarHpPct > 0f && !knightOnFamiliar;

    /// <summary>First Board's final boss Pas de Seul and the succubus mage / knight it brings (BNpcName rows).</summary>
    public const uint PasDeSeulNameId = 14541, SuccubusMageNameId = 14542, SuccubusKnightNameId = 14543;

    /// <summary>
    /// Pas de Seul on a degree: until her succubi have come (once, about 49 s in) and died, the beast out is kept for a
    /// later battle and the beastmaster takes every hit, so the Behemoth's Meteor is there for the succubi.
    /// </summary>
    public static bool KeepsBeastForSuccubi(int degree, bool pasDeSeulFight, bool succubiSeen, int succubiUp)
        => degree > 0 && pasDeSeulFight && !(succubiSeen && succubiUp == 0);

    /// <summary>
    /// A tankbuster cast at the beastmaster is hers to answer with an item only when nothing else takes it: no Cover on
    /// her, and no spendable beast out to Snarl into the hit.
    /// </summary>
    public static bool BusterIsTheBeastmasters(bool castAtBeastmaster, float coverLeft, bool beastOut, bool beastOutIsKept)
        => castAtBeastmaster && coverLeft <= 0f && (!beastOut || beastOutIsKept);

    /// <summary>
    /// Hold the Behemoth's Meteor for the succubi: until they come, then until they close in
    /// (<see cref="MitelingsBunchedYalms"/>) or <see cref="MeteorWaitsForMitelingsSeconds"/> passes. Not when the
    /// familiar is falling.
    /// </summary>
    public static bool HoldMeteorForSuccubi(
        int degree, int? bestiaryNo, bool pasDeSeulFight, bool succubiSeen, int succubiUp, bool succubiBunched,
        double secondsSinceSuccubiUp, bool familiarFalling)
    {
        if (degree <= 0 || !pasDeSeulFight || bestiaryNo != BehemothBestiaryNo || familiarFalling)
            return false;
        if (succubiUp > 0)
            return !succubiBunched && secondsSinceSuccubiUp < MeteorWaitsForMitelingsSeconds;
        return !succubiSeen;
    }

    /// <summary>First Board's Ogre Piece and its Wisp / Great Wisp Pieces (BNpcName rows).</summary>
    public const uint OgrePieceNameId = 14538, WispPieceNameId = 14539, GreatWispPieceNameId = 14748;

    /// <summary>
    /// The Ogre's Burning Ward (46918) begins 52-55 s into the fight whatever its HP: the Ogre goes untargetable and the
    /// wisps march. Final Sting goes in the window before it rather than waiting for 30%.
    /// </summary>
    public const double OgreWardAtSeconds = 52, StingBeforeWardSeconds = 8;

    /// <summary>The Mantis (Bestiary 16): its Eerie Soundwave puts +10% physical vulnerability on the enemy for 30 s.</summary>
    public const int MantisBestiaryNo = 16;

    /// <summary>The Mantis lets its Soundwave go at this target HP, a little above the sting's 30%, so the swap to the Wespe is done as the sting comes due.</summary>
    public const float MantisReleaseAtTargetHpPct = 0.35f;

    /// <summary>Against the Ogre the Mantis lets go this long before the ward, so the Wespe is out for the sting window.</summary>
    public const double MantisBeforeWardSeconds = 14;

    /// <summary>
    /// Whether the Mantis may use its Tempered Release now. In a sting fight with the Wespe waiting it holds the Soundwave
    /// so Final Sting lands inside the 30 s vulnerability. A falling Mantis lets go at once.
    /// </summary>
    public static bool MantisReleasesNow(
        bool stingFight, bool wespeWaiting, bool falling, float targetHpPct, bool ogreFight, double secondsIn)
        => !stingFight || !wespeWaiting || falling
           || (targetHpPct > 0f && targetHpPct <= MantisReleaseAtTargetHpPct)
           || (ogreFight && secondsIn >= OgreWardAtSeconds - MantisBeforeWardSeconds && secondsIn < OgreWardAtSeconds);

    /// <summary>Final Sting goes now in the Ogre fight: in the seconds before Burning Ward.</summary>
    public static bool StingBeforeOgreWard(bool ogreFight, double secondsIn)
        => ogreFight && secondsIn >= OgreWardAtSeconds - StingBeforeWardSeconds && secondsIn < OgreWardAtSeconds;

    /// <summary>
    /// On a degree the Ogre fight keeps a familiar for the wisps until the wisp phase is over: its Parting Blow kills the
    /// Great Wisp before it reaches the Ogre. No Parting Blow to cycle to the Wespe meanwhile.
    /// </summary>
    public static bool OgreKeepsFamiliarForWisps(bool ogreFight, int degree, bool wispPhaseOver)
        => ogreFight && degree > 0 && !wispPhaseOver;

    /// <summary>The Wespe's Final Sting (it dies with it) waits while no other horn could come out after it.</summary>
    public static bool OgreHoldsStingForWisps(bool ogreFight, int degree, bool wispPhaseOver, bool replacementReady)
        => OgreKeepsFamiliarForWisps(ogreFight, degree, wispPhaseOver) && !replacementReady;

    /// <summary>Parting Blow's damage on D3, kept a little under the observed 674 plain and 1,109 with Lingering Vantage.</summary>
    public const uint PartingBlowDamage = 650, PartingBlowVantageDamage = 1050;

    /// <summary>
    /// Parting Blow the Great Wisp once the Blow would finish it. Never a Blow that cannot kill it: that spends the
    /// familiar whose Cover could take the blast.
    /// </summary>
    public static bool ShouldPartingBlowGreatWisp(
        bool onBoard, bool familiarOut, bool blowReady, uint greatWispHp, bool hasVantage)
        => onBoard && familiarOut && blowReady && greatWispHp > 0
           && greatWispHp <= (hasVantage ? PartingBlowVantageDamage : PartingBlowDamage);

    /// <summary>
    /// Casts the familiar must not be out for: Curtains for Rank 5 kills a rank-25 familiar outright; Molten Metal and
    /// Beastly Aura kill a familiar that Covers them. Parting Blow sends it away, and no Snarl goes out while one is cast.
    /// </summary>
    public static readonly IReadOnlySet<uint> SendFamiliarAwayCastIds = new HashSet<uint>
    {
        49428, 49429,               // Curtains for Rank 5
        49465, 49466, 49467, 49468, // Molten Metal
        48607, 49452, 49453,        // Beastly Aura
    };

    /// <summary>Parting Blow hits 8 yalms round its target.</summary>
    public const float PartingBlowSplashYalms = 8f;

    /// <summary>Whether a Parting Blow at <paramref name="target"/> would catch a Zu egg.</summary>
    public static bool PartingBlowBreaksEgg(IReadOnlyList<System.Numerics.Vector2> eggs, System.Numerics.Vector2 target)
        => SplashBreaksEgg(eggs, target, PartingBlowSplashYalms);

    /// <summary>
    /// The Siren on Legendary: the familiar holds her from her Summon cast until every Crawling Piece is dead. A crawler
    /// goes for whoever holds the Siren and binds on contact, which costs Unbeastable on the beastmaster.
    /// </summary>
    public static bool SirenFamiliarHolds(bool summonCasting, bool crawlerAlive) => summonCasting || crawlerAlive;

    /// <summary>Lingering Vantage on the beastmaster, from Tempered Release: the next Parting Blow deals 1,500 instead of 1,000.</summary>
    public const uint LingeringVantageStatusId = 4614;

    /// <summary>The Siren's Shambling Piece adds (Summon brings three, with one Crawling Piece).</summary>
    public const uint ShamblingPieceNameId = 14585;

    /// <summary>Zu piece (Third Board elite).</summary>
    public const uint ZuNameId = 14572;

    public const float ZuReleaseAtHpPct = 0.15f;

    /// <summary>
    /// Hold Tempered Release (and so Parting Blow) while the Zu lives above <see cref="ZuReleaseAtHpPct"/>, whatever is
    /// targeted: every egg a release AoE breaks makes the Zu stronger. Not when the familiar is falling.
    /// <paramref name="zuHpPct"/> is null when no Zu is in the fight.
    /// </summary>
    public static bool HoldReleaseAtZu(bool onBoard, float? zuHpPct, bool familiarFalling)
        => onBoard && zuHpPct is > ZuReleaseAtHpPct && !familiarFalling;

    /// <summary>Banemite Piece (First Board battle 4) and its Miteling Piece adds.</summary>
    public const uint BanemitePieceNameId = 14536, MitelingPieceNameId = 14537;

    /// <summary>Behemoth (bestiary 50): its Tempered Release is Meteor, a big AoE that one-shots adds.</summary>
    public const int BehemothBestiaryNo = 50;

    /// <summary>The Mitelings come on a timer, not at an HP mark: three at 56 s into the fight, three more at 113 s.</summary>
    public const double MitelingFirstWaveSeconds = 56, MitelingWaveEverySeconds = 57;

    /// <summary>Meteor always waits for the first wave; a later wave only when it is due within this long.</summary>
    public const double MeteorHoldsForWaveSeconds = 30;

    /// <summary>
    /// Once a wave is up, Meteor waits this long at most for the Mitelings to gather: one stands about 5 s before it
    /// moves and reaches 10 yalms of the Banemite about 6-7 s after it became targetable.
    /// </summary>
    public const double MeteorWaitsForMitelingsSeconds = 9;

    /// <summary>Or until every Miteling is this close to the Meteor's target.</summary>
    public const float MitelingsBunchedYalms = 10f;

    /// <summary>At or below this the Banemite is nearly dead: Meteor finishes it instead of waiting.</summary>
    public const float MeteorAtBanemiteHpPct = 0.15f;

    /// <summary>Seconds until the next Miteling wave, <paramref name="secondsIn"/> seconds into the Banemite fight.</summary>
    public static double SecondsToNextMitelingWave(double secondsIn)
        => secondsIn < MitelingFirstWaveSeconds
            ? MitelingFirstWaveSeconds - secondsIn
            : MitelingWaveEverySeconds - ((secondsIn - MitelingFirstWaveSeconds) % MitelingWaveEverySeconds);

    public const int ZizBestiaryNo = 21;

    /// <summary>Beasts whose Tempered Release is kept for the Banemite's Mitelings: the Behemoth's Meteor and the Ziz's petrifying cone.</summary>
    public static bool ReleaseIsForAdds(int? bestiaryNo) => bestiaryNo is BehemothBestiaryNo or ZizBestiaryNo;

    /// <summary>
    /// A beast the plan keeps for later and has no use for in this battle (CrucibleDegreeTeams.LeavesAtOnce) is sent off
    /// with Parting Blow once its release is spent, once a fight, and only with another horn ready.
    /// </summary>
    public static bool LeavesNow(bool onBoard, bool planSaysLeave, bool alreadyLeftThisFight, bool replacementReady)
        => onBoard && planSaysLeave && !alreadyLeftThisFight && replacementReady;

    /// <summary>
    /// The battle's tankbuster beast (CrucibleDegreeTeams.BusterBeast) is not retreated, however low, until every
    /// tankbuster it is there for has been cast and landed.
    /// </summary>
    public static bool HoldsBusterBeast(int? busterBeastNo, int? familiarNo, int bustersCast, int bustersWanted, bool busterCasting)
        => busterBeastNo is { } no && familiarNo == no && (bustersCast < bustersWanted || busterCasting);

    /// <summary>
    /// While the tankbuster beast is held and low, Challenge takes the enemy off it (and ends its Cover). Not with the
    /// tankbuster on its way: then it Snarls.
    /// </summary>
    public static bool ChallengesForBusterBeast(
        bool enabled, bool ready, bool heldForBuster, bool enemyOnFamiliar, float familiarHpPct, float fallingLine,
        float selfHpPct, float secondsUntilTankbuster)
        => enabled && ready && heldForBuster && enemyOnFamiliar && familiarHpPct < fallingLine
           && selfHpPct > SelfCriticalHpPct && secondsUntilTankbuster > TankbusterLeadSeconds;

    /// <summary>
    /// Hold the Meteor (or Ziz cone) for the Mitelings: with none up, for the first wave or one due within
    /// <see cref="MeteorHoldsForWaveSeconds"/>; with a wave up, until they bunch or
    /// <see cref="MeteorWaitsForMitelingsSeconds"/> passes. Not when the Banemite is nearly dead or the familiar is
    /// falling. <paramref name="banemiteHpPct"/> is null when no Banemite is in the fight.
    /// </summary>
    public static bool HoldMeteorForMitelings(
        bool onBoard, int? bestiaryNo, float? banemiteHpPct, int mitelingsUp, bool mitelingsBunched,
        double secondsSinceMitelingsUp, double secondsIn, bool familiarFalling)
    {
        if (!onBoard || !ReleaseIsForAdds(bestiaryNo) || banemiteHpPct is not > MeteorAtBanemiteHpPct || familiarFalling)
            return false;
        if (mitelingsUp > 0)
            return !mitelingsBunched && secondsSinceMitelingsUp < MeteorWaitsForMitelingsSeconds;
        return secondsIn < MitelingFirstWaveSeconds || SecondsToNextMitelingWave(secondsIn) <= MeteorHoldsForWaveSeconds;
    }

    /// <summary>Ymir Piece, its shell and the Sahagin Piece (Third Board battle 15).</summary>
    public const uint YmirPieceNameId = 14569, YmirShellNameId = 14570, SahaginPieceNameId = 14571;

    /// <summary>Vulnerability Down: on the Ymir while it sits in a shell (from BossMod's YmirPiece module).</summary>
    public const uint YmirShelledStatusId = 2198;

    /// <summary>Diremite (bestiary 8): its Tempered Release binds for 30 s. Ice Golem (47): Soul Crush to borrow.</summary>
    public const int DiremiteBestiaryNo = 8, IceGolemBestiaryNo = 47;

    /// <summary>What the familiar's Tempered Release does in the Ymir fight (<see cref="YmirReleasePlan"/>).</summary>
    public enum YmirRelease
    {
        Normal,
        /// <summary>Held, and owed: Parting Blow waits for it.</summary>
        Hold,
        /// <summary>Never pressed, and not owed: Parting Blow does not wait for it.</summary>
        Never,
        AtShell,
        AtYmir,
    }

    /// <summary>
    /// Ymir plan on a degree: the Wespe's Final Sting at the shell; the Ice Golem's release never pressed; the Diremite's
    /// 30 s Bind held until the shell breaks, then at the Ymir, which cannot return to a shell while bound.
    /// </summary>
    public static YmirRelease YmirReleasePlan(int? bestiaryNo, bool shelled) => bestiaryNo switch
    {
        Daedalus.Rotation.ArtemisCore.Modules.DamageModule.WespeBestiaryNo => shelled ? YmirRelease.AtShell : YmirRelease.Normal,
        IceGolemBestiaryNo => YmirRelease.Never,
        DiremiteBestiaryNo => shelled ? YmirRelease.Hold : YmirRelease.AtYmir,
        _ => YmirRelease.Normal,
    };

    /// <summary>
    /// The Ice Golem's Parting Blow goes at the Ymir as soon as its shell breaks, so the Diremite comes out to bind it.
    /// Until then the Ice Golem stays out holding the Sahagin.
    /// </summary>
    public static bool YmirPartingBlowNow(int? bestiaryNo, bool shelled) => bestiaryNo == IceGolemBestiaryNo && !shelled;

    /// <summary>The Ice Golem's Parting Blow waits while the Ymir is shelled; a falling Ice Golem still retreats.</summary>
    public static bool YmirHoldsPartingBlow(int? bestiaryNo, bool shelled, bool falling)
        => bestiaryNo == IceGolemBestiaryNo && shelled && !falling;

    /// <summary>No instinct chain on the shell: it breaks without it, and the chain goes into the bound Ymir.</summary>
    public static bool HoldsInstinctsAtYmirShell(bool ymirFight, bool shelled) => ymirFight && shelled;

    /// <summary>
    /// In the Ymir fight the familiar holds the Sahagin (its Head Snatch is a front cone), never the Ymir: Snarl goes at
    /// the Sahagin whenever it is not on the familiar.
    /// </summary>
    public static bool SnarlsTheSahagin(bool enabled, bool familiarOut, bool sahaginOnFamiliar, bool snarlReady)
        => enabled && familiarOut && !sahaginOnFamiliar && snarlReady;

    /// <summary>Shield Charge hits everything within this of its target (Action sheet: circle, effect range 6).</summary>
    public const float ShieldChargeSplashYalms = 6f;

    /// <summary>Added to a splash radius for an egg's own size and a step of drift.</summary>
    public const float EggMarginYalms = 1f;

    /// <summary>Whether a splash of <paramref name="radius"/> at <paramref name="at"/> would catch a Zu egg.</summary>
    public static bool SplashBreaksEgg(IReadOnlyList<System.Numerics.Vector2> eggs, System.Numerics.Vector2 at, float radius)
        => eggs.Any(e => System.Numerics.Vector2.Distance(e, at) <= radius + EggMarginYalms);

    /// <summary>
    /// Whether a Shield Charge at this target would catch an egg. Its splash is centred where you land (the target's edge
    /// on your side, or where you stand when already that close). Where you stand and the target's centre are checked
    /// too, since the Zu dashes.
    /// </summary>
    public static bool ShieldChargeBreaksEgg(
        IReadOnlyList<System.Numerics.Vector2> eggs, System.Numerics.Vector2 target, float targetHitbox,
        System.Numerics.Vector2 player, float playerHitbox)
    {
        if (eggs.Count == 0)
            return false;
        var reach = targetHitbox + playerHitbox;
        var away = player - target;
        var landing = away.Length() <= reach || away == System.Numerics.Vector2.Zero
            ? player
            : target + (System.Numerics.Vector2.Normalize(away) * reach);
        return SplashBreaksEgg(eggs, landing, ShieldChargeSplashYalms) || SplashBreaksEgg(eggs, player, ShieldChargeSplashYalms)
               || SplashBreaksEgg(eggs, target, ShieldChargeSplashYalms);
    }

    /// <summary>The Second Master's Board (XBMContent index).</summary>
    public const int SecondMastersBoardIndex = 5;

    /// <summary>
    /// Legendary: the beastmaster tanks on every board, except on the Second Master's Board, where the familiar takes the
    /// tankbusters: Snarl it in as one comes, and no Challenge until it has landed.
    /// </summary>
    public static bool LegendaryFamiliarTakesBuster(int boardIndex, float secondsUntilTankbuster)
        => boardIndex == SecondMastersBoardIndex && secondsUntilTankbuster <= TankbusterLeadSeconds;

    /// <summary>Legendary: Snarl the familiar into a tankbuster it should take, when out and above the falling line.</summary>
    public static bool ShouldSnarlForLegendaryBuster(bool enabled, bool ready, bool hasFamiliar, float familiarHpPct, float fallingLine)
        => enabled && ready && hasFamiliar && familiarHpPct >= fallingLine;

    /// <summary>
    /// A degree with counter armor held (Briar Armor): the beastmaster takes most hits, since each physical hit taken
    /// deals damage back. The familiar only covers a critical beastmaster.
    /// </summary>
    public static bool BeastmasterTanksForCounterArmor(int degree, bool counterArmorHeld) => degree > 0 && counterArmorHeld;

    /// <summary>
    /// On a degree a tankbuster kills a familiar outright on the early boards, so the beastmaster takes every tankbuster:
    /// no Snarl to hand one to the familiar. Only a critical beastmaster still gets covered.
    /// </summary>
    public static bool BeastmasterTakesTheBuster(int degree, float secondsUntilTankbuster)
        => degree > 0 && secondsUntilTankbuster <= TankbusterLeadSeconds;

    /// <summary>
    /// On a degree the beastmaster holds the enemy while the beast out is one a later battle needs (HP carries over between
    /// battles). A beast no later battle needs tanks and takes the tankbusters, down to the falling line.
    /// </summary>
    public static bool BeastmasterTanksOnDegree(int degree, bool beastNeededLater) => degree > 0 && beastNeededLater;

    /// <summary>
    /// On a degree the familiar takes a tankbuster only when no later battle plans to use it (<paramref name="neededLater"/>)
    /// and another horn is ready to follow it.
    /// </summary>
    public static bool FamiliarTakesTheBusterOnDegree(
        bool snarlEnabled, bool familiarOut, float familiarHpPct, bool neededLater, bool anotherHornReady)
        => snarlEnabled && familiarOut && familiarHpPct > 0f && !neededLater && anotherHornReady;

    /// <summary>
    /// Enemy casts, not tankbusters, that leave a debuff on whoever they hit; the familiar takes them. The Arch Demon's
    /// Dismember (46879, Damage Down). The Great Wisp's blast has no cast bar and goes by <see cref="ShouldSnarlForWisp"/>.
    /// </summary>
    public static readonly IReadOnlySet<uint> FamiliarTakesCastIds = new HashSet<uint> { 46879 };

    /// <summary>At or below this HP a tankbuster is not the beastmaster's to take while a spendable beast can still come out.</summary>
    public const float SpareForBusterBelowHpPct = 0.75f;

    /// <summary>
    /// A tankbuster is coming, the beast out is one a later battle needs, and the beastmaster cannot afford the hit: bring
    /// out a spendable beast to take it.
    /// </summary>
    public static bool WantsSpareForBuster(int degree, bool busterSoon, bool beastOutIsKept, float selfHpPct)
        => degree > 0 && busterSoon && beastOutIsKept && selfHpPct <= SpareForBusterBelowHpPct;

    /// <summary>Snarl so the familiar is the one a debuff cast lands on: out, above the falling line, and not already holding the caster.</summary>
    public static bool ShouldSnarlForDebuffCast(
        bool enabled, bool ready, bool familiarOut, float familiarHpPct, float fallingLine, bool casterOnFamiliar)
        => enabled && ready && familiarOut && familiarHpPct >= fallingLine && !casterOnFamiliar;

    /// <summary>
    /// Two or more enemies: Snarl one that is on the beastmaster and is not the target, while the familiar holds none and
    /// is above the falling line.
    /// </summary>
    public static bool ShouldSnarlToHoldOne(
        bool enabled, bool ready, bool familiarOut, float familiarHpPct, float fallingLine, bool familiarHoldsOne, bool anotherOnBeastmaster)
        => enabled && ready && familiarOut && familiarHpPct >= fallingLine && !familiarHoldsOne && anotherOnBeastmaster;

    /// <summary>The beastmaster tanks but Snarl's Cover is still up with nothing left for it to take: Challenge ends it.</summary>
    public static bool CoverNoLongerWanted(float coverLeft, float wispIn, bool debuffCastGoing, float selfHpPct)
        => coverLeft > 0f && wispIn > WispWalkSeconds && !debuffCastGoing && selfHpPct > SelfCriticalHpPct;

    /// <summary>Legendary with the beastmaster tanking: Snarl only to save a critical beastmaster (Selfless is spent then).</summary>
    public static bool ShouldSnarlWhileTanking(
        bool enabled, bool onBoardInBattle, bool ready, bool hasFamiliar, float familiarHpPct, float selfHpPct)
        => enabled && onBoardInBattle && ready && hasFamiliar && familiarHpPct > 0f && selfHpPct <= SelfCriticalHpPct;

    /// <summary>
    /// Why Snarl is not going out this frame, for the debug log; null when it would. Takes the same tankbuster and
    /// raidwide warnings as <see cref="ShouldSnarl"/>.
    /// </summary>
    public static string? SnarlHeldReason(
        bool enabled, bool hasFamiliar, float familiarHpPct, float selfHpPct, float fallingLine = SnarlMinFamiliarHpPct,
        float secondsUntilTankbuster = float.MaxValue, float secondsUntilRaidwide = float.MaxValue)
    {
        if (!enabled)
            return "Snarl is turned off";
        if (!hasFamiliar)
            return "no familiar out";
        if (familiarHpPct >= fallingLine
            || (familiarHpPct > 0f && (selfHpPct <= SelfCriticalHpPct
                                       || secondsUntilTankbuster <= TankbusterLeadSeconds
                                       || secondsUntilRaidwide <= RaidwideLeadSeconds)))
            return null;
        return $"familiar at {familiarHpPct:P0} (under {fallingLine:P0}), you at {selfHpPct:P0}";
    }

    /// <summary>
    /// The enemy for Soul Crush to interrupt: the nearest of the boss engine's interrupt targets still casting within
    /// melee; 0 when none.
    /// </summary>
    public static ulong PickInterruptTarget(
        System.Collections.Generic.IEnumerable<(ulong Id, float EdgeDistance, bool Casting)> candidates)
    {
        ulong best = 0;
        var bestDistance = float.MaxValue;
        foreach (var (id, distance, casting) in candidates)
        {
            if (casting && distance <= MeleeYalms && distance < bestDistance)
            {
                best = id;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// The Beast Mode button by what it has turned into. <paramref name="adjustedId"/> is the game's current id for it;
    /// while that is still Beast Mode itself there is no Kinship to press.
    /// </summary>
    public static BeastModeUse DecideBeastMode(
        bool enabled, uint adjustedId, float selfHpPct, float edgeDistanceYalms, bool selfHasCleansableDebuff,
        bool holdSoulCrush = false, bool coveredOnBoard = false)
    {
        if (!enabled)
            return BeastModeUse.None;

        return adjustedId switch
        {
            // +5% crit for 30 s with 25% physical mitigation; on a board it waits out a Cover, when the mitigation protects nobody.
            BSTActions.BeastskinId => coveredOnBoard ? BeastModeUse.None : BeastModeUse.Self,

            // Pure defence: a full block for 15 s, or a magic barrier.
            BSTActions.VileskinId or BSTActions.ScaleskinId
                => selfHpPct < SkinHpPct ? BeastModeUse.Self : BeastModeUse.None,

            // -10% damage dealt and a DoT on everything within 6y.
            BSTActions.SeedsowerId
                => edgeDistanceYalms <= SeedsowerYalms ? BeastModeUse.Self : BeastModeUse.None,

            // 300 potency in melee, 1,000 and 100 TP if it interrupts, unless kept for an interrupt.
            BSTActions.SoulCrushId
                => edgeDistanceYalms <= MeleeYalms && !holdSoulCrush ? BeastModeUse.Enemy : BeastModeUse.None,

            // A cleanse that pays 10% HP and 100 TP, only when it removes something.
            BSTActions.ScouringAshId
                => selfHasCleansableDebuff ? BeastModeUse.Self : BeastModeUse.None,

            // Cloud Skim is a directional dash; Quelling Wave goes only at a buff to strip (PickDispelTarget).
            _ => BeastModeUse.None,
        };
    }
    /// <summary>An interruptible cast with less than this left is not worth a Borrow.</summary>
    public const float InterruptMinCastLeftSeconds = 0.5f;

    /// <summary>Below this the beastmaster's own HP comes first: a held Soul Crush / Quelling Wave may be borrowed over.</summary>
    public const float KeepKinshipMinHpPct = 0.5f;

    /// <summary>
    /// An enemy cast Soul Crush should stop: one the boss engine flagged, or on a board any cast the game marks
    /// interruptible with time left (Minerva does not flag the Lamias' Raise, 49287).
    /// </summary>
    public static bool IsInterruptCandidate(bool flaggedByEngine, bool onBoard, bool casting, bool interruptible, float castLeftSeconds)
        => casting && (flaggedByEngine || (onBoard && interruptible && castLeftSeconds > InterruptMinCastLeftSeconds));

    /// <summary>
    /// Borrow now, ahead of everything including an owed release, for the Kinship a pending job needs: Soul Crush from a
    /// Soulkin to interrupt, Quelling Wave from a Wavekin to dispel. Nothing when the button already holds it.
    /// </summary>
    public static bool ShouldBorrowForJob(
        bool enabled, bool ready, BeastClassification? familiarKin, uint beastModeId, bool interruptPending, bool dispelPending)
        => enabled && ready
           && ((interruptPending && familiarKin == BeastClassification.Soulkin && beastModeId != BSTActions.SoulCrushId)
               || (dispelPending && familiarKin == BeastClassification.Wavekin && beastModeId != BSTActions.QuellingWaveId));

    /// <summary>
    /// On a board an unused Soul Crush or Quelling Wave stays on the button, so an everyday Borrow does not replace it.
    /// Let go under half HP, when the familiar out gives the same card back, or for a defensive skin when the beastmaster
    /// needs one (under the skin line, or a heavy hit coming).
    /// </summary>
    public static bool KeepsKinshipCard(
        bool onBoard, uint beastModeId, BeastClassification? familiarKin, float selfHpPct, bool hitComing = false)
    {
        // Scouring Ash is borrowed for a debuff still to come: no skin replaces it. Only an Ashkin may be borrowed from.
        if (onBoard && beastModeId == BSTActions.ScouringAshId && familiarKin != BeastClassification.Ashkin)
            return true;

        var defensiveKin = familiarKin is BeastClassification.Beastkin or BeastClassification.Vilekin
            or BeastClassification.Scalekin;
        if (defensiveKin && (hitComing || selfHpPct < SkinHpPct))
            return false;

        return onBoard && selfHpPct >= KeepKinshipMinHpPct
               && ((beastModeId == BSTActions.SoulCrushId && familiarKin != BeastClassification.Soulkin)
                   || (beastModeId == BSTActions.QuellingWaveId && familiarKin != BeastClassification.Wavekin));
    }

    /// <summary>The Beast Mode action a familiar's Kinship gives; 0 for an unknown kin.</summary>
    public static uint KinshipCard(BeastClassification? kin) => kin switch
    {
        BeastClassification.Beastkin => BSTActions.BeastskinId,
        BeastClassification.Vilekin => BSTActions.VileskinId,
        BeastClassification.Seedkin => BSTActions.SeedsowerId,
        BeastClassification.Wavekin => BSTActions.QuellingWaveId,
        BeastClassification.Scalekin => BSTActions.ScaleskinId,
        BeastClassification.Soulkin => BSTActions.SoulCrushId,
        BeastClassification.Ashkin => BSTActions.ScouringAshId,
        _ => 0,
    };

    /// <summary>
    /// The familiar out is the battle's card beast (CrucibleDegreeTeams.CardBeast) and its card is not on the button yet:
    /// it Borrows and does not release, since the game allows one of the two per summon.
    /// </summary>
    public static bool BorrowsInPlaceOfRelease(
        bool enabled, int? cardBeastNo, int? familiarNo, BeastClassification? familiarKin, uint beastModeId)
        => enabled && cardBeastNo is { } no && familiarNo == no
           && KinshipCard(familiarKin) is var card && card != 0 && beastModeId != card;

    /// <summary>
    /// The card borrowed before the fight stays on Beast Mode until used. A Beastkin out may replace it (Beastskin is the
    /// better card); Borrows for an interrupt or a dispel still go.
    /// </summary>
    public static bool KeepsPreBorrowedCard(bool onBoard, uint beastModeId, uint preBorrowedCardId, BeastClassification? familiarKin)
        => onBoard && preBorrowedCardId != 0 && beastModeId == preBorrowedCardId
           && familiarKin != BeastClassification.Beastkin;

    /// <summary>
    /// On a board Soul Crush is not spent as plain damage unless a Soulkin is out and Borrow is ready to give it back, so
    /// the next interrupt has it.
    /// </summary>
    public static bool HoldsSoulCrush(bool onBoard, bool borrowReady, BeastClassification? familiarKin)
        => onBoard && !(borrowReady && familiarKin == BeastClassification.Soulkin);

    /// <summary>
    /// The enemy for Quelling Wave: the hard target if it carries a buff to strip, else the nearest that does; 0 when
    /// none. Reach is left to the game's action status.
    /// </summary>
    public static ulong PickDispelTarget(
        ulong hardTargetId, System.Collections.Generic.IEnumerable<(ulong Id, float EdgeDistance)> buffed)
    {
        ulong best = 0;
        var bestDistance = float.MaxValue;
        foreach (var (id, distance) in buffed)
        {
            if (id == hardTargetId)
                return id;
            if (distance < bestDistance)
            {
                best = id;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// The Ogre fight on a board wants Quelling Wave on the button: one Wave kills a small wisp. Borrowed whenever a
    /// Wavekin is out, then kept by <see cref="KeepsKinshipCard"/>.
    /// </summary>
    public static bool WantsQuellingWaveForWisps(bool onBoard, bool ogreFight) => onBoard && ogreFight;

    /// <summary>
    /// The small wisp to Quelling Wave: the hard target if it is one, else the nearest; 0 off a board, without the Wave
    /// on the button, or with none up. The Great Wisp takes several, so the axes handle it.
    /// </summary>
    public static ulong PickWispForQuellingWave(
        bool onBoard, uint beastModeId, ulong hardTargetId,
        System.Collections.Generic.IEnumerable<(ulong Id, float EdgeDistance)> smallWisps)
        => onBoard && beastModeId == BSTActions.QuellingWaveId ? PickDispelTarget(hardTargetId, smallWisps) : 0;
}
