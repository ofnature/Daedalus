using System;
using System.Linq;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Data;
using DalamudCardType = Dalamud.Game.ClientState.JobGauge.Enums.CardType;
using DalamudDrawType = Dalamud.Game.ClientState.JobGauge.Enums.DrawType;

namespace Daedalus.Services.Astrologian;

public sealed class CardTrackingService : ICardTrackingService
{
    private const float FallbackCooldownSeconds = 120f;

    private readonly IJobGauges _jobGauges;

    public CardTrackingService(IJobGauges jobGauges)
    {
        _jobGauges = jobGauges;
    }

    private ASTGauge Gauge => _jobGauges.Get<ASTGauge>();

    /// <summary>The three hand cards, read as the obsolete <c>ASTGauge.DrawnCards</c> did.</summary>
    private DalamudCardType[] DrawnCards()
    {
        var gauge = Gauge;
        return [gauge.Card1, gauge.Card2, gauge.Card3];
    }

    /// <summary>TheBalance if any astral card is in hand, else TheSpear if any umbral card.</summary>
    public ASTActions.CardType CurrentCard => GetCurrentCard();

    public ASTActions.CardType MinorArcanaCard => GetMinorArcanaCard();

    public bool HasCard => HasBalance || HasSpear;

    public bool HasMinorArcana => MinorArcanaCard != ASTActions.CardType.None;

    /// <summary>Any astral card (Balance, Bole, Arrow), played with Play I.</summary>
    public bool HasBalance => HasAnyAstralCard();

    /// <summary>Any umbral card (Spear, Ewer, Spire), played with Play II.</summary>
    public bool HasSpear => HasAnyUmbralCard();

    public bool HasLord => MinorArcanaCard == ASTActions.CardType.Lord;
    public bool HasLady => MinorArcanaCard == ASTActions.CardType.Lady;

    public bool HasTheBalance => GetHasCardType(DalamudCardType.Balance);
    public bool HasTheSpear => GetHasCardType(DalamudCardType.Spear);
    public bool HasTheBole => GetHasCardType(DalamudCardType.Bole);
    public bool HasTheArrow => GetHasCardType(DalamudCardType.Arrow);
    public bool HasTheEwer => GetHasCardType(DalamudCardType.Ewer);
    public bool HasTheSpire => GetHasCardType(DalamudCardType.Spire);

    /// <summary>Astral draw is the next valid draw and won't overdraw umbral cards.</summary>
    public bool CanAstralDraw => CanDraw(DalamudDrawType.Astral, DalamudCardType.Spear);

    /// <summary>Umbral draw is the next valid draw and won't overdraw astral cards.</summary>
    public bool CanUmbralDraw => CanDraw(DalamudDrawType.Umbral, DalamudCardType.Balance);

    // The seal system does not exist in Dawntrail; the seal members always read empty.
    public int SealCount => GetSealCount();

    public int UniqueSealCount => GetUniqueSealCount();

    public bool HasLunarSeal => GetHasSeal(ASTActions.SealType.Lunar);
    public bool HasSolarSeal => GetHasSeal(ASTActions.SealType.Solar);
    public bool HasCelestialSeal => GetHasSeal(ASTActions.SealType.Celestial);

    public bool CanUseAstrodyne => SealCount >= 3;

    public bool HasDiviningStatus => GetHasDiviningStatus();

    public bool IsMeleeCard => CurrentCard == ASTActions.CardType.TheBalance;

    public bool IsRangedCard => CurrentCard == ASTActions.CardType.TheSpear;

    /// <summary>Astral cards in hand.</summary>
    public int BalanceCount => CountAstralCards();

    /// <summary>Umbral cards in hand.</summary>
    public int SpearCount => CountUmbralCards();

    public int TotalCardsInHand => GetTotalCardsInHand();

    /// <summary>Card enum names and values, for debugging.</summary>
    public string RawCardTypes => GetRawCardTypes();

    public ASTActions.SealType GetSealForCurrentCard()
    {
        return CurrentCard switch
        {
            ASTActions.CardType.TheBalance => ASTActions.SealType.Solar,
            ASTActions.CardType.TheSpear => ASTActions.SealType.Lunar,
            _ => ASTActions.SealType.None
        };
    }

    private ASTActions.CardType GetCurrentCard()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return ASTActions.CardType.None;

            // Astral cards: Balance(1), Bole(2), Arrow(3)
            if (cards.Any(c => c == DalamudCardType.Balance || c == DalamudCardType.Bole || c == DalamudCardType.Arrow))
                return ASTActions.CardType.TheBalance;

            // Umbral cards: Spear(4), Ewer(5), Spire(6)
            if (cards.Any(c => c == DalamudCardType.Spear || c == DalamudCardType.Ewer || c == DalamudCardType.Spire))
                return ASTActions.CardType.TheSpear;

            return ASTActions.CardType.None;
        }
        catch
        {
            return ASTActions.CardType.None;
        }
    }

    private bool GetHasCardType(DalamudCardType cardType)
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return false;

            return cards.Contains(cardType);
        }
        catch
        {
            return false;
        }
    }

    private bool HasAnyAstralCard()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return false;

            return cards.Any(c => c == DalamudCardType.Balance || c == DalamudCardType.Bole || c == DalamudCardType.Arrow);
        }
        catch
        {
            return false;
        }
    }

    private bool HasAnyUmbralCard()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return false;

            return cards.Any(c => c == DalamudCardType.Spear || c == DalamudCardType.Ewer || c == DalamudCardType.Spire);
        }
        catch
        {
            return false;
        }
    }

    private int CountCardType(DalamudCardType cardType)
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return 0;

            return cards.Count(c => c == cardType);
        }
        catch
        {
            return 0;
        }
    }

    private int CountAstralCards()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return 0;

            return cards.Count(c => c == DalamudCardType.Balance || c == DalamudCardType.Bole || c == DalamudCardType.Arrow);
        }
        catch
        {
            return 0;
        }
    }

    private int CountUmbralCards()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return 0;

            return cards.Count(c => c == DalamudCardType.Spear || c == DalamudCardType.Ewer || c == DalamudCardType.Spire);
        }
        catch
        {
            return 0;
        }
    }

    private int GetTotalCardsInHand()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return 0;

            return cards.Count(c => c != DalamudCardType.None);
        }
        catch
        {
            return 0;
        }
    }

    private string GetRawCardTypes()
    {
        try
        {
            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return "Empty";

            var nonEmpty = cards.Where(c => c != DalamudCardType.None).ToList();
            if (nonEmpty.Count == 0)
                return "None";

            return string.Join(", ", nonEmpty.Select(c => $"{c}({(int)c})"));
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }

    private bool CanDraw(DalamudDrawType expectedDraw, DalamudCardType blockingCard)
    {
        try
        {
            if (Gauge.ActiveDraw != expectedDraw)
                return false;

            var cards = DrawnCards();
            if (cards == null || cards.Length == 0)
                return true;

            return !cards.Contains(blockingCard);
        }
        catch
        {
            return false;
        }
    }

    private ASTActions.CardType GetMinorArcanaCard()
    {
        try
        {
            var arcana = Gauge.DrawnCrownCard;

            return arcana switch
            {
                DalamudCardType.Lord => ASTActions.CardType.Lord,
                DalamudCardType.Lady => ASTActions.CardType.Lady,
                _ => ASTActions.CardType.None
            };
        }
        catch
        {
            return ASTActions.CardType.None;
        }
    }

    private static int GetSealCount()
    {
        return 0;
    }

    private static int GetUniqueSealCount()
    {
        return 0;
    }

    private static bool GetHasSeal(ASTActions.SealType sealType)
    {
        return false;
    }

    // TODO: read the Divining status off the player so Oracle can fire.
    private static unsafe bool GetHasDiviningStatus()
    {
        return false;
    }

    public unsafe float GetDrawCooldownRemaining()
    {
        try
        {
            var actionManager = ActionManager.Instance();
            if (actionManager == null)
                return 55f;

            var recastGroup = actionManager->GetRecastGroup(1, ASTActions.AstralDraw.ActionId);
            var recastInfo = actionManager->GetRecastGroupDetail(recastGroup);

            if (recastInfo == null)
                return 0f;

            return recastInfo->Total - recastInfo->Elapsed;
        }
        catch
        {
            return 55f;
        }
    }

    public unsafe float GetDivinationCooldownRemaining()
    {
        try
        {
            var actionManager = ActionManager.Instance();
            if (actionManager == null)
                return FallbackCooldownSeconds;

            var recastGroup = actionManager->GetRecastGroup(1, ASTActions.Divination.ActionId);
            var recastInfo = actionManager->GetRecastGroupDetail(recastGroup);

            if (recastInfo == null)
                return 0f;

            return recastInfo->Total - recastInfo->Elapsed;
        }
        catch
        {
            return FallbackCooldownSeconds;
        }
    }

    public unsafe float GetAstrodyneCooldownRemaining()
    {
        try
        {
            var actionManager = ActionManager.Instance();
            if (actionManager == null)
                return FallbackCooldownSeconds;

            var recastGroup = actionManager->GetRecastGroup(1, ASTActions.Astrodyne.ActionId);
            var recastInfo = actionManager->GetRecastGroupDetail(recastGroup);

            if (recastInfo == null)
                return 0f;

            return recastInfo->Total - recastInfo->Elapsed;
        }
        catch
        {
            return FallbackCooldownSeconds;
        }
    }
}

public interface ICardTrackingService
{
    ASTActions.CardType CurrentCard { get; }

    ASTActions.CardType MinorArcanaCard { get; }

    bool HasCard { get; }

    bool HasMinorArcana { get; }

    /// <summary>Any astral card.</summary>
    bool HasBalance { get; }

    /// <summary>Any umbral card.</summary>
    bool HasSpear { get; }

    bool HasLord { get; }

    bool HasLady { get; }

    bool HasTheBalance { get; }
    bool HasTheSpear { get; }
    bool HasTheBole { get; }
    bool HasTheArrow { get; }
    bool HasTheEwer { get; }
    bool HasTheSpire { get; }
    bool CanAstralDraw { get; }
    bool CanUmbralDraw { get; }

    int SealCount { get; }

    int UniqueSealCount { get; }

    bool HasLunarSeal { get; }
    bool HasSolarSeal { get; }
    bool HasCelestialSeal { get; }

    bool CanUseAstrodyne { get; }

    bool HasDiviningStatus { get; }

    bool IsMeleeCard { get; }

    bool IsRangedCard { get; }

    /// <summary>Astral cards in hand.</summary>
    int BalanceCount { get; }

    /// <summary>Umbral cards in hand.</summary>
    int SpearCount { get; }

    int TotalCardsInHand { get; }

    string RawCardTypes { get; }

    ASTActions.SealType GetSealForCurrentCard();

    float GetDrawCooldownRemaining();

    float GetDivinationCooldownRemaining();

    float GetAstrodyneCooldownRemaining();
}
