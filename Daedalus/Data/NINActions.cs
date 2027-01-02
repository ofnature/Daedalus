using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class NINActions
{
    #region Combo GCDs

    public static readonly ActionDefinition SpinningEdge = new()
    {
        ActionId = 2240,
        Name = "Spinning Edge",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition GustSlash = new()
    {
        ActionId = 2242,
        Name = "Gust Slash",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition ThrowingDagger = new()
    {
        ActionId = 2247,
        Name = "Throwing Dagger",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 120
    };

    public static readonly ActionDefinition AeolianEdge = new()
    {
        ActionId = 2255,
        Name = "Aeolian Edge",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition ArmorCrush = new()
    {
        ActionId = 3563,
        Name = "Armor Crush",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 480
    };

    #endregion

    #region AoE Combo GCDs

    public static readonly ActionDefinition DeathBlossom = new()
    {
        ActionId = 2254,
        Name = "Death Blossom",
        MinLevel = 38,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition HakkeMujinsatsu = new()
    {
        ActionId = 16488,
        Name = "Hakke Mujinsatsu",
        MinLevel = 52,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140
    };

    #endregion

    #region Mudras

    public static readonly ActionDefinition Ten = new()
    {
        ActionId = 2259,
        Name = "Ten",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 20f,
        MpCost = 0
    };

    public static readonly ActionDefinition Chi = new()
    {
        ActionId = 2261,
        Name = "Chi",
        MinLevel = 35,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 0.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition Jin = new()
    {
        ActionId = 2263,
        Name = "Jin",
        MinLevel = 45,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 0.5f,
        MpCost = 0
    };

    #endregion

    #region Ninjutsu

    public static readonly ActionDefinition Ninjutsu = new()
    {
        ActionId = 2260,
        Name = "Ninjutsu",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 0 // Varies based on combination
    };

    public static readonly ActionDefinition FumaShuriken = new()
    {
        ActionId = 2265,
        Name = "Fuma Shuriken",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition Raiton = new()
    {
        ActionId = 2267,
        Name = "Raiton",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 740
    };

    public static readonly ActionDefinition Katon = new()
    {
        ActionId = 2266,
        Name = "Katon",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 20f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 350
    };

    public static readonly ActionDefinition Hyoton = new()
    {
        ActionId = 2268,
        Name = "Hyoton",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 350
    };

    public static readonly ActionDefinition Huton = new()
    {
        ActionId = 2269,
        Name = "Huton",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1.5f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ShadowWalker,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition Doton = new()
    {
        ActionId = 2270,
        Name = "Doton",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 1.5f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 80 // Per tick
    };

    public static readonly ActionDefinition Suiton = new()
    {
        ActionId = 2271,
        Name = "Suiton",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 580,
        AppliedStatusId = StatusIds.ShadowWalker,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition GokaMekkyaku = new()
    {
        ActionId = 16491,
        Name = "Goka Mekkyaku",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 20f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    public static readonly ActionDefinition HyoshoRanryu = new()
    {
        ActionId = 16492,
        Name = "Hyosho Ranryu",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1300
    };

    public static readonly ActionDefinition RabbitMedium = new()
    {
        ActionId = 2272,
        Name = "Rabbit Medium",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 0
    };

    #endregion

    #region Ninki Spenders (oGCD)

    public static readonly ActionDefinition Bhavacakra = new()
    {
        ActionId = 7402,
        Name = "Bhavacakra",
        MinLevel = 68,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 380
    };

    public static readonly ActionDefinition HellfrogMedium = new()
    {
        ActionId = 7401,
        Name = "Hellfrog Medium",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 160
    };

    public static readonly ActionDefinition ZeshoMeppo = new()
    {
        ActionId = 36960,
        Name = "Zesho Meppo",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition DeathfrogMedium = new()
    {
        ActionId = 36959,
        Name = "Deathfrog Medium",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 300
    };

    #endregion

    #region Damage oGCDs

    public static readonly ActionDefinition Assassinate = new()
    {
        ActionId = 2246,
        Name = "Assassinate",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 200
    };

    public static readonly ActionDefinition DreamWithinADream = new()
    {
        ActionId = 3566,
        Name = "Dream Within a Dream",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 150 // per hit, 3 hits
    };

    public static ActionDefinition GetDreamAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, DreamWithinADream, Assassinate);

    #endregion

    #region Buff Actions (oGCD)

    public static readonly ActionDefinition Mug = new()
    {
        ActionId = 2248,
        Name = "Mug",
        MinLevel = 15,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition Dokumori = new()
    {
        ActionId = 36957,
        Name = "Dokumori",
        MinLevel = 66,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300,
        AppliedStatusId = StatusIds.Dokumori,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition KunaisBane = new()
    {
        ActionId = 36958,
        Name = "Kunai's Bane",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 600,
        AppliedStatusId = StatusIds.KunaisBane,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TrickAttack = new()
    {
        ActionId = 2258,
        Name = "Trick Attack",
        MinLevel = 18,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400,
        AppliedStatusId = StatusIds.VulnerabilityUp,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Kassatsu = new()
    {
        ActionId = 2264,
        Name = "Kassatsu",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Kassatsu,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TenChiJin = new()
    {
        ActionId = 7403,
        Name = "Ten Chi Jin",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.TenChiJin,
        AppliedStatusDuration = 6f
    };

    public static readonly ActionDefinition Bunshin = new()
    {
        ActionId = 16493,
        Name = "Bunshin",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Bunshin,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition PhantomKamaitachi = new()
    {
        ActionId = 25774,
        Name = "Phantom Kamaitachi",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    public static readonly ActionDefinition Meisui = new()
    {
        ActionId = 16489,
        Name = "Meisui",
        MinLevel = 72,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Meisui,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region Dawntrail Actions

    public static readonly ActionDefinition ForkedRaiju = new()
    {
        ActionId = 25777,
        Name = "Forked Raiju",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition FleetingRaiju = new()
    {
        ActionId = 25778,
        Name = "Fleeting Raiju",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition TenriJindo = new()
    {
        ActionId = 36961,
        Name = "Tenri Jindo",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 20f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 1100
    };

    #endregion

    #region Utility Actions (oGCD)

    public static readonly ActionDefinition Shukuchi = new()
    {
        ActionId = 2262,
        Name = "Shukuchi",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 60f, // 2 charges
        Range = 20f,
        MpCost = 0
    };

    public static readonly ActionDefinition ShadeShift = new()
    {
        ActionId = 2241,
        Name = "Shade Shift",
        MinLevel = 2,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ShadeShift,
        AppliedStatusDuration = 20f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        // Pre-Dawntrail Suiton buff, replaced by ShadowWalker.
        public const uint Suiton = 507;
        // Granted by Suiton and Huton; enables Kunai's Bane.
        public const uint ShadowWalker = 3848;
        public const uint Huton = 500; // pre-Dawntrail haste buff
        public const uint Doton = 501;

        public const uint Kassatsu = 497;
        public const uint TenChiJin = 1186;
        public const uint Bunshin = 1954;
        public const uint PhantomKamaitachiReady = 2723;
        public const uint RaijuReady = 2690;
        public const uint Meisui = 2689;

        public const uint VulnerabilityUp = 638; // Trick Attack vulnerability
        public const uint KunaisBane = 3906;
        public const uint Dokumori = 3849;

        // Kazematoi stacks live only on the job gauge (NINGauge.Kazematoi), there is no status.
        public const uint TenriJindoReady = 3851;

        public const uint ShadeShift = 488;

        public const uint TrueNorth = 1250;
        public const uint Bloodbath = 84;
        public const uint ArmsLength = 1209;
        public const uint Feint = 1195;

        public const uint Mudra = 496;
    }

    /// <summary>Action ids the mudra slots change to during Ten Chi Jin.</summary>
    public static class TenChiJinAdjusted
    {
        public const uint FumaShurikenSt = 18873;
        public const uint FumaShurikenAoE = 18875;
        public const uint Katon = 18876;
        public const uint Raiton = 18877;
        public const uint Doton = 18880;
        public const uint Suiton = 18881;
    }

    #endregion

    #region Mudra Enums

    public enum MudraType : byte
    {
        None = 0,
        Ten = 1,
        Chi = 2,
        Jin = 3
    }

    public enum NinjutsuType
    {
        None,
        FumaShuriken,
        Raiton,
        Katon,
        Hyoton,
        Huton,
        Doton,
        Suiton,
        GokaMekkyaku,
        HyoshoRanryu,
        RabbitMedium
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetNinkiSpender(byte level, bool hasMeisui, IActionService? actionService = null)
    {
        if (hasMeisui && ActionAvailability.MeetsLevelAndLearned(level, actionService, ZeshoMeppo))
            return ZeshoMeppo;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Bhavacakra))
            return Bhavacakra;
        return HellfrogMedium;
    }

    public static ActionDefinition GetAoeNinkiSpender(byte level, bool hasMeisui, IActionService? actionService = null)
    {
        if (hasMeisui && ActionAvailability.MeetsLevelAndLearned(level, actionService, DeathfrogMedium))
            return DeathfrogMedium;
        return HellfrogMedium;
    }

    public static ActionDefinition GetMugAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Dokumori, Mug);

    public static ActionDefinition GetMudraAction(MudraType type)
    {
        return type switch
        {
            MudraType.Ten => Ten,
            MudraType.Chi => Chi,
            MudraType.Jin => Jin,
            _ => Ten
        };
    }

    public static NinjutsuType GetNinjutsuResult(MudraType first, MudraType second = MudraType.None, MudraType third = MudraType.None)
    {
        if (second == MudraType.None)
            return NinjutsuType.FumaShuriken;

        if (third == MudraType.None)
        {
            return (first, second) switch
            {
                (MudraType.Ten, MudraType.Chi) => NinjutsuType.Raiton,
                (MudraType.Chi, MudraType.Ten) => NinjutsuType.Katon,
                (MudraType.Ten, MudraType.Jin) => NinjutsuType.Hyoton,
                (MudraType.Jin, MudraType.Ten) => NinjutsuType.Hyoton,
                (MudraType.Chi, MudraType.Jin) => NinjutsuType.Raiton,
                (MudraType.Jin, MudraType.Chi) => NinjutsuType.Katon,
                _ => NinjutsuType.RabbitMedium
            };
        }

        return (first, second, third) switch
        {
            (MudraType.Jin, MudraType.Chi, MudraType.Ten) => NinjutsuType.Huton,
            (MudraType.Ten, MudraType.Jin, MudraType.Chi) => NinjutsuType.Doton,
            (MudraType.Ten, MudraType.Chi, MudraType.Jin) => NinjutsuType.Suiton,
            (MudraType.Chi, MudraType.Jin, MudraType.Ten) => NinjutsuType.Huton,
            (MudraType.Jin, MudraType.Ten, MudraType.Chi) => NinjutsuType.Doton,
            (MudraType.Chi, MudraType.Ten, MudraType.Jin) => NinjutsuType.Suiton,
            _ => NinjutsuType.RabbitMedium
        };
    }

    public static (MudraType, MudraType, MudraType) GetMudraSequence(NinjutsuType ninjutsu)
    {
        return ninjutsu switch
        {
            NinjutsuType.FumaShuriken => (MudraType.Ten, MudraType.None, MudraType.None),
            NinjutsuType.Raiton => (MudraType.Ten, MudraType.Chi, MudraType.None),
            NinjutsuType.Katon => (MudraType.Chi, MudraType.Ten, MudraType.None),
            NinjutsuType.Hyoton => (MudraType.Ten, MudraType.Jin, MudraType.None),
            NinjutsuType.Huton => (MudraType.Jin, MudraType.Chi, MudraType.Ten),
            NinjutsuType.Doton => (MudraType.Ten, MudraType.Jin, MudraType.Chi),
            NinjutsuType.Suiton => (MudraType.Ten, MudraType.Chi, MudraType.Jin),
            NinjutsuType.GokaMekkyaku => (MudraType.Chi, MudraType.Ten, MudraType.None),
            NinjutsuType.HyoshoRanryu => (MudraType.Ten, MudraType.Jin, MudraType.None),
            _ => (MudraType.None, MudraType.None, MudraType.None)
        };
    }

    #endregion
}
