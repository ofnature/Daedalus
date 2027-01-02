using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>Where one score bonus stands during a Crucible run.</summary>
public enum CrucibleBonusState
{
    /// <summary>Paid if the board is finished, and an event can still lose it.</summary>
    Intact,

    /// <summary>Not paid. Only Willing Sacrifice's tiers can come back, as the KO count changes.</summary>
    Lost,

    /// <summary>Paid if the board is finished, whatever happens now.</summary>
    Earned,

    /// <summary>Decided at the end, would not be paid if the board ended now, but can still be made good.</summary>
    AtRisk,

    /// <summary>Decided at the end and would be paid if the board ended now.</summary>
    DecidedAtEnd,

    /// <summary>Paid on this board but not followed (Infinity and Beyond, the Degrees).</summary>
    NotTracked,
}

/// <summary>Why a bonus is where it is, for the window to word.</summary>
public enum CrucibleBonusReason
{
    None,

    /// <summary>Beast Squad: the roster's size is another tier's.</summary>
    RosterSize,

    /// <summary>Gambit: the roster is not all one (known) kin.</summary>
    MixedKin,

    /// <summary>Gambit: the roster is all one kin, a different one.</summary>
    OtherKin,

    FamiliarKnockedOut,

    /// <summary>Willing Sacrifice: no familiar has been knocked out (No Beast Left Behind is the one paid).</summary>
    NoKnockOut,

    /// <summary>Willing Sacrifice: the KO count is another tier's.</summary>
    OtherTier,

    /// <summary>Unbeastable: the beastmaster got Damage Down or Vulnerability Up.</summary>
    DebuffTaken,

    Rested,
    Fed,

    /// <summary>Feed the Bold: not fed enough yet.</summary>
    NotFed,

    GearAcquired,
    ItemUsed,
    TokensSpent,

    /// <summary>Selfless / Self-preservation: someone is below full HP.</summary>
    HpNotFull,

    /// <summary>Walking Armory / Habitual Hoarder / Rolling in Riches: holding fewer than needed.</summary>
    NotEnoughHeld,

    BeastmasterDied,

    /// <summary>Infinity and Beyond / the Degrees: not followed.</summary>
    OutOfScope,
}

/// <summary>One bonus the board pays, as the run stands.</summary>
public sealed record CrucibleBonusLine(CrucibleBonus Bonus, CrucibleBonusState State, int Points, CrucibleBonusReason Reason)
{
    public bool StillPossible => State is CrucibleBonusState.Earned or CrucibleBonusState.Intact
        or CrucibleBonusState.DecidedAtEnd or CrucibleBonusState.AtRisk;
}

/// <summary>
/// The run's bonuses and projected score against the Legendary line. Scores leave out the share for the beastmaster's
/// remaining HP, so the real score is higher.
/// </summary>
/// <param name="Lines">Every bonus the board pays (value above 0), in <see cref="CrucibleBonus"/> order.</param>
/// <param name="Sure">Bonus points paid if the board is finished, whatever happens from here.</param>
/// <param name="IfKept">
/// Points of everything still possible (Earned, Intact, DecidedAtEnd, AtRisk), the most valuable of each exclusive group.
/// </param>
/// <param name="PerformanceSoFar">Spaces cleared, plus completion once finished.</param>
/// <param name="PerformanceIfFinished">
/// <see cref="PerformanceSoFar"/> plus completion plus the least the rest of the route must pay. Without a route only
/// completion is added.
/// </param>
/// <param name="LegendaryLine">The Legendary score on Standard difficulty, or 0 when unknown.</param>
public sealed record CrucibleBonusSnapshot(
    IReadOnlyList<CrucibleBonusLine> Lines, int Sure, int IfKept, int PerformanceSoFar, int PerformanceIfFinished,
    int LegendaryLine, bool Died, bool Finished)
{
    public int ProjectedSure => PerformanceIfFinished + Sure;

    public int ProjectedIfKept => PerformanceIfFinished + IfKept;

    /// <summary>Points short of Legendary (negative = above); null when the line is unknown.</summary>
    public int? GapSure => LegendaryLine > 0 ? LegendaryLine - ProjectedSure : null;

    /// <summary>Points short of Legendary (negative = above); null when the line is unknown.</summary>
    public int? GapIfKept => LegendaryLine > 0 ? LegendaryLine - ProjectedIfKept : null;
}

/// <summary>
/// The Crucible's bonus conditions and score figures. Bonus values come from the board
/// (<see cref="CrucibleBoard.BonusValue"/>).
/// </summary>
public static class CrucibleBonusRules
{
    /// <summary>Beast Squad III: 1-3 beasts registered.</summary>
    public const int BeastSquadIIIMaxRoster = 3;

    /// <summary>Guess: between III and the cap.</summary>
    public const int BeastSquadIIMaxRoster = 6;

    /// <summary>Guess: the roster cap.</summary>
    public const int BeastSquadIMaxRoster = 10;

    /// <summary>Guess; tier I is 1 KO.</summary>
    public const int WillingSacrificeIIMinKnockOuts = 2;

    /// <summary>Guess.</summary>
    public const int WillingSacrificeIIIMinKnockOuts = 3;

    /// <summary>Guess: the real threshold is unknown.</summary>
    public const int FeedTheBoldMinFeeds = 1;

    /// <summary>Beast gear held at the end, from a community note.</summary>
    public const int WalkingArmoryMinGear = 10;

    /// <summary>Crucible items held at the end, per the bonus's description.</summary>
    public const int HabitualHoarderMinItems = 10;

    /// <summary>Tokens held at the end, per the bonus's description.</summary>
    public const int RollingInRichesMinTokens = 2000;

    /// <summary>
    /// Performance for finishing. The rest is per space cleared (<see cref="SpacePoints"/>) plus a non-linear share for
    /// the beastmaster's remaining HP, which is left out.
    /// </summary>
    public const int CompletionPoints = 5000;

    /// <summary>Bonuses that pay at most one of their members.</summary>
    public static readonly IReadOnlyList<CrucibleBonus[]> ExclusiveGroups =
    [
        [CrucibleBonus.NoBeastLeftBehind, CrucibleBonus.WillingSacrificeI, CrucibleBonus.WillingSacrificeII, CrucibleBonus.WillingSacrificeIII],
        [CrucibleBonus.BeastSquadI, CrucibleBonus.BeastSquadII, CrucibleBonus.BeastSquadIII],
        [CrucibleBonus.NamedayAttire, CrucibleBonus.WalkingArmory],
        [CrucibleBonus.StarveTheFever, CrucibleBonus.FeedTheBold],
        [
            CrucibleBonus.BeastkinGambit, CrucibleBonus.VilekinGambit, CrucibleBonus.CloudkinGambit, CrucibleBonus.SeedkinGambit,
            CrucibleBonus.WavekinGambit, CrucibleBonus.ScalekinGambit, CrucibleBonus.SoulkinGambit, CrucibleBonus.AshkinGambit,
        ],
        [CrucibleBonus.FirstDegree, CrucibleBonus.SecondDegree, CrucibleBonus.ThirdDegree],
        [CrucibleBonus.InfinityAndBeyondI, CrucibleBonus.InfinityAndBeyondII, CrucibleBonus.InfinityAndBeyondIII],
    ];

    /// <summary>The Legendary score on Standard difficulty, by XBMContent row index; 0 when unknown.</summary>
    public static int LegendaryLine(int boardIndex) => boardIndex switch
    {
        1 => 17_500,
        2 => 17_500,
        3 => 17_875,
        4 => 18_750, // First Master's Board
        5 => 18_500, // Second Master's Board
        _ => 0,
    };

    /// <summary>By English Status sheet name, so callers must read the English sheet on other clients.</summary>
    public static bool BreaksUnbeastable(string statusName)
    {
        var name = statusName.Trim();
        return name.Equals("Damage Down", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Vulnerability Up", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A Parting Blow or Tempered Release pressed this recently explains a familiar's HP reading 0 (it left).</summary>
    public const float RetreatExplainsZeroHpSeconds = 3f;

    /// <summary>
    /// Whether a familiar's HP reaching 0 is a knockout. Parting Blow, Tempered Release and the end of a battle also take
    /// the familiar off the field with HP reading 0.
    /// </summary>
    /// <param name="secondsSinceRetreat">Seconds since Parting Blow or Tempered Release was used, or null if neither has been.</param>
    public static bool IsKnockOut(bool hpZero, bool inCombat, float? secondsSinceRetreat) =>
        hpZero && inCombat && !(secondsSinceRetreat is { } s && s < RetreatExplainsZeroHpSeconds);

    /// <summary>Null when empty or above the largest tier.</summary>
    public static CrucibleBonus? BeastSquadFor(int rosterSize) => rosterSize switch
    {
        <= 0 => null,
        <= BeastSquadIIIMaxRoster => CrucibleBonus.BeastSquadIII,
        <= BeastSquadIIMaxRoster => CrucibleBonus.BeastSquadII,
        <= BeastSquadIMaxRoster => CrucibleBonus.BeastSquadI,
        _ => null,
    };

    /// <summary>Null for no KO.</summary>
    public static CrucibleBonus? WillingSacrificeFor(int knockOuts) => knockOuts switch
    {
        <= 0 => null,
        >= WillingSacrificeIIIMinKnockOuts => CrucibleBonus.WillingSacrificeIII,
        >= WillingSacrificeIIMinKnockOuts => CrucibleBonus.WillingSacrificeII,
        _ => CrucibleBonus.WillingSacrificeI,
    };

    /// <summary>Performance for clearing a space.</summary>
    public static int SpacePoints(CrucibleStageType type) => type switch
    {
        CrucibleStageType.Enemy => 250,
        CrucibleStageType.Elite => 800,
        CrucibleStageType.Boss => 1000,
        _ => 0,
    };

    /// <summary>The least a space pays: a random one at its poorest outcome.</summary>
    public static int LeastPoints(CrucibleStage stage) =>
        stage.Type == CrucibleStageType.Random
            ? stage.Options.Count > 0 ? stage.Options.Min(o => SpacePoints(o.Type)) : 0
            : SpacePoints(stage.Type);

    /// <summary>A campsite, or a random space that can be one.</summary>
    public static bool CanRest(CrucibleStage stage) =>
        stage.Type == CrucibleStageType.Campsite
        || (stage.Type == CrucibleStageType.Random && stage.Options.Any(o => o.Type == CrucibleStageType.Campsite));
}

/// <summary>
/// Live bonus tracker for one board run. Bonuses are paid only if the board is finished.
/// Create at board start with the registered roster; send events as they happen; call <see cref="SpaceCleared"/> for
/// every space left; before the result send <see cref="SetHeld"/> and <see cref="SetHp"/>, then <see cref="Finished"/>.
/// Events after <see cref="Finished"/> or <see cref="BeastmasterDied"/> are ignored.
/// </summary>
public sealed class CrucibleBonusTracker
{
    private readonly int _rosterSize;
    private readonly BeastClassification? _kin;

    private int _knockOuts;

    public int KnockOuts => _knockOuts;
    private bool _debuffed;
    private bool _rested;
    private int _feeds;
    private bool _gearAcquired;
    private bool _itemUsed;
    private bool _tokensSpent;
    private int _heldGear;
    private int _heldItems;
    private int _heldTokens;
    private float? _beastmasterPct;
    private IReadOnlyList<float>? _familiarPcts;
    private int _spacePoints;
    private int _lastMove;
    private bool _died;
    private bool _finished;
    private int _degree;

    /// <param name="rosterKins">The kin of each registered beast. The roster cannot change mid-board.</param>
    public CrucibleBonusTracker(CrucibleBoard board, IEnumerable<BeastClassification> rosterKins)
    {
        Board = board;
        var kins = rosterKins.ToList();
        _rosterSize = kins.Count;
        // An unknown kin cannot be shown to match (GambitFor would read it as Ashkin).
        _kin = kins.Count > 0 && kins[0] != BeastClassification.Unknown && kins.All(k => k == kins[0]) ? kins[0] : null;
    }

    public CrucibleBoard Board { get; }

    private bool Over => _died || _finished;

    /// <summary>
    /// The degree the board was entered on (0 Standard, 1-3). The layout agent reports it a frame or two after load and
    /// can read 0 for a frame, so a 0 never clears it.
    /// </summary>
    public void SetDegree(int degree)
    {
        if (degree > 0)
            _degree = Math.Min(degree, 3);
    }

    /// <summary>A retreat or Parting Blow is not a KO.</summary>
    public void FamiliarKnockedOut()
    {
        if (!Over)
            _knockOuts++;
    }

    /// <summary>By English Status sheet name.</summary>
    public void BeastmasterStatusGained(string statusName)
    {
        if (!Over && CrucibleBonusRules.BreaksUnbeastable(statusName))
            _debuffed = true;
    }

    /// <summary>Leaving a campsite without resting is not a rest.</summary>
    public void Rested()
    {
        if (!Over)
            _rested = true;
    }

    public void Fed()
    {
        if (!Over)
            _feeds++;
    }

    public void GearAcquired()
    {
        if (!Over)
            _gearAcquired = true;
    }

    public void ItemUsed()
    {
        if (!Over)
            _itemUsed = true;
    }

    public void TokensSpent(int amount)
    {
        if (!Over && amount > 0)
            _tokensSpent = true;
    }

    /// <summary>
    /// A space was left. <paramref name="type"/> is what it turned out to be (a random space resolved). A move already
    /// left is ignored, so a repeated event does not score twice.
    /// </summary>
    public void SpaceCleared(CrucibleStageType type, int move)
    {
        if (Over || move <= _lastMove)
            return;
        _spacePoints += CrucibleBonusRules.SpacePoints(type);
        _lastMove = move;
    }

    /// <summary>The end-decided bonuses read the last values.</summary>
    public void SetHeld(int gearCount, int itemCount, int tokens)
    {
        if (Over)
            return;
        _heldGear = gearCount;
        _heldItems = itemCount;
        _heldTokens = tokens;
    }

    /// <summary>HP in percent (0-100). Full must be exactly 100: compute as <c>hp * 100f / maxHp</c>.</summary>
    public void SetHp(float beastmasterPct, IReadOnlyList<float> familiarPcts)
    {
        if (Over)
            return;
        _beastmasterPct = beastmasterPct;
        _familiarPcts = familiarPcts.ToList();
    }

    public void BeastmasterDied()
    {
        if (!Over)
            _died = true;
    }

    /// <summary>Final boss beaten: the end-decided bonuses settle and completion is scored.</summary>
    public void Finished()
    {
        if (!Over)
            _finished = true;
    }

    public CrucibleBonusSnapshot Snapshot()
    {
        var lines = new List<CrucibleBonusLine>();
        foreach (var bonus in Enum.GetValues<CrucibleBonus>())
        {
            var points = Board.BonusValue(bonus);
            if (points <= 0)
                continue;
            var (state, reason) = _died ? (CrucibleBonusState.Lost, CrucibleBonusReason.BeastmasterDied) : Settle(Judge(bonus));
            lines.Add(new CrucibleBonusLine(bonus, state, points, reason));
        }

        var performance = _spacePoints + (_finished ? CrucibleBonusRules.CompletionPoints : 0);
        var ifFinished = _died || _finished ? performance : performance + CrucibleBonusRules.CompletionPoints + LeastStillToClear();

        return new CrucibleBonusSnapshot(
            lines,
            Sure: SumOnePerGroup(lines, l => l.State == CrucibleBonusState.Earned),
            IfKept: SumOnePerGroup(lines, l => l.StillPossible),
            PerformanceSoFar: performance,
            PerformanceIfFinished: ifFinished,
            LegendaryLine: CrucibleBonusRules.LegendaryLine(Board.Index),
            Died: _died,
            Finished: _finished);
    }

    /// <summary>Once finished, what was on track is earned and what was at risk is lost.</summary>
    private (CrucibleBonusState, CrucibleBonusReason) Settle((CrucibleBonusState State, CrucibleBonusReason Reason) judged) =>
        !_finished ? judged : judged.State switch
        {
            CrucibleBonusState.Intact or CrucibleBonusState.DecidedAtEnd => (CrucibleBonusState.Earned, judged.Reason),
            CrucibleBonusState.AtRisk => (CrucibleBonusState.Lost, judged.Reason),
            _ => judged,
        };

    private (CrucibleBonusState, CrucibleBonusReason) Judge(CrucibleBonus bonus)
    {
        const CrucibleBonusReason ok = CrucibleBonusReason.None;
        (CrucibleBonusState, CrucibleBonusReason) LostTo(bool lost, CrucibleBonusReason reason) =>
            lost ? (CrucibleBonusState.Lost, reason) : (CrucibleBonusState.Intact, ok);
        (CrucibleBonusState, CrucibleBonusReason) AtEnd(bool met, CrucibleBonusReason reason) =>
            met ? (CrucibleBonusState.DecidedAtEnd, ok) : (CrucibleBonusState.AtRisk, reason);

        switch (bonus)
        {
            case CrucibleBonus.BeastSquadI or CrucibleBonus.BeastSquadII or CrucibleBonus.BeastSquadIII:
                return CrucibleBonusRules.BeastSquadFor(_rosterSize) == bonus
                    ? (CrucibleBonusState.Earned, ok)
                    : (CrucibleBonusState.Lost, CrucibleBonusReason.RosterSize);

            case >= CrucibleBonus.BeastkinGambit and <= CrucibleBonus.AshkinGambit:
                if (_kin is not { } kin)
                    return (CrucibleBonusState.Lost, CrucibleBonusReason.MixedKin);
                return CrucibleRunPlan.GambitFor(kin) == bonus
                    ? (CrucibleBonusState.Earned, ok)
                    : (CrucibleBonusState.Lost, CrucibleBonusReason.OtherKin);

            case CrucibleBonus.NoBeastLeftBehind:
                return LostTo(_knockOuts > 0, CrucibleBonusReason.FamiliarKnockedOut);

            case CrucibleBonus.WillingSacrificeI or CrucibleBonus.WillingSacrificeII or CrucibleBonus.WillingSacrificeIII:
                // Never shown as reachable without a KO; more KOs can still raise the tier, so it is decided at the end.
                return CrucibleBonusRules.WillingSacrificeFor(_knockOuts) is not { } tier
                    ? (CrucibleBonusState.Lost, CrucibleBonusReason.NoKnockOut)
                    : tier == bonus
                        ? (CrucibleBonusState.DecidedAtEnd, ok)
                        : (CrucibleBonusState.Lost, CrucibleBonusReason.OtherTier);

            case CrucibleBonus.Unbeastable:
                return LostTo(_debuffed, CrucibleBonusReason.DebuffTaken);

            case CrucibleBonus.Selfless:
                return AtEnd(_familiarPcts is null || _familiarPcts.All(p => p >= 100f), CrucibleBonusReason.HpNotFull);

            case CrucibleBonus.SelfPreservation:
                return AtEnd(_beastmasterPct is null or >= 100f, CrucibleBonusReason.HpNotFull);

            case CrucibleBonus.SleeplessSurvival:
                if (_rested)
                    return (CrucibleBonusState.Lost, CrucibleBonusReason.Rested);
                // No campsite left on the route, so it can no longer be lost.
                return Board.Route.Count > 0 && !Board.Route.Any(s => s.Move > _lastMove && CrucibleBonusRules.CanRest(s))
                    ? (CrucibleBonusState.Earned, ok)
                    : (CrucibleBonusState.Intact, ok);

            case CrucibleBonus.StarveTheFever:
                return LostTo(_feeds > 0, CrucibleBonusReason.Fed);

            case CrucibleBonus.FeedTheBold:
                // Stays reachable until the end.
                return _feeds >= CrucibleBonusRules.FeedTheBoldMinFeeds
                    ? (CrucibleBonusState.Earned, ok)
                    : (CrucibleBonusState.AtRisk, CrucibleBonusReason.NotFed);

            case CrucibleBonus.NamedayAttire:
                return LostTo(_gearAcquired, CrucibleBonusReason.GearAcquired);

            case CrucibleBonus.WalkingArmory:
                return AtEnd(_heldGear >= CrucibleBonusRules.WalkingArmoryMinGear, CrucibleBonusReason.NotEnoughHeld);

            case CrucibleBonus.EconomicEthos:
                return LostTo(_itemUsed, CrucibleBonusReason.ItemUsed);

            case CrucibleBonus.HabitualHoarder:
                return AtEnd(_heldItems >= CrucibleBonusRules.HabitualHoarderMinItems, CrucibleBonusReason.NotEnoughHeld);

            case CrucibleBonus.CoinClutcher:
                return LostTo(_tokensSpent, CrucibleBonusReason.TokensSpent);

            case CrucibleBonus.RollingInRiches:
                return AtEnd(_heldTokens >= CrucibleBonusRules.RollingInRichesMinTokens, CrucibleBonusReason.NotEnoughHeld);

            case CrucibleBonus.FirstDegree or CrucibleBonus.SecondDegree or CrucibleBonus.ThirdDegree when _degree > 0:
                return bonus == CrucibleBonus.FirstDegree + (_degree - 1)
                    ? (CrucibleBonusState.Earned, ok)
                    : (CrucibleBonusState.Lost, CrucibleBonusReason.OtherTier);

            default: // Infinity and Beyond; the Degrees while the degree is not known
                return (CrucibleBonusState.NotTracked, CrucibleBonusReason.OutOfScope);
        }
    }

    /// <summary>The least performance the moves ahead must pay: per move, its poorest space.</summary>
    private int LeastStillToClear() =>
        Board.Route.Where(s => s.Move > _lastMove)
            .GroupBy(s => s.Move)
            .Sum(move => move.Min(CrucibleBonusRules.LeastPoints));

    /// <summary>Counts only the most valuable match of each exclusive group.</summary>
    private static int SumOnePerGroup(IReadOnlyList<CrucibleBonusLine> lines, Func<CrucibleBonusLine, bool> counts)
    {
        var counted = lines.Where(counts).ToList();
        var grouped = CrucibleBonusRules.ExclusiveGroups
            .Sum(group => counted.Where(l => group.Contains(l.Bonus)).Select(l => l.Points).DefaultIfEmpty(0).Max());
        var ungrouped = counted
            .Where(l => !CrucibleBonusRules.ExclusiveGroups.Any(group => group.Contains(l.Bonus)))
            .Sum(l => l.Points);
        return grouped + ungrouped;
    }
}
