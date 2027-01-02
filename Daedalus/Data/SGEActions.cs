using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class SGEActions
{
    #region GCD Heals

    public static readonly ActionDefinition Diagnosis = new()
    {
        ActionId = 24284,
        Name = "Diagnosis",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 400,
        HealPotency = 450
    };

    public static readonly ActionDefinition Prognosis = new()
    {
        ActionId = 24286,
        Name = "Prognosis",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 15f,
        MpCost = 800,
        HealPotency = 300
    };

    public static readonly ActionDefinition EukrasianDiagnosis = new()
    {
        ActionId = 24291,
        Name = "Eukrasian Diagnosis",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield,
        CastTime = 0f, // Instant (Eukrasia modified)
        RecastTime = 2.5f, // Fixed 2.5s when Eukrasian
        Range = 30f,
        MpCost = 900,
        HealPotency = 300,
        ShieldPotency = 540, // 180% of heal potency
        AppliedStatusId = 2607, // Eukrasian Diagnosis shield
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition EukrasianPrognosis = new()
    {
        ActionId = 24292,
        Name = "Eukrasian Prognosis",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield,
        CastTime = 0f, // Instant (Eukrasia modified)
        RecastTime = 2.5f, // Fixed 2.5s when Eukrasian
        Range = 0f,
        Radius = 15f,
        MpCost = 900,
        HealPotency = 100,
        ShieldPotency = 360, // 360% of heal potency for shield portion
        AppliedStatusId = 2609, // Eukrasian Prognosis shield
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition EukrasianPrognosisII = new()
    {
        ActionId = 37034,
        Name = "Eukrasian Prognosis II",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield,
        CastTime = 0f, // Instant (Eukrasia modified)
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 15f,
        MpCost = 900,
        HealPotency = 100,
        ShieldPotency = 360,
        AppliedStatusId = 2609,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition Pneuma = new()
    {
        ActionId = 24318,
        Name = "Pneuma",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy, // Line AoE through target
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 120f,
        Range = 25f,
        Radius = 5f, // Width of line
        MpCost = 0,
        DamagePotency = 600,
        HealPotency = 600 // Party-wide heal
    };

    #endregion

    #region GCD Damage

    public static readonly ActionDefinition Dosis = new()
    {
        ActionId = 24283,
        Name = "Dosis",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 250
    };

    public static readonly ActionDefinition DosisII = new()
    {
        ActionId = 24306,
        Name = "Dosis II",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 320
    };

    public static readonly ActionDefinition DosisIII = new()
    {
        ActionId = 24312,
        Name = "Dosis III",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 380
    };

    public static readonly ActionDefinition Dyskrasia = new()
    {
        ActionId = 24297,
        Name = "Dyskrasia",
        MinLevel = 46,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self, // Self-centered PBAoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 160
    };

    public static readonly ActionDefinition DyskrasiaII = new()
    {
        ActionId = 24315,
        Name = "Dyskrasia II",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self, // Self-centered PBAoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 170
    };

    public static readonly ActionDefinition Toxikon = new()
    {
        ActionId = 24304,
        Name = "Toxikon",
        MinLevel = 66,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 330
    };

    public static readonly ActionDefinition ToxikonII = new()
    {
        ActionId = 24316,
        Name = "Toxikon II",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 380
    };

    public static readonly ActionDefinition Phlegma = new()
    {
        ActionId = 24289,
        Name = "Phlegma",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy, // Frontal AoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f, // Charge time
        Range = 6f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition PhlegmaII = new()
    {
        ActionId = 24307,
        Name = "Phlegma II",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 6f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 510
    };

    public static readonly ActionDefinition PhlegmaIII = new()
    {
        ActionId = 24313,
        Name = "Phlegma III",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f, // 2 charges, 40s per charge
        Range = 6f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    #endregion

    #region GCD DoTs

    public static readonly ActionDefinition EukrasianDosis = new()
    {
        ActionId = 24293,
        Name = "Eukrasian Dosis",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f, // Instant (Eukrasia modified)
        RecastTime = 2.5f, // Fixed 2.5s when Eukrasian
        Range = 25f,
        MpCost = 400,
        DamagePotency = 0,
        AppliedStatusId = 2614, // Eukrasian Dosis DoT
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition EukrasianDosisII = new()
    {
        ActionId = 24308,
        Name = "Eukrasian Dosis II",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 0,
        AppliedStatusId = 2615,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition EukrasianDosisIII = new()
    {
        ActionId = 24314,
        Name = "Eukrasian Dosis III",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 0,
        AppliedStatusId = 2616, // Eukrasian Dosis III DoT
        AppliedStatusDuration = 30f
    };

    /// <summary>Does not stack with Eukrasian Dosis on the same target.</summary>
    public static readonly ActionDefinition EukrasianDyskrasia = new()
    {
        ActionId = 37032,
        Name = "Eukrasian Dyskrasia",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self, // Self-centered PBAoE
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 0,
        AppliedStatusId = 3897, // Eukrasian Dyskrasia DoT (distinct from Dosis III)
        AppliedStatusDuration = 30f
    };

    #endregion

    #region oGCD Heals - Addersgall

    public static readonly ActionDefinition Druochole = new()
    {
        ActionId = 24296,
        Name = "Druochole",
        MinLevel = 45,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 1f, // Addersgall abilities share short recast
        Range = 30f,
        MpCost = 0, // Restores 7% MP
        HealPotency = 600
    };

    public static readonly ActionDefinition Taurochole = new()
    {
        ActionId = 24303,
        Name = "Taurochole",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 45f,
        Range = 30f,
        MpCost = 0, // Restores 7% MP
        HealPotency = 700,
        AppliedStatusId = 2619, // Taurochole 10% damage reduction
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Ixochole = new()
    {
        ActionId = 24299,
        Name = "Ixochole",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0, // Restores 7% MP
        HealPotency = 400
    };

    public static readonly ActionDefinition Kerachole = new()
    {
        ActionId = 24298,
        Name = "Kerachole",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.HoT | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0, // Restores 7% MP
        HealPotency = 100, // Per tick (5 ticks = 500 total)
        AppliedStatusId = 2618, // 10% damage reduction
        AppliedStatusDuration = 15f
    };

    #endregion

    #region oGCD Heals - Free

    public static readonly ActionDefinition Physis = new()
    {
        ActionId = 24288,
        Name = "Physis",
        MinLevel = 20,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0,
        HealPotency = 130, // Per tick
        AppliedStatusId = 2617, // Physis HoT
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition PhysisII = new()
    {
        ActionId = 24302,
        Name = "Physis II",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.HoT | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0,
        HealPotency = 130, // Per tick (5 ticks = 650 total)
        AppliedStatusId = 2620, // Physis II HoT + 10% healing boost
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Holos = new()
    {
        ActionId = 24310,
        Name = "Holos",
        MinLevel = 76,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0,
        HealPotency = 300,
        ShieldPotency = 300,
        AppliedStatusId = 3003, // 10% damage reduction
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition Pepsis = new()
    {
        ActionId = 24301,
        Name = "Pepsis",
        MinLevel = 58,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0,
        HealPotency = 350 // 350 for E.Diag shields, 100 for E.Prog shields
    };

    public static readonly ActionDefinition Rhizomata = new()
    {
        ActionId = 24309,
        Name = "Rhizomata",
        MinLevel = 74,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None, // Resource generation
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0
    };

    #endregion

    #region Multi-Hit Shields

    public static readonly ActionDefinition Haima = new()
    {
        ActionId = 24305,
        Name = "Haima",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 30f,
        MpCost = 0,
        ShieldPotency = 300, // Per stack (5 stacks + initial)
        AppliedStatusId = 2612, // Haima
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Panhaima = new()
    {
        ActionId = 24311,
        Name = "Panhaima",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 0f,
        Radius = 15f,
        MpCost = 0,
        ShieldPotency = 200, // Per stack (5 stacks + initial)
        AppliedStatusId = 2613, // Panhaima
        AppliedStatusDuration = 15f
    };

    #endregion

    #region Kardia System

    public static readonly ActionDefinition Kardia = new()
    {
        ActionId = 24285,
        Name = "Kardia",
        MinLevel = 4,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 5f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 2605, // Kardion on target
        AppliedStatusDuration = 0f // Permanent until changed
    };

    public static readonly ActionDefinition Soteria = new()
    {
        ActionId = 24294,
        Name = "Soteria",
        MinLevel = 35,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f, // 90s at base, 60s with trait
        MpCost = 0,
        AppliedStatusId = 2610, // Soteria (4 stacks, +70% Kardia each)
        AppliedStatusDuration = 15f
    };

    #endregion

    #region Buffs

    public static readonly ActionDefinition Eukrasia = new()
    {
        ActionId = 24290,
        Name = "Eukrasia",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        MpCost = 0,
        AppliedStatusId = 2606, // Eukrasia active
        AppliedStatusDuration = 30f // Until used
    };

    public static readonly ActionDefinition Krasis = new()
    {
        ActionId = 24317,
        Name = "Krasis",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 2622, // +20% healing received
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition Zoe = new()
    {
        ActionId = 24300,
        Name = "Zoe",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f, // 120s at base, 90s with trait
        MpCost = 0,
        AppliedStatusId = 2611, // Zoe
        AppliedStatusDuration = 30f // Until next GCD heal
    };

    public static readonly ActionDefinition Philosophia = new()
    {
        ActionId = 37035,
        Name = "Philosophia",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 0f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = 3898, // Philosophia
        AppliedStatusDuration = 20f
    };

    #endregion

    #region oGCD Damage

    public static readonly ActionDefinition Psyche = new()
    {
        ActionId = 37033,
        Name = "Psyche",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy, // Target-centered AoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    #endregion

    #region Movement

    public static readonly ActionDefinition Icarus = new()
    {
        ActionId = 24295,
        Name = "Icarus",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 45f,
        Range = 25f,
        MpCost = 0
    };

    #endregion

    #region Lookup Helpers

    // Each list below is highest level first.
    public static readonly ActionDefinition[] DamageGcds =
    {
        DosisIII, DosisII, Dosis
    };

    public static readonly ActionDefinition[] DotGcds =
    {
        EukrasianDosisIII, EukrasianDosisII, EukrasianDosis
    };

    public static readonly ActionDefinition[] SingleHealGcds =
    {
        EukrasianDiagnosis, Diagnosis
    };

    public static readonly ActionDefinition[] AoEHealGcds =
    {
        EukrasianPrognosisII, EukrasianPrognosis, Prognosis
    };

    public static readonly ActionDefinition[] AoEDamageGcds =
    {
        DyskrasiaII, Dyskrasia
    };

    public static readonly ActionDefinition[] PhlegmaGcds =
    {
        PhlegmaIII, PhlegmaII, Phlegma
    };

    public static readonly ActionDefinition[] ToxikonGcds =
    {
        ToxikonII, Toxikon
    };

    public static ActionDefinition GetDamageGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, DamageGcds, Dosis);

    public static ActionDefinition GetDotForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, DotGcds, EukrasianDosis);

    public static uint GetDotStatusId(byte level)
    {
        if (level >= EukrasianDosisIII.MinLevel)
            return EukrasianDosisIII.AppliedStatusId ?? 2616;
        if (level >= EukrasianDosisII.MinLevel)
            return EukrasianDosisII.AppliedStatusId ?? 2615;
        return EukrasianDosis.AppliedStatusId ?? 2614;
    }

    public static ActionDefinition GetSingleHealGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, SingleHealGcds, Diagnosis);

    public static ActionDefinition GetAoEHealGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, AoEHealGcds, Prognosis);

    public static ActionDefinition? GetAoEDamageGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailableOrNull(level, actionService, AoEDamageGcds);

    public static ActionDefinition? GetPhlegmaForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailableOrNull(level, actionService, PhlegmaGcds);

    public static ActionDefinition? GetToxikonForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailableOrNull(level, actionService, ToxikonGcds);

    #endregion

    #region Status IDs

    /// <summary>Kardion, on the healed ally.</summary>
    public const ushort KardionStatusId = 2605;

    /// <summary>Kardia, on the Sage.</summary>
    public const ushort KardiaStatusId = 2604;

    public const ushort EukrasiaStatusId = 2606;

    public const ushort EukrasianDiagnosisStatusId = 2607;

    public const ushort EukrasianPrognosisStatusId = 2609;

    public const ushort SoteriaStatusId = 2610;

    public const ushort ZoeStatusId = 2611;

    public const ushort PanhaimaStatusId = 2613;

    public const ushort EukrasianDosisStatusId = 2614;

    public const ushort EukrasianDosisIIStatusId = 2615;

    public const ushort EukrasianDosisIIIStatusId = 2616;

    /// <summary>Kerachole and Taurochole mitigation.</summary>
    public const ushort KeracholeStatusId = 2618;

    public const ushort PhysisIIStatusId = 2620;

    public const ushort HaimaStatusId = 2612;

    public const ushort KrasisStatusId = 2622;

    public const ushort HolosStatusId = 3003;

    public const ushort PhilosophiaStatusId = 3898;

    /// <summary>Addersting; its stacks are the Toxikon charges.</summary>
    public const ushort AdderstingStatusId = 2626;

    #endregion
}
