using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class SMNActions
{
    #region Basic GCDs

    public static readonly ActionDefinition Ruin = new()
    {
        ActionId = 163,
        Name = "Ruin",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 240
    };

    /// <summary>1.5s cast, so it is not a movement filler.</summary>
    public static readonly ActionDefinition Ruin2 = new()
    {
        ActionId = 172,
        Name = "Ruin II",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 270
    };

    public static readonly ActionDefinition Ruin3 = new()
    {
        ActionId = 3579,
        Name = "Ruin III",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 360
    };

    public static readonly ActionDefinition Ruin4 = new()
    {
        ActionId = 7426,
        Name = "Ruin IV",
        MinLevel = 62,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 490
    };

    public static readonly ActionDefinition Outburst = new()
    {
        ActionId = 16511,
        Name = "Outburst",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 100
    };

    public static readonly ActionDefinition TriDisaster = new()
    {
        ActionId = 25826,
        Name = "Tri-disaster",
        MinLevel = 74,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 120
    };

    #endregion

    #region Demi-Summon GCDs

    public static readonly ActionDefinition AstralImpulse = new()
    {
        ActionId = 25820,
        Name = "Astral Impulse",
        MinLevel = 58,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition AstralFlare = new()
    {
        ActionId = 25821,
        Name = "Astral Flare",
        MinLevel = 58,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 180
    };

    public static readonly ActionDefinition FountainOfFire = new()
    {
        ActionId = 16514,
        Name = "Fountain of Fire",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 580
    };

    public static readonly ActionDefinition BrandOfPurgatory = new()
    {
        ActionId = 16515,
        Name = "Brand of Purgatory",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 240
    };

    public static readonly ActionDefinition UmbralImpulse = new()
    {
        ActionId = 36994,
        Name = "Umbral Impulse",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 600
    };

    public static readonly ActionDefinition UmbralFlare = new()
    {
        ActionId = 36995,
        Name = "Umbral Flare",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 280
    };

    #endregion

    #region Gemshine (Primal Attunement GCDs)

    public static readonly ActionDefinition RubyRite = new()
    {
        ActionId = 25823,
        Name = "Ruby Rite",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.8f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 540
    };

    public static readonly ActionDefinition RubyCatastrophe = new()
    {
        ActionId = 25832,
        Name = "Ruby Catastrophe",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.8f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 210
    };

    public static readonly ActionDefinition TopazRite = new()
    {
        ActionId = 25824,
        Name = "Topaz Rite",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 340
    };

    public static readonly ActionDefinition TopazCatastrophe = new()
    {
        ActionId = 25833,
        Name = "Topaz Catastrophe",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition EmeraldRite = new()
    {
        ActionId = 25825,
        Name = "Emerald Rite",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 240
    };

    public static readonly ActionDefinition EmeraldCatastrophe = new()
    {
        ActionId = 25834,
        Name = "Emerald Catastrophe",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100
    };

    #endregion

    #region Primal Favor GCDs

    public static readonly ActionDefinition CrimsonCyclone = new()
    {
        ActionId = 25835,
        Name = "Crimson Cyclone",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 490
    };

    public static readonly ActionDefinition CrimsonStrike = new()
    {
        ActionId = 25885,
        Name = "Crimson Strike",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 490
    };

    public static readonly ActionDefinition Slipstream = new()
    {
        ActionId = 25837,
        Name = "Slipstream",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 490
    };

    #endregion

    #region Summon oGCDs

    public static readonly ActionDefinition SummonCarbuncle = new()
    {
        ActionId = 25798,
        Name = "Summon Carbuncle",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition Aethercharge = new()
    {
        ActionId = 25800,
        Name = "Aethercharge",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonBahamut = new()
    {
        ActionId = 7427,
        Name = "Summon Bahamut",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f, // 60s total cycle time
        MpCost = 0
    };

    public static readonly ActionDefinition SummonPhoenix = new()
    {
        ActionId = 25831,
        Name = "Summon Phoenix",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonSolarBahamut = new()
    {
        ActionId = 36992,
        Name = "Summon Solar Bahamut",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonIfrit = new()
    {
        // Base id; it becomes the II action at Lv.90 via GetAdjustedActionId.
        ActionId = 25805,
        Name = "Summon Ifrit",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonIfrit2 = new()
    {
        ActionId = 25838, // the II action's own id
        Name = "Summon Ifrit II",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonTitan = new()
    {
        // Base id; it becomes the II action at Lv.90 via GetAdjustedActionId.
        ActionId = 25806,
        Name = "Summon Titan",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonTitan2 = new()
    {
        ActionId = 25839, // the II action's own id
        Name = "Summon Titan II",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonGaruda = new()
    {
        // Base id; it becomes the II action at Lv.90 via GetAdjustedActionId.
        ActionId = 25807,
        Name = "Summon Garuda",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition SummonGaruda2 = new()
    {
        ActionId = 25840, // the II action's own id
        Name = "Summon Garuda II",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    #endregion

    #region Aetherflow oGCDs

    public static readonly ActionDefinition EnergyDrain = new()
    {
        ActionId = 16508,
        Name = "Energy Drain",
        MinLevel = 10,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition EnergySiphon = new()
    {
        ActionId = 16510,
        Name = "Energy Siphon",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 40
    };

    public static readonly ActionDefinition Necrotize = new()
    {
        ActionId = 36990,
        Name = "Necrotize",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 440
    };

    public static readonly ActionDefinition Fester = new()
    {
        ActionId = 181,
        Name = "Fester",
        MinLevel = 10,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 340
    };

    public static readonly ActionDefinition Painflare = new()
    {
        ActionId = 3578,
        Name = "Painflare",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region Buff oGCDs

    public static readonly ActionDefinition SearingLight = new()
    {
        ActionId = 25801,
        Name = "Searing Light",
        MinLevel = 66,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.SearingLight,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition SearingFlash = new()
    {
        ActionId = 36991,
        Name = "Searing Flash",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    public static readonly ActionDefinition RadiantAegis = new()
    {
        ActionId = 25799,
        Name = "Radiant Aegis",
        MinLevel = 2,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = StatusIds.RadiantAegis,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region Demi Enkindle oGCDs

    public static readonly ActionDefinition EnkindleBahamut = new()
    {
        ActionId = 7429,
        Name = "Enkindle Bahamut",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 900 // Variable based on party size
    };

    public static readonly ActionDefinition EnkindlePhoenix = new()
    {
        ActionId = 16516,
        Name = "Enkindle Phoenix",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 900 // Variable based on party size
    };

    public static readonly ActionDefinition EnkindleSolarBahamut = new()
    {
        ActionId = 36998,
        Name = "Enkindle Solar Bahamut",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1000
    };

    #endregion

    #region Astral Flow oGCDs

    /// <summary>
    /// Its slot turns into Deathflare, Rekindle, Sunflare or a primal favor action; probed for the
    /// demi phase and Mountain Buster.
    /// </summary>
    public static readonly ActionDefinition AstralFlow = new()
    {
        ActionId = 25822,
        Name = "Astral Flow",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition Deathflare = new()
    {
        ActionId = 3582,
        Name = "Deathflare",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition Rekindle = new()
    {
        ActionId = 25830,
        Name = "Rekindle",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 30f,
        MpCost = 0,
        HealPotency = 400
    };

    public static readonly ActionDefinition Sunflare = new()
    {
        ActionId = 36996,
        Name = "Sunflare",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition LuxSolaris = new()
    {
        ActionId = 36997,
        Name = "Lux Solaris",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 60f,
        Radius = 15f,
        MpCost = 0,
        HealPotency = 500
    };

    public static readonly ActionDefinition MountainBuster = new()
    {
        ActionId = 25836,
        Name = "Mountain Buster",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 160
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint Swiftcast = 167;
        public const uint LucidDreaming = 1204;
        public const uint Surecast = 160;
        public const uint FurtherRuin = 2701;
        public const uint SearingLight = 2703;
        public const uint RubysGlimmer = 3873;      // enables Searing Flash
        public const uint RadiantAegis = 2702;

        public const uint IfritsFavor = 2724;
        public const uint GarudasFavor = 2725;
        public const uint TitansFavor = 2853;
        public const uint CrimsonStrikeReady = 4403; // granted by Crimson Cyclone

        public const uint EverlastingFlight = 16517; // Phoenix regen buff on party

        public const uint Addle = 1203;

        public const uint Bio = 179;
        public const uint Bio2 = 189;
        public const uint Miasma = 180;
        public const uint Miasma3 = 1215;
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetRuinSpell(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Ruin3, Ruin);

    public static ActionDefinition GetAoeSpell(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, [TriDisaster, Outburst], Ruin);

    public static ActionDefinition GetAetherflowSpenderST(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Necrotize, Fester);

    public static ActionDefinition GetAetherflowSpenderAoe(byte level, IActionService? actionService = null)
    {
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Painflare))
            return Painflare;
        return GetAetherflowSpenderST(level, actionService);
    }

    public static ActionDefinition GetEnergyDrain(byte level, bool useAoe, IActionService? actionService = null)
    {
        if (useAoe && ActionAvailability.MeetsLevelAndLearned(level, actionService, EnergySiphon))
            return EnergySiphon;
        return EnergyDrain;
    }

    /// <param name="attunement">1 Ifrit, 2 Titan, 3 Garuda.</param>
    public static ActionDefinition? GetGemshinAction(int attunement, bool useAoe)
    {
        return attunement switch
        {
            1 => useAoe ? RubyCatastrophe : RubyRite,
            2 => useAoe ? TopazCatastrophe : TopazRite,
            3 => useAoe ? EmeraldCatastrophe : EmeraldRite,
            _ => null
        };
    }

    public static ActionDefinition GetDemiSummonGcd(bool isBahamut, bool isPhoenix, bool isSolarBahamut, bool useAoe)
    {
        if (isSolarBahamut)
            return useAoe ? UmbralFlare : UmbralImpulse;
        if (isBahamut)
            return useAoe ? AstralFlare : AstralImpulse;
        if (isPhoenix)
            return useAoe ? BrandOfPurgatory : FountainOfFire;
        return useAoe ? BrandOfPurgatory : FountainOfFire;
    }

    public static uint GetAdjustedAstralFlowId(IActionService actionService)
        => actionService.GetAdjustedActionId(AstralFlow.ActionId);

    public static bool IsBahamutPhase(IActionService actionService)
        => GetAdjustedAstralFlowId(actionService) == Deathflare.ActionId;

    public static bool IsPhoenixPhase(IActionService actionService)
        => GetAdjustedAstralFlowId(actionService) == Rekindle.ActionId;

    public static bool IsSolarBahamutPhase(IActionService actionService)
        => GetAdjustedAstralFlowId(actionService) == Sunflare.ActionId;

    public static bool IsMountainBusterReady(IActionService actionService)
        => GetAdjustedAstralFlowId(actionService) == MountainBuster.ActionId;

    public static void ResolveDemiPhase(
        IActionService actionService,
        out bool isBahamut,
        out bool isPhoenix,
        out bool isSolarBahamut)
    {
        var adjusted = GetAdjustedAstralFlowId(actionService);
        isBahamut = adjusted == Deathflare.ActionId;
        isPhoenix = adjusted == Rekindle.ActionId;
        isSolarBahamut = adjusted == Sunflare.ActionId;
    }

    public static ActionDefinition? GetEnkindleAction(bool isBahamut, bool isPhoenix, bool isSolarBahamut)
    {
        if (isSolarBahamut)
            return EnkindleSolarBahamut;
        if (isBahamut)
            return EnkindleBahamut;
        if (isPhoenix)
            return EnkindlePhoenix;
        return null;
    }

    public static ActionDefinition? GetAstralFlowAction(bool isBahamut, bool isPhoenix, bool isSolarBahamut)
    {
        if (isSolarBahamut)
            return Sunflare;
        if (isBahamut)
            return Deathflare;
        if (isPhoenix)
            return Rekindle;
        return null;
    }

    #endregion
}
