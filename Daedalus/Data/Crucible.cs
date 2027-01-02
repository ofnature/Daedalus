using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>XBMElement rows 0-9 in order. Used for enemy weaknesses and familiar attacks.</summary>
public enum CrucibleElement : byte
{
    None = 0,
    Fire = 1,
    Wind = 2,
    Earth = 3,
    Lightning = 4,
    Ice = 5,
    Water = 6,
    Blunt = 7,
    Piercing = 8,
    Slashing = 9,
}

/// <summary>One of an enemy's signature moves, as the Crucible's battle notes describe it.</summary>
/// <param name="Target">Self, Ground, Highest Enmity, Random, Player, Allies, or "" when unstated.</param>
/// <param name="Shape">Its telegraph: Single Target, Front, Rear, Front/Rear, Lateral, Circle, Ring, Circle/Ring, Universal, Cross.</param>
/// <param name="Effect">The status it applies, or "".</param>
public sealed record CrucibleMove(uint ActionId, string Name, string Target, string Shape, string Effect);

/// <summary>One enemy of one Crucible battle (an XBMBattleDetail subrow).</summary>
/// <param name="NameId">BNpcName row of the enemy in the world.</param>
/// <param name="Battle">XBMBattleDetail row of the battle it belongs to.</param>
/// <param name="IsFinalBoss">The battle is the one a board ends on.</param>
/// <param name="Weakness">XBMBattleDetail's element, read as the weakness.</param>
/// <param name="Ratings">Five 1-5 ratings the game shows for the enemy. Their labels are not in the data.</param>
/// <param name="Resists">
/// The enemy's BNpcResist row (XBMBattleDetail column 9): true = immune, in <see cref="CrucibleStatus"/> order. Null
/// when unread.
/// </param>
public sealed record CrucibleEnemy(
    uint NameId, string Name, int Battle, bool IsFinalBoss, CrucibleElement Weakness, byte[] Ratings,
    IReadOnlyList<CrucibleMove> Moves, IReadOnlyList<bool>? Resists = null)
{
    /// <summary>Whether the status lands on it; null when its resist row was not read.</summary>
    public bool? TakesStatus(CrucibleStatus status)
        => Resists is { } r && (int)status < r.Count ? !r[(int)status] : null;
}

/// <summary>The status columns of BNpcResist, in order.</summary>
public enum CrucibleStatus
{
    Slow, Petrification, Paralysis, Interruption, Blind, Poison, Stun, Sleep, Bind, Heavy, FlatDamage,
}

/// <summary>One Crucible board (an XBMContent row with a duty).</summary>
/// <param name="Battles">The board's battle pool (XBMContentBattle). The first is its final boss.</param>
/// <param name="Bonuses">
/// What each score bonus is worth on this board, in <see cref="CrucibleBonus"/> order: XBMContent columns 4-36, one per
/// XBMScoreBonus row. Empty when unread.
/// </param>
public sealed record CrucibleBoard(
    int Index, uint ContentFinderConditionId, uint TerritoryId, string Name, byte Level, IReadOnlyList<int> Battles,
    IReadOnlyList<int>? Bonuses = null, IReadOnlyList<CrucibleStage>? Stages = null, int RosterCap = 0, int RankCap = 0)
{
    /// <summary>
    /// Lowest recommended beast rank: the five ranks up to the sync cap (XBMContent col 3 = 5/10/15/20/25). 0 when
    /// unknown.
    /// </summary>
    public int RecommendedRank => RankCap > 0 ? Math.Max(1, RankCap - 4) : 0;

    /// <summary>The board's spaces, move by move (<see cref="CrucibleRouteBuilder"/>); empty when unread.</summary>
    public IReadOnlyList<CrucibleStage> Route => Stages ?? [];

    public int FinalBattle => Battles.Count > 0 ? Battles[0] : 0;

    /// <summary>What a bonus is worth here; 0 when unknown.</summary>
    public int BonusValue(CrucibleBonus bonus) =>
        Bonuses is { } b && (int)bonus < b.Count ? b[(int)bonus] : 0;
}

/// <summary>The Crucible's score bonuses, in XBMScoreBonus row order.</summary>
public enum CrucibleBonus
{
    WillingSacrificeI, WillingSacrificeII, WillingSacrificeIII, NoBeastLeftBehind,
    BeastSquadI, BeastSquadII, BeastSquadIII, SelfPreservation, Selfless,
    InfinityAndBeyondI, InfinityAndBeyondII, InfinityAndBeyondIII,
    Unbeastable, NamedayAttire, WalkingArmory, EconomicEthos, HabitualHoarder,
    StarveTheFever, FeedTheBold, CoinClutcher, RollingInRiches, SleeplessSurvival,
    BeastkinGambit, VilekinGambit, CloudkinGambit, SeedkinGambit, WavekinGambit, ScalekinGambit, SoulkinGambit, AshkinGambit,
    FirstDegree, SecondDegree, ThirdDegree,
}

/// <summary>Every Crucible board and enemy, read from the XBM sheets by <c>CrucibleSheetReader</c>.</summary>
public sealed class CrucibleIndex
{
    private readonly Dictionary<uint, CrucibleBoard> _byTerritory;
    private readonly ILookup<int, CrucibleEnemy> _byBattle;

    /// <param name="beastGear">XBMItem rows that are beast gear (column 0 = 1; 2 = Crucible items, 3 = feed).</param>
    /// <param name="itemNames">XBMItem names by row (column 11), for logs.</param>
    public CrucibleIndex(
        IEnumerable<CrucibleBoard> boards, IEnumerable<CrucibleEnemy> enemies, IEnumerable<int>? beastGear = null,
        IReadOnlyDictionary<int, string>? itemNames = null, IReadOnlyDictionary<int, string>? itemEffects = null,
        IEnumerable<int>? crucibleItems = null)
    {
        CrucibleItems = (crucibleItems ?? []).ToHashSet();
        _itemEffects = itemEffects ?? new Dictionary<int, string>();
        Boards = boards.ToList();
        Enemies = enemies.ToList();
        BeastGear = (beastGear ?? []).ToHashSet();
        _itemNames = itemNames ?? new Dictionary<int, string>();
        _byTerritory = Boards.Where(b => b.TerritoryId != 0).GroupBy(b => b.TerritoryId).ToDictionary(g => g.Key, g => g.First());
        _byBattle = Enemies.ToLookup(e => e.Battle);
    }

    public static readonly CrucibleIndex Empty = new([], []);

    public IReadOnlyList<CrucibleBoard> Boards { get; }

    /// <summary>XBMItem rows that are beast gear, which the autopilot takes from the spoils.</summary>
    public IReadOnlySet<int> BeastGear { get; }

    /// <summary>XBMItem rows that are Crucible items (column 0 = 2), feed excluded.</summary>
    public IReadOnlySet<int> CrucibleItems { get; }

    private readonly IReadOnlyDictionary<int, string> _itemNames;

    private readonly IReadOnlyDictionary<int, string> _itemEffects;

    /// <summary>An XBMItem's effect text (column 12, e.g. "Maximum HP +20%"), or "".</summary>
    public string ItemEffect(int itemId) => _itemEffects.TryGetValue(itemId, out var effect) ? effect : "";

    /// <summary>An XBMItem's name, or "item #id".</summary>
    public string ItemName(int itemId) => _itemNames.TryGetValue(itemId, out var name) && name.Length > 0 ? name : $"item #{itemId}";

    public IReadOnlyList<CrucibleEnemy> Enemies { get; }

    /// <summary>The board this territory is, or null outside the Crucible.</summary>
    public CrucibleBoard? BoardForTerritory(uint territoryId) => _byTerritory.GetValueOrDefault(territoryId);

    /// <summary>Everyone fought together in one battle, leader first.</summary>
    public IReadOnlyList<CrucibleEnemy> EnemiesInBattle(int battle) => _byBattle[battle].ToList();

    /// <summary>
    /// The enemy for a BNpcName. One name can be in several battles, so the board's own battles are searched first.
    /// </summary>
    public CrucibleEnemy? FindEnemy(CrucibleBoard? board, uint nameId)
    {
        if (nameId == 0)
            return null;

        if (board != null)
        {
            foreach (var battle in board.Battles)
            {
                foreach (var enemy in _byBattle[battle])
                {
                    if (enemy.NameId == nameId)
                        return enemy;
                }
            }
        }

        return Enemies.FirstOrDefault(e => e.NameId == nameId);
    }
}

/// <summary>A recommended Crucible team of three, in Battlehorn order.</summary>
/// <param name="Kin">The kin all three share (a Gambit bonus), or null for a mixed team.</param>
/// <param name="Source">A community team by name, or "matched to weaknesses".</param>
/// <param name="Hits">How many of the board's battles are weak to one of this team's attacks.</param>
public sealed record CrucibleTeam(
    BeastClassification? Kin, IReadOnlyList<BstFamiliar> Beasts, bool HitsFinalBoss, int Hits, string Source);

/// <summary>
/// The "ascetic run": three familiars of one kin, no shop, no feed, no campsite, no Crucible items.
/// </summary>
public static class CrucibleRunPlan
{
    /// <summary>Bonuses the ascetic run keeps whatever happens in the fights.</summary>
    public static readonly CrucibleBonus[] KeptByPolicy =
    [
        CrucibleBonus.BeastSquadIII, CrucibleBonus.NamedayAttire, CrucibleBonus.EconomicEthos,
        CrucibleBonus.StarveTheFever, CrucibleBonus.CoinClutcher, CrucibleBonus.SleeplessSurvival,
    ];

    /// <summary>Bonuses kept if nobody is incapacitated, no Damage Down or Vulnerability Up lands, and HP stays full.</summary>
    public static readonly CrucibleBonus[] KeptIfClean =
    [
        CrucibleBonus.NoBeastLeftBehind, CrucibleBonus.Unbeastable, CrucibleBonus.SelfPreservation, CrucibleBonus.Selfless,
    ];

    public static CrucibleBonus GambitFor(BeastClassification kin) => kin switch
    {
        BeastClassification.Beastkin => CrucibleBonus.BeastkinGambit,
        BeastClassification.Vilekin => CrucibleBonus.VilekinGambit,
        BeastClassification.Cloudkin => CrucibleBonus.CloudkinGambit,
        BeastClassification.Seedkin => CrucibleBonus.SeedkinGambit,
        BeastClassification.Wavekin => CrucibleBonus.WavekinGambit,
        BeastClassification.Scalekin => CrucibleBonus.ScalekinGambit,
        BeastClassification.Soulkin => CrucibleBonus.SoulkinGambit,
        _ => CrucibleBonus.AshkinGambit,
    };

    /// <summary>Bonus points the plan keeps on this board; a one-kin team's Gambit counts as sure.</summary>
    public static (int Sure, int IfClean) BonusEstimate(CrucibleBoard board, BeastClassification? kin) =>
        (KeptByPolicy.Sum(board.BonusValue) + (kin is { } k ? board.BonusValue(GambitFor(k)) : 0),
         KeptIfClean.Sum(board.BonusValue));

    /// <summary>
    /// Community teams (<see cref="BattlehornTeams"/>) tried before matching attack types: the Bug team for a
    /// piercing-weak boss, its Dullahan ending for a slashing-weak one.
    /// </summary>
    public static readonly string[] CuratedTeamIds = ["single-target", "crucible-slashing"];

    /// <summary>
    /// A curated team from the captured beasts. Each horn takes the first captured beast of its list, preferring the kin
    /// the fixed horns share, never a beast twice. Null when a horn cannot be filled.
    /// </summary>
    public static (IReadOnlyList<BstFamiliar> Beasts, BeastClassification? Kin)? FromCurated(BattlehornTeam team, Func<int, bool> isCaptured)
    {
        if (team.Horns.Length != 3)
            return null;

        var fixedKins = team.Horns.Where(h => h.Length == 1)
            .Select(h => BstFamiliars.ByBestiaryNo((uint)h[0])?.Classification)
            .Where(k => k != null).Select(k => k!.Value).ToList();
        BeastClassification? wanted = fixedKins.Count > 0 && fixedKins.All(k => k == fixedKins[0]) ? fixedKins[0] : null;

        var picked = new List<BstFamiliar>();
        foreach (var horn in team.Horns)
        {
            var options = horn
                .Where(n => isCaptured(n) && picked.All(p => p.BestiaryNo != n))
                .Select(n => BstFamiliars.ByBestiaryNo((uint)n))
                .Where(b => b != null).Select(b => b!)
                .ToList();
            var choice = options.FirstOrDefault(b => wanted != null && b.Classification == wanted) ?? options.FirstOrDefault();
            if (choice == null)
                return null;
            picked.Add(choice);
        }

        var kin = picked.All(b => b.Classification == picked[0].Classification) ? picked[0].Classification : (BeastClassification?)null;
        return (picked, kin);
    }

    /// <summary>
    /// A community team whose finisher hits the final boss's weakness, else the best captured one-kin team: most beasts
    /// hitting the final boss, then most battles hit, then most beasts of that kin, final boss hitter on the last horn.
    /// </summary>
    public static CrucibleTeam? RecommendTeam(CrucibleIndex index, CrucibleBoard board, Func<int, bool> isCaptured)
    {
        var final = index.EnemiesInBattle(board.FinalBattle).FirstOrDefault()?.Weakness ?? CrucibleElement.None;
        var poolWeak = board.Battles
            .Select(b => index.EnemiesInBattle(b).FirstOrDefault()?.Weakness ?? CrucibleElement.None)
            .ToList();

        int HitsOf(IEnumerable<BstFamiliar> beasts)
        {
            var attacks = beasts.Select(b => BstFamiliarAttacks.Of(b.BestiaryNo)).ToHashSet();
            return poolWeak.Count(w => w != CrucibleElement.None && attacks.Contains(w));
        }

        foreach (var id in CuratedTeamIds)
        {
            if (BattlehornTeams.ById(id) is not { } curated || FromCurated(curated, isCaptured) is not { } resolved)
                continue;
            if (final == CrucibleElement.None || BstFamiliarAttacks.Of(resolved.Beasts[^1].BestiaryNo) != final)
                continue;
            return new CrucibleTeam(resolved.Kin, resolved.Beasts, HitsFinalBoss: true, HitsOf(resolved.Beasts), curated.Name);
        }

        CrucibleTeam? best = null;
        var bestScore = (-1, -1, -1);
        foreach (var kin in Enum.GetValues<BeastClassification>())
        {
            var mine = BstFamiliars.All.Where(b => b.Classification == kin && isCaptured(b.BestiaryNo)).ToList();
            if (mine.Count < 3)
                continue;

            var picked = mine
                .OrderByDescending(b => final != CrucibleElement.None && BstFamiliarAttacks.Of(b.BestiaryNo) == final)
                .ThenByDescending(b => poolWeak.Count(w => w != CrucibleElement.None && w == BstFamiliarAttacks.Of(b.BestiaryNo)))
                .ThenByDescending(b => b.CaptureLevel)
                .Take(3)
                .ToList();
            var attacks = picked.Select(b => BstFamiliarAttacks.Of(b.BestiaryNo)).ToHashSet();
            var hitsFinal = final != CrucibleElement.None && attacks.Contains(final);
            var hits = poolWeak.Count(w => w != CrucibleElement.None && attacks.Contains(w));
            var score = (picked.Count(b => final != CrucibleElement.None && BstFamiliarAttacks.Of(b.BestiaryNo) == final), hits, mine.Count);
            if (score.CompareTo(bestScore) > 0)
            {
                bestScore = score;
                var order = picked
                    .OrderBy(b => final != CrucibleElement.None && BstFamiliarAttacks.Of(b.BestiaryNo) == final)
                    .ToList();
                best = new CrucibleTeam(kin, order, hitsFinal, hits, "matched to weaknesses");
            }
        }

        return best;
    }
}

public static class CrucibleAdvice
{
    public static string Label(CrucibleElement element) => element == CrucibleElement.None ? "—" : element.ToString();

    /// <summary>Familiars whose attack hits the weakness, captured first, then by Bestiary number.</summary>
    public static IReadOnlyList<(BstFamiliar Beast, bool Captured)> FamiliarsFor(CrucibleElement weakness, Func<int, bool> isCaptured)
    {
        if (weakness == CrucibleElement.None)
            return [];

        return BstFamiliars.All
            .Where(b => BstFamiliarAttacks.Of(b.BestiaryNo) == weakness)
            .Select(b => (Beast: b, Captured: isCaptured(b.BestiaryNo)))
            .OrderByDescending(x => x.Captured)
            .ThenBy(x => x.Beast.BestiaryNo)
            .ToList();
    }
}

/// <summary>
/// Each familiar's attack type, from its XBMPet attack text. Kept as data because parsing the text only works in English.
/// </summary>
public static class BstFamiliarAttacks
{
    private static readonly CrucibleElement[] ByBestiaryNo =
    [
        CrucibleElement.None,      // 0 unused
        CrucibleElement.Slashing,  // 1 Cu Sith
        CrucibleElement.Fire,      // 2 Squirrel
        CrucibleElement.Blunt,     // 3 Lamb
        CrucibleElement.Water,     // 4 Pugil
        CrucibleElement.Blunt,     // 5 Opo-opo
        CrucibleElement.Earth,     // 6 Dodo
        CrucibleElement.Lightning, // 7 Coblyn
        CrucibleElement.Piercing,  // 8 Diremite
        CrucibleElement.Water,     // 9 Megalocrab
        CrucibleElement.Piercing,  // 10 Wespe
        CrucibleElement.Wind,      // 11 Vulture
        CrucibleElement.Blunt,     // 12 Mandragora
        CrucibleElement.Lightning, // 13 Geshunpest
        CrucibleElement.Fire,      // 14 Puk
        CrucibleElement.Water,     // 15 Crab
        CrucibleElement.Slashing,  // 16 Mantis
        CrucibleElement.None,      // 17 Slime (unaspected)
        CrucibleElement.Slashing,  // 18 Dullahan
        CrucibleElement.None,      // 19 Bat (unaspected)
        CrucibleElement.Wind,      // 20 Flying Trap
        CrucibleElement.Ice,       // 21 Ziz
        CrucibleElement.Piercing,  // 22 Sabotender
        CrucibleElement.Earth,     // 23 Golem
        CrucibleElement.Water,     // 24 Apkallu
        CrucibleElement.Lightning, // 25 Adamantoise
        CrucibleElement.Blunt,     // 26 Buffalo
        CrucibleElement.Ice,       // 27 Uragnite
        CrucibleElement.Earth,     // 28 Worm
        CrucibleElement.Fire,      // 29 Spriggan
        CrucibleElement.Blunt,     // 30 Goobbue
        CrucibleElement.Ice,       // 31 Gigantoad
        CrucibleElement.Piercing,  // 32 Colibri
        CrucibleElement.Lightning, // 33 Coeurl
        CrucibleElement.Ice,       // 34 Raptor
        CrucibleElement.Fire,      // 35 Drake
        CrucibleElement.Earth,     // 36 Treant
        CrucibleElement.Piercing,  // 37 Antling
        CrucibleElement.Fire,      // 38 Chimera
        CrucibleElement.Piercing,  // 39 Morbol
        CrucibleElement.Wind,      // 40 Ghost
        CrucibleElement.Water,     // 41 Salamander
        CrucibleElement.Piercing,  // 42 Cobra
        CrucibleElement.Piercing,  // 43 Hydra
        CrucibleElement.Wind,      // 44 Damselfly
        CrucibleElement.Earth,     // 45 Rotting Goobbue
        CrucibleElement.Blunt,     // 46 Zu
        CrucibleElement.Ice,       // 47 Ice Golem
        CrucibleElement.Piercing,  // 48 Karlabos
        CrucibleElement.Wind,      // 49 Rafflesia
        CrucibleElement.Lightning, // 50 Behemoth
    ];

    /// <summary>By Bestiary number; None for unaspected or unknown.</summary>
    public static CrucibleElement Of(int bestiaryNo) =>
        bestiaryNo is >= 1 and <= 50 ? ByBestiaryNo[bestiaryNo] : CrucibleElement.None;
}
