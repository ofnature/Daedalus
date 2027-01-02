using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>What to do with the spoils-of-battle window, one step at a time.</summary>
public enum CrucibleLootStep
{
    /// <summary>Take the first item (<c>XBMContentsBooty [4 | 0]</c>).</summary>
    TakeItem,

    /// <summary>Take the territory tokens (<c>[3]</c>).</summary>
    TakeTokens,

    /// <summary>Leave what is left (<c>[0]</c>).</summary>
    Leave,
}

/// <summary>What a final boss mostly hits with (<see cref="CrucibleAutoPilotRules.FinalBossDamage"/>).</summary>
public enum BossDamageKind
{
    Unknown,
    Physical,
    Magic,
}

/// <summary>One shop row: its index on the list, the XBMItem it sells, the price shown, and whether it is gone.</summary>
public readonly record struct CrucibleShopOffer(int Row, int ItemId, int Price, bool Sold);

/// <summary>The Crucible autopilot's decisions, apart from the screens.</summary>
public static class CrucibleAutoPilotRules
{
    /// <summary>Wait after the horns are set before starting the battle, so the player can still change them.</summary>
    public static readonly TimeSpan StartBattleAfter = TimeSpan.FromSeconds(1.5);

    /// <summary>
    /// Beast gear while wanted and not done, then the tokens once, then leave. Taking everything closes the window by
    /// itself. No tokens step when none are offered: the game does not close "Take 0 territory tokens?" on Yes.
    /// </summary>
    public static CrucibleLootStep NextLootStep(bool takeItems, bool gearDone, bool tokensTried, bool tokensOffered = true)
    {
        if (takeItems && !gearDone)
            return CrucibleLootStep.TakeItem;
        if (!tokensTried && tokensOffered)
            return CrucibleLootStep.TakeTokens;
        return CrucibleLootStep.Leave;
    }

    /// <summary>The spoils window's tokens offered (<c>XBMContentsBooty</c> value 4).</summary>
    public const int LootTokensIndex = 4;

    /// <summary>"Take 0 territory tokens?" is answered No: Yes leaves it up.</summary>
    public static bool IsEmptyTokenPrompt(string prompt) =>
        prompt.StartsWith("Take 0 territory tokens", StringComparison.Ordinal);

    // Spoils window (XBMContentsBooty): offers are rows of five values from 7, the XBMItem id at 9 + 5·r. Taking row r
    // is [4 | r]. Values 27-76 are the Crucible items held and 78-127 the beast gear held; they are not offers.
    public const int LootFirstOfferId = 9;
    public const int LootRowStride = 5;
    public const int LootMaxRows = 4;

    public static int LootItemIdIndex(int row) => LootFirstOfferId + (LootRowStride * row);

    /// <summary>Guard: the window offers at most four.</summary>
    public const int MaxGearTakes = 4;

    /// <summary>The beast gear already held: rows of five from 78, a flag at 78 + 5·k (up to ten).</summary>
    public const int HeldGearFirstFlag = 78;
    public const int HeldGearMaxRows = 10;

    public static int HeldGearFlagIndex(int row) => HeldGearFirstFlag + (LootRowStride * row);

    /// <summary>
    /// Crucible items held, in the spoils window: ten slots of five values from 27; a slot's XBMItem row is at 30 + 5·k,
    /// 0 while empty.
    /// </summary>
    public const int HeldItemFirstRow = 30;
    public const int HeldItemMaxRows = 10;

    public static int HeldItemRowIndex(int slot) => HeldItemFirstRow + (LootRowStride * slot);

    /// <summary>
    /// Crucible items held, on the board HUD (XBMContentsMainHUD): ten slots of five values from 11; item id at 11 + 5·k,
    /// XBMItem row at 12 + 5·k (0 = empty). HUD [i6, i slot, -] opens the item menu; its "Use" (value 8) is
    /// [i0, i0, u0, -, -] and fires at once on the beastmaster.
    /// </summary>
    public const int HudFirstItemId = 11;

    public static int HudItemIdIndex(int slot) => HudFirstItemId + (LootRowStride * slot);

    public static int HudItemRowIndex(int slot) => HudItemIdIndex(slot) + 1;

    // HUD and campsite layouts as ECommons' (NightmareXIV, MIT) ReaderXBMContentsMainHUD and ReaderXBMPetParty read them.
    // The value at 11 + 5·k called the item id here is the item's icon id.

    /// <summary>HUD: tokens held, as text ("1,234").</summary>
    public const int HudTokensIndex = 8;

    /// <summary>HUD: whether a Crucible item slot can be used right now (10 + 5·k).</summary>
    public static int HudItemUsableIndex(int slot) => HudItemIdIndex(slot) - 1;

    /// <summary>HUD: beast gear held, ten slots, "owned" flag at 60 + 5·k.</summary>
    public const int HudGearSlots = 10;

    public static int HudGearHeldIndex(int slot) => 60 + (LootRowStride * slot);

    /// <summary>Campsite / team window (XBMPetParty): entry count at [5], rows of 77 values from 6.</summary>
    public const int PetPartyCountIndex = 5;

    public static int PetPartyFedIndex(int row) => 6 + (77 * row) + 72;

    /// <summary>"1,234" to 1234; null when it holds no digits.</summary>
    public static int? ParseTokens(string text)
    {
        var digits = new string(text.Where(char.IsDigit).ToArray());
        return digits.Length is > 0 and <= 9 ? int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture) : null;
    }

    /// <summary>Tokens only fall at a shop, so only a fall counts. 0 for the first reading or a rise.</summary>
    public static int TokensSpent(int? before, int now) => before is { } b && now < b ? b - now : 0;

    /// <summary>Zeroes the slots the HUD says cannot be used right now (presses there do nothing).</summary>
    public static IReadOnlyList<uint> UsableOnly(IReadOnlyList<uint> heldItemIds, IReadOnlyList<bool> usable)
        => heldItemIds.Select((id, i) => i < usable.Count && !usable[i] ? 0u : id).ToList();

    /// <summary>The HUD's "Crucible item slot" event.</summary>
    public const int HudItemSlotEvent = 6;

    /// <summary>HP restored, % of max, by item id: beast potions G1-G4 (self or familiar), crucible ash G1-G3 (self and allies).</summary>
    public static readonly IReadOnlyDictionary<uint, int> PotionRestorePct = new Dictionary<uint, int>
    {
        [243136] = 10, [243137] = 23, [243138] = 36, [243139] = 50,
        [243140] = 10, [243141] = 25, [243142] = 40,
    };

    /// <summary>
    /// AoE items by HUD id, strongest first: Celestial Sand (row 139, 3,000 fire, 18y), then the Fangs (rows 128-133,
    /// Fire 2,500, others 2,000, 12y around the target). The Vampiric Fang is not here.
    /// </summary>
    public static readonly IReadOnlyList<uint> FangItemIds = [243199, 243188, 243189, 243190, 243191, 243192, 243193];

    /// <summary>
    /// Vampiric Fang (row 134): 1,500-3,300 piercing within 12y, part absorbed as HP. Kept as the heal after the potions,
    /// never spent on adds.
    /// </summary>
    public const uint VampiricFangItemId = 243194;

    /// <summary>
    /// The Vampiric Fang's HUD slot to heal with, or -1: at or below the potion line, with no potion to drink and an enemy
    /// targeted.
    /// </summary>
    public static int PickVampiricFangHeal(
        IReadOnlyList<uint> heldItemIds, float selfHpPct, float atHpPct, int potionPick, bool enemyTargeted)
    {
        if (potionPick >= 0 || !enemyTargeted || selfHpPct <= 0f || selfHpPct > atHpPct)
            return -1;
        for (var slot = 0; slot < heldItemIds.Count; slot++)
        {
            if (heldItemIds[slot] == VampiricFangItemId)
                return slot;
        }

        return -1;
    }

    /// <summary>The Fang's 12 yalms, less a margin for where "within" is measured from.</summary>
    public const float FangReachYalms = 11f;

    /// <summary>Parting Blow's 8 yalms (the familiar's Aetheric Burst), less the same margin.</summary>
    public const float PartingBlowReachYalms = 7f;

    public const int FangMinAdds = 2;

    /// <summary>HUD slot of the strongest held Fang, or -1.</summary>
    public static int PickFang(IReadOnlyList<uint> heldItemIds)
    {
        foreach (var fang in FangItemIds)
        {
            for (var slot = 0; slot < heldItemIds.Count; slot++)
            {
                if (heldItemIds[slot] == fang)
                    return slot;
            }
        }

        return -1;
    }

    /// <summary>
    /// Who to aim a Fang at so it catches every living add, or 0 while they are spread out. The hard target when it
    /// covers them, else the first candidate that does.
    /// </summary>
    public static ulong FangAim(
        IReadOnlyList<(ulong Id, System.Numerics.Vector2 At)> adds,
        IReadOnlyList<(ulong Id, System.Numerics.Vector2 At)> candidates, ulong hardTarget, float reach = FangReachYalms)
    {
        if (adds.Count < FangMinAdds)
            return 0;

        bool Covers(System.Numerics.Vector2 centre) => adds.All(a => System.Numerics.Vector2.Distance(a.At, centre) <= reach);
        foreach (var c in candidates)
        {
            if (c.Id == hardTarget && Covers(c.At))
                return c.Id;
        }

        foreach (var c in candidates)
        {
            if (Covers(c.At))
                return c.Id;
        }

        return 0;
    }

    /// <summary>Drink at or below this much HP (Clear and Level runs).</summary>
    public const float PotionAtHpPct = 0.40f;

    /// <summary>
    /// Legendary drinks only as a last resort: a potion costs Economic Ethos (750), but dying ends the run with no
    /// bonuses at all.
    /// </summary>
    public const float LegendaryPotionAtHpPct = 0.20f;

    /// <summary>Legendary once Economic Ethos is lost: another potion costs nothing more.</summary>
    public const float LegendaryAfterEthosPotionAtHpPct = 0.45f;

    /// <summary>The First Board of the Unbroken (XBMContent index).</summary>
    public const int FirstBoardIndex = 1;

    /// <summary>
    /// Whether a Legendary last-resort potion can save the run: yes while any familiar is left; with none, only if the
    /// enemy dies before the beastmaster would with the potion's HP added, at current loss rates. An unknown rate counts
    /// as yes. HP values are 0-1 of max.
    /// </summary>
    public static bool PotionCanSaveRun(
        int familiarsLeft, float selfPct, float healPct, float? selfLossPerSecond, float? enemyPct, float? enemyLossPerSecond)
    {
        if (familiarsLeft > 0)
            return true;
        if (selfLossPerSecond is not > 0f || enemyPct is not { } enemy || enemyLossPerSecond is not > 0f)
            return true;
        var secondsToLive = (selfPct + healPct) / selfLossPerSecond.Value;
        var secondsToKill = enemy / enemyLossPerSecond.Value;
        return secondsToKill <= secondsToLive;
    }

    /// <summary>Samples older than this are dropped from an HP-loss rate.</summary>
    public const double HpRateWindowSeconds = 15;

    /// <summary>A rate needs samples spanning at least this long; shorter is unknown.</summary>
    public const double HpRateMinSpanSeconds = 5;

    /// <summary>
    /// HP lost per second (0-1 of max) from the first sample to the last (oldest first); null when they span under
    /// <see cref="HpRateMinSpanSeconds"/>. A gain reads as 0.
    /// </summary>
    public static float? HpLossPerSecond(IReadOnlyList<(double Seconds, float Pct)> samples)
    {
        if (samples.Count < 2)
            return null;
        var span = samples[^1].Seconds - samples[0].Seconds;
        if (span < HpRateMinSpanSeconds)
            return null;
        return (float)Math.Max(0, (samples[0].Pct - samples[^1].Pct) / span);
    }

    /// <summary>Legendary rests at a campsite only below this HP: resting costs Sleepless Survival (1,000).</summary>
    public const float LegendaryRestAtHpPct = 0.60f;

    /// <summary>Rest when the score can pay for Sleepless Survival (<see cref="CrucibleScoreBudget.Affords"/>) and HP is low.</summary>
    public static bool LegendaryRests(bool scoreAffordsRest, float selfHpPct) =>
        scoreAffordsRest && selfHpPct < LegendaryRestAtHpPct;

    public static float LegendaryDrinkAtHpPct(bool itemUsedOnBoard) =>
        itemUsedOnBoard ? LegendaryAfterEthosPotionAtHpPct : LegendaryPotionAtHpPct;

    /// <summary>
    /// Top HP up at the final boss, since remaining HP is scored at the end. Legendary only, once Economic Ethos is gone,
    /// and not while holding the ten items Habitual Hoarder pays for.
    /// </summary>
    public static bool TopsOffForTheEnd(bool legendary, bool finalBoss, bool itemUsedOnBoard, bool hoarderPays, int itemsHeld) =>
        legendary && finalBoss && itemUsedOnBoard && !(hoarderPays && itemsHeld >= MaxCrucibleItemsHeld);

    /// <summary>HUD slot of the strongest potion that would not overheal, or -1.</summary>
    public static int PickTopOff(IReadOnlyList<uint> heldItemIds, float selfHpPct)
    {
        if (selfHpPct <= 0f)
            return -1;
        var best = -1;
        var bestPct = 0;
        for (var slot = 0; slot < heldItemIds.Count; slot++)
        {
            if (PotionRestorePct.TryGetValue(heldItemIds[slot], out var pct) && pct > bestPct && selfHpPct + (pct / 100f) <= 1f)
            {
                best = slot;
                bestPct = pct;
            }
        }

        return best;
    }

    /// <summary>
    /// HUD slot of the potion to drink at or below <paramref name="atHpPct"/>, or -1: the one that restores most, first
    /// slot on a tie. With the Crimson Ribbon every soul serum counts at 50%; serums in
    /// <paramref name="keepSerumRows"/> only when nothing else heals.
    /// </summary>
    public static int PickPotion(IReadOnlyList<uint> heldItemIds, float selfHpPct, float atHpPct = PotionAtHpPct,
        bool ribbonHeld = false, IReadOnlyCollection<int>? keepSerumRows = null)
    {
        if (selfHpPct <= 0f || selfHpPct > atHpPct)
            return -1;

        int best = -1, bestPct = 0, kept = -1, keptPct = 0;
        for (var slot = 0; slot < heldItemIds.Count; slot++)
        {
            var pct = HealRestorePct(heldItemIds[slot], ribbonHeld);
            if (pct <= 0)
                continue;
            var row = (int)heldItemIds[slot] - CrucibleItemIconOffset;
            if (IsSoulSerumRow(row) && keepSerumRows?.Contains(row) == true)
            {
                if (pct > keptPct)
                    (kept, keptPct) = (slot, pct);
            }
            else if (pct > bestPct)
            {
                (best, bestPct) = (slot, pct);
            }
        }

        return best >= 0 ? best : kept;
    }

    /// <summary>The Crimson Ribbon's XBMItem row (Petrification, Blind and Paralysis Resistance +100%).</summary>
    public const int CrimsonRibbonRow = 18;

    /// <summary>Soul serum XBMItem rows: G1/G2 Antipoison, Antiparalysis, Antiblind, Antipetrification, Antisleep.</summary>
    public const int FirstSoulSerumRow = 86, LastSoulSerumRow = 95;

    /// <summary>Any soul serum restores 50% HP while the Crimson Ribbon is held.</summary>
    public const int RibbonSerumRestorePct = 50;

    public static bool IsSoulSerumRow(int row) => row is >= FirstSoulSerumRow and <= LastSoulSerumRow;

    /// <summary>Percent of max HP a held item (HUD id) heals; 0 when it does not.</summary>
    public static int HealRestorePct(uint itemId, bool ribbonHeld)
        => PotionRestorePct.TryGetValue(itemId, out var pct) ? pct
            : ribbonHeld && IsSoulSerumRow((int)itemId - CrucibleItemIconOffset) ? RibbonSerumRestorePct : 0;

    /// <summary>
    /// How long a pressed "Use" has to take the potion out of the HUD before it is tried again. A press during another
    /// action does nothing.
    /// </summary>
    public const double PotionConfirmSeconds = 2.5;

    public static int CountHeld(IReadOnlyList<uint> heldItemIds, uint itemId)
    {
        var n = 0;
        foreach (var id in heldItemIds)
        {
            if (id == itemId)
                n++;
        }

        return n;
    }

    /// <summary>
    /// True when drunk (fewer held than when pressed), false when not gone off within
    /// <see cref="PotionConfirmSeconds"/>, null while still waiting.
    /// </summary>
    public static bool? PotionOutcome(int heldWhenPressed, int heldNow, double secondsSincePress)
        => heldNow < heldWhenPressed ? true
            : secondsSincePress >= PotionConfirmSeconds ? false
            : null;

    /// <summary>The game holds at most ten Crucible items (and Habitual Hoarder pays for ending with ten).</summary>
    public const int MaxCrucibleItemsHeld = 10;

    /// <summary>
    /// The first untaken wanted offer, or -1: beast gear first, then Crucible items (not feed) while fewer than
    /// <see cref="MaxCrucibleItemsHeld"/> are held.
    /// </summary>
    public static int PickLoot(
        IReadOnlyList<int> offers, Func<int, bool> isGear, Func<int, bool> isCrucibleItem, bool takeGear, bool takeItems,
        int itemsHeld, IReadOnlySet<int>? takenRows = null)
    {
        if (takeGear && PickGear(offers, isGear, takenRows) is var gear and >= 0)
            return gear;
        if (!takeItems || itemsHeld >= MaxCrucibleItemsHeld)
            return -1;
        for (var i = 0; i < offers.Count; i++)
        {
            if (offers[i] != 0 && isCrucibleItem(offers[i]) && takenRows?.Contains(i) != true)
                return i;
        }

        return -1;
    }

    // Shop (XBMContentsItemShop): [1] tokens ("1,200"), [2] row count, then five values a row from [3]: shown, XBMItem
    // row, price ("130" or "64 (-50%)"), discounted, sold. Buying row r is [2, r], by index, so rows below the fold work.
    // The ten held Crucible items follow, XBMItem row at [157 + 5k] (0 = empty slot).
    public const int ShopTokensIndex = 1;
    public const int ShopRowCountIndex = 2;
    public const int ShopMaxRows = 30;
    public const int ShopBuyEvent = 2;
    public const int ShopLeaveEvent = 0;

    /// <summary>
    /// [3, k] sells the held Crucible item in slot k, [4, k] the beast gear in HUD gear slot k; each asks "Sell the … for
    /// N territory tokens?". Items sell for about 45% of their price, gear for about 20%.
    /// </summary>
    public const int ShopSellItemEvent = 3;
    public const int ShopSellGearEvent = 4;

    /// <summary>Temporal Sand's XBMItem row.</summary>
    public const int TemporalSandRow = 138;

    /// <summary>76 G1 Beast Potion to 143 Steelsting Tome.</summary>
    public const int FirstCrucibleItemRow = 76, LastCrucibleItemRow = 143;

    /// <summary>
    /// Whether a held Crucible item is used on this board: potions, ashes, Eyes, Fangs, Celestial Sand and the boss
    /// serums, plus every soul serum with the Crimson Ribbon held. Everything else is sold.
    /// </summary>
    public static bool UsesItem(int row, int board, bool ribbonHeld = false) =>
        (ribbonHeld && IsSoulSerumRow(row))
        || PotionRestorePct.ContainsKey((uint)(row + CrucibleItemIconOffset))
        || EyeItemIds.Contains((uint)(row + CrucibleItemIconOffset))
        || FangItemIds.Contains((uint)(row + CrucibleItemIconOffset))
        || row + CrucibleItemIconOffset == VampiricFangItemId
        || (row == CrucibleAntidoteRow && board == AntidoteBoardIndex)
        // Pas de Seul's tankbusters are magic: a Tannin helps there, a Tome of the Impervious does not.
        || (row == CrucibleTanninRow && board == AntidoteBoardIndex)
        || BossSerumRows(board).Contains(row);

    /// <summary>First held slot (shop order, 0 = empty) whose Crucible item is not used here, or -1.</summary>
    public static int ShopSellSlot(IReadOnlyList<int> heldRowsBySlot, int board, bool ribbonHeld = false)
    {
        for (var k = 0; k < heldRowsBySlot.Count; k++)
        {
            var row = heldRowsBySlot[k];
            if (row is >= FirstCrucibleItemRow and <= LastCrucibleItemRow && !UsesItem(row, board, ribbonHeld))
                return k;
        }

        return -1;
    }

    public static int ShopItemIdIndex(int row) => 4 + (LootRowStride * row);

    public static int ShopPriceIndex(int row) => ShopItemIdIndex(row) + 1;

    public static int ShopSoldIndex(int row) => ShopItemIdIndex(row) + 3;

    public static int ShopHeldItemRowIndex(int slot) => 157 + (LootRowStride * slot);

    /// <summary>
    /// Whether another shop (or a random space that can be one) lies past the one being visited, which is on
    /// <paramref name="currentMove"/> once reached, else the move after. True with no route.
    /// </summary>
    public static bool ShopAhead(IReadOnlyList<CrucibleStage> route, int currentMove)
    {
        static bool CanBeShop(CrucibleStage s) =>
            s.Type == CrucibleStageType.Shop || s.Options.Any(o => o.Type == CrucibleStageType.Shop);
        if (route.Count == 0)
            return true;
        var here = route.Any(s => s.Move == currentMove && s.Type == CrucibleStageType.Shop) ? currentMove : currentMove + 1;
        return route.Any(s => s.Move > here && CanBeShop(s));
    }

    /// <summary>"130" or "64 (-50%)" to the price shown; null when it starts with no digits.</summary>
    public static int? ParsePrice(string text) => ParseTokens(text.Trim().Split(' ')[0]);

    /// <summary>XBMItem rows 76-143 map to HUD icon ids 243136-243203.</summary>
    public const int CrucibleItemIconOffset = 243_060;

    /// <summary>
    /// Thief's Eye (loot x3) and Merchant's Eye (tokens x2) for the next enemy space cleared, HUD icon ids. Usable only
    /// inside a battle.
    /// </summary>
    public static readonly IReadOnlyList<uint> EyeItemIds = [243160, 243161];

    /// <summary>
    /// Off Legendary (an item costs Economic Ethos), in a battle that pays spoils: not the final boss, whose win ends
    /// the board.
    /// </summary>
    public static bool ShouldUseEyes(bool legendary, CrucibleEnemy? fighting) =>
        !legendary && fighting is { IsFinalBoss: false };

    /// <summary>Every row of the board's <see cref="BossSerumGroups"/>.</summary>
    public static IReadOnlyList<int> BossSerumRows(int board) => BossSerumGroups(board).SelectMany(g => g.Rows).ToList();

    /// <summary>
    /// The board's final-boss serums (XBMItem rows), one group per status, best row first. Pas de Seul sleeps and
    /// poisons; Guttler and Lauda paralyse (G2 Antiparalysis lasts 300 s); Borgny's Toxicosis is answered only by poison
    /// resistance, not by a cleanse. G2 serums also cover nearby allies, G1 only one target.
    /// </summary>
    public static IReadOnlyList<(string Status, int[] Rows)> BossSerumGroups(int board) => board switch
    {
        1 => [("Sleep", [95, 94]), ("Poison", [87, 86])],   // Antisleep, Antipoison Soul Serums (G2, G1)
        3 or 5 => [("Paralysis", [89, 88])],                // Antiparalysis Soul Serum
        4 => [("Poison", [87, 86, 114])],                   // Antipoison; Potion of Breathtaking Swiftness
        _ => [],
    };

    /// <summary>With a campsite next, a potion is only drunk at or below this: the camp heals 90% anyway.</summary>
    public const float PotionBeforeCampAtHpPct = 0.20f;

    /// <summary>
    /// Whether the stop after <paramref name="battle"/> is a campsite: every space it leads to on the map, or with no map
    /// every space on the next move on its side. With <paramref name="campWinsFork"/> one campsite among them is enough,
    /// since off Legendary the walk takes a campsite over anything (<see cref="CrucibleRoutePlan.SuggestedSide"/>).
    /// </summary>
    public static bool CampAfterBattle(IReadOnlyList<CrucibleStage> route, int battle, bool campWinsFork = false)
    {
        var here = battle == 0 ? null : route.FirstOrDefault(s => s.IsBattle && s.Battle == battle);
        if (here == null)
            return false;

        var next = here.Next is { Count: > 0 } nodes
            ? route.Where(s => nodes.Contains(s.Node)).ToList()
            : route.Where(s => s.Move == here.Move + 1 && (s.Side == 0 || here.Side == 0 || s.Side == here.Side)).ToList();
        return next.Count > 0 && (campWinsFork
            ? next.Any(s => s.Type == CrucibleStageType.Campsite)
            : next.All(s => s.Type == CrucibleStageType.Campsite));
    }

    /// <summary>
    /// The drinking line for this battle: <paramref name="line"/>, lowered to <see cref="PotionBeforeCampAtHpPct"/> when a
    /// campsite follows, and 0 once the battle is won with a campsite next. <paramref name="fighting"/> is true from the
    /// moment the battle's enemy is there, pre-pull included.
    /// </summary>
    public static float DrinkLine(float line, bool campNext, bool fighting = true)
        => !campNext ? line : fighting ? System.Math.Min(line, PotionBeforeCampAtHpPct) : 0f;

    /// <summary>Status id of the Poison the First Board's Deadly Thrust and Cold Caress leave.</summary>
    public const uint CruciblePoisonStatusId = 5140;

    /// <summary>Poisoned at or below this, a held Antipoison Soul Serum is drunk whatever the battle.</summary>
    public const float CurePoisonAtHpPct = 0.60f;

    /// <summary>Tome of the Impervious (five stacks of Blink, 120 s) and Crucible Tannin (Tough Skin: damage taken -20%, 60 s): XBMItem rows.</summary>
    public const int TomeOfTheImperviousRow = 137, CrucibleTanninRow = 102;

    /// <summary>
    /// First Board tankbuster action ids: the Banemite's Deadly Thrust, Pas de Seul's Cold Caress and Blood Sword.
    /// Artemis reports one cast at the beastmaster (<c>CrucibleHints.BusterCastOnMe</c>).
    /// </summary>
    public static readonly IReadOnlySet<uint> TankbusterCastIds = new HashSet<uint> { 46906, 46935, 46934 };

    /// <summary>The ones Blink nullifies (Deadly Thrust, which also stops its Poison). The other two are magic.</summary>
    public static readonly IReadOnlySet<uint> PhysicalBusterCastIds = new HashSet<uint> { 46906 };

    /// <summary>Not on Legendary, where an item costs Economic Ethos.</summary>
    public static bool ShouldGuardBuster(bool legendary, bool useItems, uint busterCastId)
        => !legendary && useItems && busterCastId != 0;

    /// <summary>
    /// HUD slot of the item against the tankbuster, or -1: a Tome of the Impervious when Blink nullifies it, else a
    /// Crucible Tannin.
    /// </summary>
    public static int PickBusterGuard(IReadOnlyList<uint> heldItemIds, uint busterCastId)
    {
        if (busterCastId == 0)
            return -1;

        int Slot(int row)
        {
            for (var slot = 0; slot < heldItemIds.Count; slot++)
            {
                if (heldItemIds[slot] == (uint)(row + CrucibleItemIconOffset))
                    return slot;
            }

            return -1;
        }

        var tome = PhysicalBusterCastIds.Contains(busterCastId) ? Slot(TomeOfTheImperviousRow) : -1;
        return tome >= 0 ? tome : Slot(CrucibleTanninRow);
    }

    /// <summary>Crucible Antidote XBMItem row: cures most poison and restores 25% HP.</summary>
    public const int CrucibleAntidoteRow = 83;

    /// <summary>The board whose poison an Antidote cures; the Fourth's Toxicosis it does not.</summary>
    public const int AntidoteBoardIndex = 1;

    /// <summary>Poison cures in order (XBMItem rows): the Antidote, then Antipoison Soul Serum G2, G1.</summary>
    public static readonly int[] AntipoisonSerumRows = [CrucibleAntidoteRow, 87, 86];

    /// <summary>
    /// The shop row of a Crucible Antidote to buy: on the First Board, with tokens and a free item slot, unless held
    /// gear already answers poison.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForAntidote(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int itemsHeld, int board, IReadOnlyCollection<string>? coveredByGear = null)
        => board == AntidoteBoardIndex && itemsHeld < MaxCrucibleItemsHeld && coveredByGear?.Contains("Poison") != true
           && offers.FirstOrDefault(o => o.ItemId == CrucibleAntidoteRow && !o.Sold && o.Price <= tokens) is { ItemId: > 0 } offer
            ? [offer.Row]
            : [];

    /// <summary>Poisoned and hurt in any battle, off Legendary: cure now.</summary>
    public static bool ShouldCurePoison(bool legendary, bool useItems, bool poisoned, float selfHpPct)
        => !legendary && useItems && poisoned && selfHpPct > 0f && selfHpPct <= CurePoisonAtHpPct;

    /// <summary>HUD slot of the best held poison cure, or -1.</summary>
    public static int PickAntipoison(IReadOnlyList<uint> heldItemIds)
    {
        foreach (var row in AntipoisonSerumRows)
        {
            for (var slot = 0; slot < heldItemIds.Count; slot++)
            {
                if (heldItemIds[slot] == (uint)(row + CrucibleItemIconOffset))
                    return slot;
            }
        }

        return -1;
    }

    public static bool ShouldUseBossSerum(bool legendary, bool useItems, CrucibleEnemy? fighting) =>
        !legendary && useItems && fighting is { IsFinalBoss: true };

    /// <summary>HUD slot of the best held serum for this board's final boss, or -1. One serum a fight per status.</summary>
    /// <param name="coveredByGear">Statuses the held gear resists ("Poison" for the Angel Robe): their serums are kept.</param>
    public static int PickBossSerum(IReadOnlyList<uint> heldItemIds, int board, IReadOnlySet<uint> usedThisBattle,
        IReadOnlyCollection<string>? coveredByGear = null)
    {
        foreach (var (status, rows) in BossSerumGroups(board))
        {
            if (usedThisBattle.Any(id => rows.Contains((int)id - CrucibleItemIconOffset)) || coveredByGear?.Contains(status) == true)
                continue;
            foreach (var row in rows)
            {
                for (var slot = 0; slot < heldItemIds.Count; slot++)
                {
                    if (heldItemIds[slot] == (uint)(row + CrucibleItemIconOffset))
                        return slot;
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// Shop rows of serums to buy for the final boss: the best affordable one for each status not already answered by a
    /// held serum or by gear, while item slots are free. Rows in buying order.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForBossSerums(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, IReadOnlyCollection<int> heldRows, int board,
        IReadOnlyCollection<string>? coveredByGear = null)
    {
        var buys = new List<int>();
        foreach (var (status, rows) in BossSerumGroups(board))
        {
            if (heldRows.Count + buys.Count >= MaxCrucibleItemsHeld || heldRows.Any(rows.Contains)
                || coveredByGear?.Contains(status) == true)
                continue;
            foreach (var row in rows)
            {
                if (offers.FirstOrDefault(o => o.ItemId == row && !o.Sold && o.Price <= tokens) is { ItemId: > 0 } offer)
                {
                    tokens -= offer.Price;
                    buys.Add(offer.Row);
                    break;
                }
            }
        }

        return buys;
    }

    /// <summary>Presses of one Eye a battle before it is left for the next (the game refuses one mid-action).</summary>
    public const int EyeMaxTries = 3;

    /// <summary>HUD slot of a held Eye not yet used this battle, or -1.</summary>
    public static int PickEye(IReadOnlyList<uint> heldItemIds, IReadOnlySet<uint> usedThisBattle)
    {
        for (var slot = 0; slot < heldItemIds.Count; slot++)
        {
            if (EyeItemIds.Contains(heldItemIds[slot]) && !usedThisBattle.Contains(heldItemIds[slot]))
                return slot;
        }

        return -1;
    }

    /// <summary>The board with the Siren, whose bunched adds a Fang clears (Third Board).</summary>
    public const int SirenBoardIndex = 3;

    /// <summary><see cref="HealRestorePct"/> by XBMItem row.</summary>
    public static int ShopRestorePct(int itemRow, bool ribbonHeld = false) =>
        HealRestorePct((uint)(itemRow + CrucibleItemIconOffset), ribbonHeld);

    /// <summary>
    /// Healing items to buy, strongest first and cheaper on a tie, while a slot and tokens are free; never feed or gear.
    /// With <paramref name="wantFang"/> the strongest affordable Fang goes first. Rows in buying order.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForPotions(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int itemsHeld, Func<int, bool> isCrucibleItem, bool wantFang = false,
        bool ribbonHeld = false)
    {
        var buys = new List<int>();
        if (wantFang && itemsHeld < MaxCrucibleItemsHeld
            && offers.Where(o => !o.Sold && o.Price <= tokens && FangItemIds.Contains((uint)(o.ItemId + CrucibleItemIconOffset)))
                .OrderBy(o => FangItemIds.ToList().IndexOf((uint)(o.ItemId + CrucibleItemIconOffset)))
                .FirstOrDefault() is { ItemId: > 0 } fang)
        {
            tokens -= fang.Price;
            buys.Add(fang.Row);
        }

        foreach (var offer in offers
                     .Where(o => !o.Sold && isCrucibleItem(o.ItemId) && ShopRestorePct(o.ItemId, ribbonHeld) > 0)
                     .OrderByDescending(o => ShopRestorePct(o.ItemId, ribbonHeld)).ThenBy(o => o.Price))
        {
            if (itemsHeld + buys.Count >= MaxCrucibleItemsHeld)
                break;
            if (offer.Price > tokens)
                continue;
            tokens -= offer.Price;
            buys.Add(offer.Row);
        }

        return buys;
    }

    /// <summary>
    /// Beast gear to buy with the tokens left after the potions: best <see cref="TreasureScore"/> first, cheaper on a
    /// tie, while affordable and fewer than ten are held. Gear scoring 0 or less is never bought. Rows in buying order.
    /// </summary>
    /// <param name="gearHeld">Pieces held now; null when unknown (the game refuses an eleventh, and the buy times out).</param>
    /// <param name="anyGear">
    /// Buy every piece whose downsides the held gear counters, not just the ones that score; with
    /// <paramref name="wantedOnly"/>, only pieces giving a wanted resistance.
    /// </param>
    public static IReadOnlyList<int> ShopBuysForGear(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int? gearHeld, Func<int, bool> isGear,
        Func<int, string?> effectOf, IReadOnlyCollection<string>? wantedResistances = null, bool anyGear = false,
        IReadOnlyCollection<string?>? heldEffects = null, bool wantedOnly = false)
    {
        // Re-scored after each buy: a resistance just bought stops counting, and a counter just bought lets the piece it
        // answers through.
        var buys = new List<int>();
        var wanted = wantedResistances?.ToList() ?? [];
        var owned = heldEffects?.ToList() ?? [];
        var left = offers.Where(o => !o.Sold && isGear(o.ItemId)).ToList();
        while ((gearHeld ?? 0) + buys.Count < HeldGearMaxRows)
        {
            var best = left
                .Where(o => o.Price <= tokens)
                .Where(o => !wantedOnly || ResistancesOf(effectOf(o.ItemId)).Any(wanted.Contains))
                .Select(o => (Offer: o, Score: TreasureScore(effectOf(o.ItemId), wanted)))
                .Where(x => anyGear ? !HasUncounteredDownside(effectOf(x.Offer.ItemId), owned) : x.Score > 0)
                .OrderByDescending(x => x.Score).ThenBy(x => x.Offer.Price)
                .FirstOrDefault();
            if (best.Offer.ItemId == 0)
                break;
            tokens -= best.Offer.Price;
            buys.Add(best.Offer.Row);
            left.Remove(best.Offer);
            owned.Add(effectOf(best.Offer.ItemId));
            var covered = ResistancesOf(effectOf(best.Offer.ItemId)).ToHashSet(StringComparer.Ordinal);
            wanted.RemoveAll(covered.Contains);
        }

        return buys;
    }

    /// <summary>
    /// Gear to reach ten pieces for Walking Armory, planned before the potions: the cheapest piece whose downsides the
    /// held gear counters, repeatedly. At the last shop only when this shop can finish the ten. Empty when the gear held
    /// is unknown.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForGearCount(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int? gearHeld, Func<int, bool> isGear,
        Func<int, string?> effectOf, IReadOnlyCollection<string?>? heldEffects, bool lastShop)
    {
        if (gearHeld is not { } held)
            return [];
        var buys = new List<int>();
        var owned = heldEffects?.ToList() ?? [];
        var left = offers.Where(o => !o.Sold && isGear(o.ItemId)).ToList();
        while (held + buys.Count < HeldGearMaxRows)
        {
            // Re-checked after each buy: a counter just bought lets the piece it answers through.
            var next = left
                .Where(o => o.Price <= tokens && !HasUncounteredDownside(effectOf(o.ItemId), owned))
                .OrderBy(o => o.Price)
                .FirstOrDefault();
            if (next.ItemId == 0)
                break;
            tokens -= next.Price;
            buys.Add(next.Row);
            left.Remove(next);
            owned.Add(effectOf(next.ItemId));
        }

        return lastShop && held + buys.Count < HeldGearMaxRows ? [] : buys;
    }

    /// <summary>
    /// Coffer pick on a degree: gear over any Crucible item, never a piece with an uncountered downside. Gear by
    /// <see cref="DegreeSlotFor"/>, then <see cref="DegreeSlotRank"/>, then <see cref="TreasureScore"/>; the usual
    /// <see cref="PickTreasure"/> when no gear is fit to take.
    /// </summary>
    public static int PickTreasureOnDegree(
        IReadOnlyList<int> offers, Func<int, bool> isGear, Func<int, string?> effectOf,
        IReadOnlyCollection<string?> heldEffects, CrucibleElement bossWeakness, IReadOnlySet<int>? takenRows = null,
        IReadOnlyCollection<string>? wantedResistances = null, BossDamageKind bossDamage = BossDamageKind.Unknown)
    {
        var best = -1;
        var bestKey = (Slot: int.MinValue, Rank: int.MinValue, Score: float.MinValue);
        for (var i = 0; i < offers.Count; i++)
        {
            var effect = offers[i] == 0 ? null : effectOf(offers[i]);
            if (offers[i] == 0 || takenRows?.Contains(i) == true || !isGear(offers[i])
                || InflictsDoomOnSelf(effect) || HasUncounteredDownside(effect, heldEffects))
                continue;
            var slot = DegreeSlotFor(effect, heldEffects, bossDamage, wantedResistances ?? []);
            var key = ((int)slot, DegreeSlotRank(slot, effect, bossWeakness, bossDamage), TreasureScore(effect, wantedResistances));
            if (key.CompareTo(bestKey) > 0)
            {
                bestKey = key;
                best = i;
            }
        }

        if (best >= 0)
            return best;
        // An item over a piece with an uncountered downside, that piece only when nothing else is left.
        var safe = offers.Select(id => id != 0 && isGear(id) && HasUncounteredDownside(effectOf(id), heldEffects) ? 0 : id).ToList();
        var item = PickTreasure(safe, effectOf, takenRows, wantedResistances);
        return item >= 0 ? item : PickTreasure(offers, effectOf, takenRows, wantedResistances);
    }

    private static readonly System.Text.RegularExpressions.Regex AutoAttackAxeLine =
        new(@"Deals additional (?<element>[a-z]+) damage with a potency of \d+ after each auto-attack",
            System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>An elemental axe's element, None for anything else. Only one such piece takes effect.</summary>
    public static CrucibleElement AxeElement(string? effect)
    {
        var m = effect == null ? null : AutoAttackAxeLine.Match(effect);
        return m is not { Success: true } ? CrucibleElement.None : m.Groups["element"].Value switch
        {
            "fire" => CrucibleElement.Fire,
            "ice" => CrucibleElement.Ice,
            "lightning" => CrucibleElement.Lightning,
            "earth" => CrucibleElement.Earth,
            "water" => CrucibleElement.Water,
            "wind" => CrucibleElement.Wind,
            _ => CrucibleElement.None,
        };
    }

    /// <summary>
    /// The axe of the wanted weakness (2), any other axe (1), the rest (0). Axes score 0 by <see cref="TreasureScore"/>,
    /// having no "+N%" line.
    /// </summary>
    public static int DamageGearRank(string? effect, CrucibleElement wantedElement)
    {
        var element = AxeElement(effect);
        return element == CrucibleElement.None ? 0 : wantedElement != CrucibleElement.None && element == wantedElement ? 2 : 1;
    }

    public static bool IsAxeElement(CrucibleElement element)
        => element is CrucibleElement.Fire or CrucibleElement.Wind or CrucibleElement.Earth or CrucibleElement.Lightning
            or CrucibleElement.Ice or CrucibleElement.Water;

    /// <summary>
    /// The axe element to want: the weakness of the soonest battle ahead (either side of a fork) that an axe can hit,
    /// else <paramref name="finalBossWeakness"/>.
    /// </summary>
    public static CrucibleElement AxeElementAhead(
        IReadOnlyList<CrucibleStage> route, int currentMove, Func<int, CrucibleElement> weaknessOf,
        CrucibleElement finalBossWeakness)
    {
        var ahead = route.Where(s => s.Move > currentMove).OrderBy(s => s.Move)
            .SelectMany(s => (s.IsBattle ? [s.Battle] : Array.Empty<int>())
                .Concat(s.Options.Where(o => o.Battle != 0).Select(o => o.Battle)));
        foreach (var battle in ahead)
        {
            var weakness = weaknessOf(battle);
            if (IsAxeElement(weakness))
                return weakness;
        }

        return finalBossWeakness;
    }

    /// <summary>What a board's final boss mostly hits with, from TPLemont's D3 guides. Lauda (board 5) is not stated.</summary>
    public static BossDamageKind FinalBossDamage(int board) => board switch
    {
        1 or 4 => BossDamageKind.Magic,
        2 or 3 => BossDamageKind.Physical,
        _ => BossDamageKind.Unknown,
    };

    public static bool ReducesBossDamage(string? effect, BossDamageKind kind) => BossDamageCut(effect, kind) > 0;

    /// <summary>Percent cut: Damage Taken plus the Vulnerability matching <paramref name="kind"/>.</summary>
    public static int BossDamageCut(string? effect, BossDamageKind kind)
        => -StatValue(effect, "Damage Taken")
           - (kind == BossDamageKind.Physical ? StatValue(effect, "Physical Vulnerability") : 0)
           - (kind == BossDamageKind.Magic ? StatValue(effect, "Magic Vulnerability") : 0);

    /// <summary>Gear that hits back on each physical hit taken (Briar Armor); with it the beastmaster should take the hits.</summary>
    public static bool CountersPhysicalHits(string? effect) =>
        effect != null && effect.Contains("each time you suffer physical damage", StringComparison.Ordinal);

    // Degree gear list, from TPLemont's D3 guide: 1 elemental axe; 1-2 crit; 1-2 special effects; 5-6 HP stacking, HP over
    // damage reduction; 1 paralysis/poison resist if needed. Pure Damage Dealt gear is not on it.

    /// <summary>A higher value is taken first.</summary>
    public enum DegreeGearSlot
    {
        None = 0,
        StatusResist = 1,
        HpStacking = 2,
        SpecialEffect = 3,
        Crit = 4,
        Axe = 5,
    }

    public const int DegreeCritWanted = 2, DegreeSpecialWanted = 2, DegreeHpWanted = 6;

    /// <summary>Critical Hit Rate +8% or more (excludes the Crown of the Wild's 3).</summary>
    public static bool IsCritGear(string? effect) => StatValue(effect, "Critical Hit Rate") >= 8;

    /// <summary>Blink (Wind Shield, Mirage Vest) or hitting back (Briar Armor).</summary>
    public static bool IsSpecialEffectGear(string? effect)
        => effect != null && (effect.Contains("Blink", StringComparison.Ordinal) || CountersPhysicalHits(effect));

    /// <summary>Maximum HP up, or a cut to the final boss's kind of damage.</summary>
    public static bool IsHpStackingGear(string? effect, BossDamageKind kind)
        => StatValue(effect, "Maximum HP") > 0 || ReducesBossDamage(effect, kind);

    /// <summary>
    /// The list slot a piece fills given the gear held, or None. A piece whose slot is full falls through to the next it
    /// fits. The resist is one piece for any status the board wants.
    /// </summary>
    public static DegreeGearSlot DegreeSlotFor(
        string? effect, IReadOnlyCollection<string?> heldEffects, BossDamageKind kind, IReadOnlyCollection<string> wantedResistances)
    {
        if (AxeElement(effect) != CrucibleElement.None)
            return heldEffects.Any(held => AxeElement(held) != CrucibleElement.None) ? DegreeGearSlot.None : DegreeGearSlot.Axe;
        if (IsCritGear(effect) && heldEffects.Count(IsCritGear) < DegreeCritWanted)
            return DegreeGearSlot.Crit;
        if (IsSpecialEffectGear(effect) && heldEffects.Count(IsSpecialEffectGear) < DegreeSpecialWanted)
            return DegreeGearSlot.SpecialEffect;
        if (IsHpStackingGear(effect, kind) && heldEffects.Count(held => IsHpStackingGear(held, kind)) < DegreeHpWanted)
            return DegreeGearSlot.HpStacking;
        if ((ResistancesOf(effect).Any(wantedResistances.Contains) || IsCrimsonRibbon(effect))
            && !heldEffects.Any(held => ResistancesOf(held).Any(wantedResistances.Contains) || IsCrimsonRibbon(held)))
            return DegreeGearSlot.StatusResist;
        return DegreeGearSlot.None;
    }

    /// <summary>
    /// The Crimson Ribbon by its effect. It is the resist pick on any board, since with it every soul serum is a 50% heal.
    /// </summary>
    public static bool IsCrimsonRibbon(string? effect)
    {
        var resists = ResistancesOf(effect).ToList();
        return resists.Contains("Petrification") && resists.Contains("Blind") && resists.Contains("Paralysis");
    }

    /// <summary>
    /// Best within a slot: the axe of the weakness ahead; most crit; most Max HP then biggest damage cut; the Ribbon, then
    /// a paralysis or poison resist.
    /// </summary>
    public static int DegreeSlotRank(DegreeGearSlot slot, string? effect, CrucibleElement weakness, BossDamageKind kind) => slot switch
    {
        DegreeGearSlot.Axe => DamageGearRank(effect, weakness),
        DegreeGearSlot.Crit => StatValue(effect, "Critical Hit Rate"),
        DegreeGearSlot.HpStacking => (StatValue(effect, "Maximum HP") * 100) + BossDamageCut(effect, kind),
        DegreeGearSlot.StatusResist => IsCrimsonRibbon(effect) ? 2 : ResistancesOf(effect).Any(r => r is "Paralysis" or "Poison") ? 1 : 0,
        _ => 0,
    };

    /// <summary>
    /// Degree gear to buy, best slot first and re-judged after each buy: only pieces whose downsides the held gear
    /// counters, while fewer than ten are held (cheapest on a tie). Rows in buying order.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForDegreeGear(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int? gearHeld, Func<int, bool> isGear,
        Func<int, string?> effectOf, IReadOnlyCollection<string?>? heldEffects, CrucibleElement weakness,
        BossDamageKind kind, IReadOnlyCollection<string> wantedResistances)
    {
        var buys = new List<int>();
        var owned = heldEffects?.ToList() ?? [];
        var left = offers.Where(o => !o.Sold && isGear(o.ItemId)).ToList();
        while ((gearHeld ?? 0) + buys.Count < HeldGearMaxRows)
        {
            var next = left
                .Where(o => o.Price <= tokens)
                .Select(o => (Offer: o, Effect: effectOf(o.ItemId)))
                .Where(x => !InflictsDoomOnSelf(x.Effect) && !HasUncounteredDownside(x.Effect, owned))
                .Select(x => (x.Offer, x.Effect, Slot: DegreeSlotFor(x.Effect, owned, kind, wantedResistances)))
                .Where(x => x.Slot != DegreeGearSlot.None)
                .OrderByDescending(x => x.Slot)
                .ThenByDescending(x => DegreeSlotRank(x.Slot, x.Effect, weakness, kind))
                .ThenBy(x => x.Offer.Price)
                .FirstOrDefault();
            if (next.Offer.ItemId == 0)
                break;
            tokens -= next.Offer.Price;
            buys.Add(next.Offer.Row);
            left.Remove(next.Offer);
            owned.Add(next.Effect);
        }

        return buys;
    }

    /// <summary>
    /// Legendary: the cheapest Crucible items to reach ten for Habitual Hoarder, at the last shop only and only when this
    /// shop can finish the ten. Only when Hoarder pays more than it costs: Coin Clutcher (pass 0 once tokens were spent)
    /// and Rolling in Riches when the bill takes tokens under 2,000.
    /// </summary>
    public static IReadOnlyList<int> ShopBuysForHoarder(
        IReadOnlyList<CrucibleShopOffer> offers, int tokens, int itemsHeld, Func<int, bool> isCrucibleItem,
        bool shopAhead, int hoarderPoints, int coinClutcherPoints, int rollingInRichesPoints)
    {
        var need = MaxCrucibleItemsHeld - itemsHeld;
        if (shopAhead || need <= 0 || hoarderPoints <= 0)
            return [];
        var cheapest = offers.Where(o => !o.Sold && isCrucibleItem(o.ItemId)).OrderBy(o => o.Price).Take(need).ToList();
        var cost = cheapest.Sum(o => o.Price);
        if (cheapest.Count < need || cost > tokens)
            return [];
        var lost = coinClutcherPoints
                   + (rollingInRichesPoints > 0 && tokens >= CrucibleBonusRules.RollingInRichesMinTokens
                      && tokens - cost < CrucibleBonusRules.RollingInRichesMinTokens ? rollingInRichesPoints : 0);
        return hoarderPoints > lost ? cheapest.Select(o => o.Row).ToList() : [];
    }

    /// <summary>
    /// Done when no untaken gear is left, the guard is reached, or the game refused the last take (full gear inventory).
    /// A taken piece stays listed in the offers, so taken rows are remembered rather than read back.
    /// </summary>
    public static bool LootGearDone(bool gearOffered, int takes, bool lastTakeRefused)
        => !gearOffered || takes >= MaxGearTakes || lastTakeRefused;

    /// <summary>The first untaken offered row that is beast gear, or -1. Rows are not sorted by type.</summary>
    public static int PickGear(IReadOnlyList<int> offers, Func<int, bool> isGear, IReadOnlySet<int>? takenRows = null)
    {
        for (var i = 0; i < offers.Count; i++)
        {
            if (offers[i] != 0 && isGear(offers[i]) && takenRows?.Contains(i) != true)
                return i;
        }

        return -1;
    }

    /// <summary>The treasure coffer's offers: an XBMItem id at 6 + 5·i, up to four; a pick is [2, i].</summary>
    public const int TreasureFirstOfferId = 6;
    public const int TreasureMaxRows = 4;

    public static int TreasureItemIdIndex(int row) => TreasureFirstOfferId + (LootRowStride * row);

    // Worth of one point of each stat in a coffer pick. HP carries between battles, so survival outranks damage.
    // Taken and vulnerability weights are negative because lower is better.
    private static readonly (string Stat, float Weight)[] TreasureWeights =
    [
        ("Maximum HP", 1.0f),
        ("Damage Taken", -1.5f),
        ("Physical Vulnerability", -1.0f),
        ("Magic Vulnerability", -0.6f),
        ("Physical Damage Dealt", 0.5f),
        ("Magic Damage Dealt", 0.15f),
        ("Damage Dealt", 0.6f),
        ("Haste", 0.4f),
        ("Critical Hit Rate", 0.3f),
        ("Evasion", 0.3f),
        ("Rapid Recast", 0.2f),
        ("Movement Speed", 0.2f),
        ("TP Accumulation", 0.1f),
        ("Block Strength", 0.05f),
        ("Loot Drop Rate", 0.05f),
        ("Territory Tokens Earned", 0.05f),
    ];

    private static readonly System.Text.RegularExpressions.Regex TreasureStatLine =
        new(@"^(?<stat>[A-Za-z' ]+?) (?<sign>[+-])(?<n>\d+)%", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Per point of a resistance the board calls for ("Paralysis Resistance +100%" scores 35).</summary>
    public const float WantedResistanceWeight = 0.35f;

    /// <summary>
    /// Statuses worth resisting, by board (<see cref="CrucibleBoard.Index"/>): 1 Pas de Seul's sleep and poison; 2 Doom;
    /// 3 uncleansable Paralysis; 4 Borgny's poison and Morbol; 5 Lauda's paralysis, Doom and petrification.
    /// </summary>
    public static IReadOnlyList<string> WantedResistances(int board) => board switch
    {
        1 => ["Sleep", "Poison"],
        2 => ["Doom"],
        3 => ["Paralysis"],
        4 => ["Poison", "Paralysis"],
        5 => ["Paralysis", "Doom", "Petrification"],
        _ => [],
    };

    private static readonly System.Text.RegularExpressions.Regex RecoverAfterBattle =
        new(@"Recovers (?<n>\d+)% of maximum HP at the end of battles", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Statuses a piece of gear resists ("Sleep" for "Sleep Resistance +100%").</summary>
    public static IEnumerable<string> ResistancesOf(string? effect)
    {
        if (string.IsNullOrEmpty(effect))
            yield break;
        foreach (var raw in effect.Split('\n', '\r'))
        {
            var m = TreasureStatLine.Match(raw.Trim());
            if (m.Success && m.Groups["sign"].Value == "+" && m.Groups["stat"].Value.EndsWith(" Resistance", StringComparison.Ordinal))
                yield return m.Groups["stat"].Value[..^" Resistance".Length];
        }
    }

    /// <summary>The board's wanted resistances the held gear does not already give.</summary>
    public static IReadOnlyList<string> WantedResistancesLeft(int board, IEnumerable<string?> heldGearEffects)
    {
        var held = heldGearEffects.SelectMany(ResistancesOf).ToHashSet(StringComparer.Ordinal);
        return WantedResistances(board).Where(r => !held.Contains(r)).ToList();
    }

    /// <summary>
    /// Gear that can Doom the beastmaster (the Demonic Helm: 1% per hit taken, a 2 s Doom that KOs). Never taken or bought.
    /// </summary>
    public static bool InflictsDoomOnSelf(string? effect)
        => effect != null && effect.Contains("inflict Doom on self", StringComparison.OrdinalIgnoreCase);

    private static readonly System.Text.RegularExpressions.Regex OnSelfStatus =
        new(@"inflict (?<status>[A-Za-z ]+?) on self", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Whether a piece carries a downside the held gear does not counter: a status on self (countered by that status's
    /// resistance; other "on self" effects are never countered), Slow, or a good stat lowered (Movement Speed is
    /// countered by as much Movement Speed held).
    /// </summary>
    public static bool HasUncounteredDownside(string? effect, IReadOnlyCollection<string?> heldEffects)
    {
        if (string.IsNullOrEmpty(effect))
            return false;
        var resists = heldEffects.SelectMany(ResistancesOf).ToHashSet(StringComparer.Ordinal);
        var speed = heldEffects.Sum(e => StatValue(e, "Movement Speed"));
        foreach (var raw in effect.Split('\n', '\r'))
        {
            var line = raw.Trim();
            var onSelf = OnSelfStatus.Match(line);
            if (onSelf.Success)
            {
                if (!resists.Contains(onSelf.Groups["status"].Value))
                    return true;
                continue;
            }

            if (line.Contains("on self", StringComparison.Ordinal))
                return true;
            var m = TreasureStatLine.Match(line);
            if (!m.Success)
                continue;
            var stat = m.Groups["stat"].Value;
            var minus = m.Groups["sign"].Value == "-";
            if (stat == "Slow" && !minus)
                return true;
            if (!minus || !TreasureWeights.Any(w => w.Stat == stat && w.Weight > 0f))
                continue;
            if (stat == "Movement Speed" && speed >= int.Parse(m.Groups["n"].Value))
                continue;
            return true;
        }

        return false;
    }

    /// <summary>Sum of a stat's "+N%" and "-N%" lines.</summary>
    private static int StatValue(string? effect, string stat)
    {
        if (string.IsNullOrEmpty(effect))
            return 0;
        var total = 0;
        foreach (var raw in effect.Split('\n', '\r'))
        {
            var m = TreasureStatLine.Match(raw.Trim());
            if (m.Success && m.Groups["stat"].Value == stat)
                total += int.Parse(m.Groups["n"].Value) * (m.Groups["sign"].Value == "-" ? -1 : 1);
        }

        return total;
    }

    public const float DoomOnSelfScore = -1000f;

    /// <summary>
    /// Worth of a piece of gear from its effect text (XBMItem column 12): survival first, then damage; an "on self"
    /// effect costs points. A wanted resistance scores <see cref="WantedResistanceWeight"/> per point.
    /// </summary>
    public static float TreasureScore(string? effect, IReadOnlyCollection<string>? wantedResistances = null)
    {
        if (string.IsNullOrEmpty(effect))
            return 0f;
        if (InflictsDoomOnSelf(effect))
            return DoomOnSelfScore;

        var score = 0f;
        foreach (var raw in effect.Split('\n', '\r'))
        {
            var line = raw.Trim();
            var m = TreasureStatLine.Match(line);
            if (m.Success)
            {
                var stat = m.Groups["stat"].Value;
                var value = int.Parse(m.Groups["n"].Value) * (m.Groups["sign"].Value == "-" ? -1 : 1);
                if (wantedResistances != null && stat.EndsWith(" Resistance", StringComparison.Ordinal)
                    && wantedResistances.Contains(stat[..^" Resistance".Length]))
                {
                    score += WantedResistanceWeight * value;
                    continue;
                }

                foreach (var (name, weight) in TreasureWeights)
                {
                    if (string.Equals(stat, name, StringComparison.Ordinal))
                    {
                        score += weight * value;
                        break;
                    }
                }

                continue;
            }

            var recover = RecoverAfterBattle.Match(line);
            if (recover.Success)
                score += 1.2f * int.Parse(recover.Groups["n"].Value);
            else if (line.StartsWith("Revives beastmaster", StringComparison.Ordinal))
                score += 40f;
            else if (line.Contains("on self", StringComparison.Ordinal))
                score -= 8f;
        }

        return score;
    }

    /// <summary>
    /// Best <see cref="TreasureScore"/> among untaken offers (first on a tie), never Doom-on-self gear, or -1. A thief's
    /// knife gives two picks, and the window stays open for the second.
    /// </summary>
    public static int PickTreasure(
        IReadOnlyList<int> offers, Func<int, string?> effectOf, IReadOnlySet<int>? takenRows = null,
        IReadOnlyCollection<string>? wantedResistances = null)
    {
        var best = -1;
        var bestScore = float.MinValue;
        for (var i = 0; i < offers.Count; i++)
        {
            if (offers[i] == 0 || takenRows?.Contains(i) == true || InflictsDoomOnSelf(effectOf(offers[i])))
                continue;
            var score = TreasureScore(effectOf(offers[i]), wantedResistances);
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }

    /// <summary>
    /// Legendary takes no beast gear, for Nameday Attire (750). Walking Armory (500) needs ten pieces, which free loot
    /// does not reach.
    /// </summary>
    public static bool LegendaryTakesGear => false;

    /// <summary>The coffer's close button; then Yes to "Close the coffer without receiving any items?".</summary>
    public const int TreasureCloseEvent = 0;

    /// <summary>Legendary: close the coffer when every untaken offer is beast gear. False when nothing is offered.</summary>
    public static bool CloseCofferForNameday(IReadOnlyList<int> offers, Func<int, bool> isGear, IReadOnlySet<int>? takenRows = null)
    {
        var any = false;
        for (var i = 0; i < offers.Count; i++)
        {
            if (offers[i] == 0 || takenRows?.Contains(i) == true)
                continue;
            if (!isGear(offers[i]))
                return false;
            any = true;
        }

        return any;
    }

    /// <summary>
    /// Legendary: the best offer that is not beast gear (gear loses Nameday Attire); gear only when nothing else is left.
    /// </summary>
    public static int PickTreasureAvoidingGear(
        IReadOnlyList<int> offers, Func<int, bool> isGear, Func<int, string?> effectOf, IReadOnlySet<int>? takenRows = null,
        IReadOnlyCollection<string>? wantedResistances = null)
    {
        var nonGear = offers.Select(id => isGear(id) ? 0 : id).ToList();
        var pick = PickTreasure(nonGear, effectOf, takenRows, wantedResistances);
        return pick >= 0 ? pick : PickTreasure(offers, effectOf, takenRows, wantedResistances);
    }

    /// <summary>The start of each Yes/No prompt the autopilot's own clicks raise; any other prompt is the player's.</summary>
    public static readonly string[] KnownPrompts =
    [
        "Take ",                          // "Take 203 territory tokens?" / "Take the astral wristlet?"
        "Some loot remains unclaimed.",   // leaving the spoils
        "Choose the ",                    // treasure coffer
        "Conclude purchasing and leave",  // leaving the shop
        "Purchase the ",                  // buying a Crucible item, should the shop ask (never a feed: those are not bought)
        "Sell the ",                      // selling: "Sell the pinch of temporal sand for 315 territory tokens?"
        "Rest ",                          // campsite: "Rest and recover 45%…" / "Rest alone while your familiars keep watch…"
        "Leave the campsite",             // campsite, Legendary: "Leave the campsite without resting? / You cannot return…"
        "Close the coffer",               // coffer, Legendary: "Close the coffer without receiving any items? / You cannot reopen…"
    ];

    /// <summary>Answer Yes only to a prompt the autopilot itself just raised.</summary>
    public static bool ShouldConfirm(string prompt, string? expected) =>
        expected != null && prompt.StartsWith(expected, StringComparison.Ordinal) && KnownPrompts.Contains(expected)
        && !prompt.Contains(" and feed it ", StringComparison.Ordinal); // a feed's purchase picks a beast: never ours

    /// <summary>Under this much HP the beastmaster rests alone: 90% for you, against 45% when a beast shares it.</summary>
    public const float RestAloneBelowSelfHpPct = 0.50f;

    /// <summary>
    /// Who rests with the beastmaster: nobody (-1) under <see cref="RestAloneBelowSelfHpPct"/>, else the standing team
    /// member with the lowest HP fraction; -1 when nobody is standing.
    /// </summary>
    public static int CampsitePick(IReadOnlyList<(uint Hp, uint MaxHp)> team, float selfHpPct = 1f)
    {
        if (selfHpPct < RestAloneBelowSelfHpPct)
            return -1;

        var best = -1;
        var bestFraction = double.MaxValue;
        for (var i = 0; i < team.Count; i++)
        {
            var (hp, max) = team[i];
            if (hp == 0 || max == 0)
                continue;
            var fraction = (double)hp / max;
            if (fraction < bestFraction)
            {
                bestFraction = fraction;
                best = i;
            }
        }

        return best;
    }

    /// <summary>Start the battle once the horns have been set for it and have stood a moment.</summary>
    public static bool ShouldStartBattle(int upcomingBattle, int hornsReadyFor, TimeSpan sinceHornsReady, int alreadyStarted) =>
        upcomingBattle != 0
        && hornsReadyFor == upcomingBattle
        && sinceHornsReady >= StartBattleAfter
        && alreadyStarted != upcomingBattle;
}
