using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class WARActions
{
    #region Combo Actions (GCD)

    public static readonly ActionDefinition HeavySwing = new()
    {
        ActionId = 31,
        Name = "Heavy Swing",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 200
    };

    public static readonly ActionDefinition Maim = new()
    {
        ActionId = 37,
        Name = "Maim",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition StormsPath = new()
    {
        ActionId = 42,
        Name = "Storm's Path",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 160,
        HealPotency = 250
    };

    public static readonly ActionDefinition StormsEye = new()
    {
        ActionId = 45,
        Name = "Storm's Eye",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 160,
        AppliedStatusId = StatusIds.SurgingTempest,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region AoE Combo Actions (GCD)

    public static readonly ActionDefinition Overpower = new()
    {
        ActionId = 41,
        Name = "Overpower",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Cone,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 110
    };

    public static readonly ActionDefinition MythrilTempest = new()
    {
        ActionId = 16462,
        Name = "Mythril Tempest",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.SurgingTempest,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region Beast Gauge Spenders (GCD)

    public static readonly ActionDefinition InnerBeast = new()
    {
        ActionId = 49,
        Name = "Inner Beast",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 330,
        HealPotency = 100
    };

    public static readonly ActionDefinition FellCleave = new()
    {
        ActionId = 3549,
        Name = "Fell Cleave",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 580
    };

    public static readonly ActionDefinition InnerChaos = new()
    {
        ActionId = 16465,
        Name = "Inner Chaos",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 660
    };

    public static readonly ActionDefinition SteelCyclone = new()
    {
        ActionId = 51,
        Name = "Steel Cyclone",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 160,
        HealPotency = 50
    };

    public static readonly ActionDefinition Decimate = new()
    {
        ActionId = 3550,
        Name = "Decimate",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 180
    };

    public static readonly ActionDefinition ChaoticCyclone = new()
    {
        ActionId = 16463,
        Name = "Chaotic Cyclone",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition PrimalRend = new()
    {
        ActionId = 25753,
        Name = "Primal Rend",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition PrimalRuination = new()
    {
        ActionId = 36925,
        Name = "Primal Ruination",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 780
    };

    public static readonly ActionDefinition PrimalWrath = new()
    {
        ActionId = 36924,
        Name = "Primal Wrath",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 700
    };

    #endregion

    #region Ranged Attack

    public static readonly ActionDefinition Tomahawk = new()
    {
        ActionId = 46,
        Name = "Tomahawk",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region oGCD Damage

    public static readonly ActionDefinition Upheaval = new()
    {
        ActionId = 7387,
        Name = "Upheaval",
        MinLevel = 64,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition Orogeny = new()
    {
        ActionId = 25752,
        Name = "Orogeny",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition Onslaught = new()
    {
        ActionId = 7386,
        Name = "Onslaught",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 30f, // Per charge
        Range = 20f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region Buff Actions (oGCD)

    public static readonly ActionDefinition Berserk = new()
    {
        ActionId = 38,
        Name = "Berserk",
        MinLevel = 6,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Berserk,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition InnerRelease = new()
    {
        ActionId = 7389,
        Name = "Inner Release",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = StatusIds.InnerRelease,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Infuriate = new()
    {
        ActionId = 52,
        Name = "Infuriate",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f, // Per charge
        MpCost = 0,
        AppliedStatusId = StatusIds.NascentChaos,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition Defiance = new()
    {
        ActionId = 48,
        Name = "Defiance",
        MinLevel = 10,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Defiance
    };

    #endregion

    #region Defensive Actions (oGCD)

    public static readonly ActionDefinition Holmgang = new()
    {
        ActionId = 43,
        Name = "Holmgang",
        MinLevel = 42,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 240f,
        Range = 6f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Holmgang,
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition Vengeance = new()
    {
        ActionId = 44,
        Name = "Vengeance",
        MinLevel = 38,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Vengeance,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Damnation = new()
    {
        ActionId = 36923,
        Name = "Damnation",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Damnation,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition RawIntuition = new()
    {
        ActionId = 3551,
        Name = "Raw Intuition",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 25f,
        MpCost = 0,
        AppliedStatusId = StatusIds.RawIntuition,
        AppliedStatusDuration = 6f
    };

    public static readonly ActionDefinition Bloodwhetting = new()
    {
        ActionId = 25751,
        Name = "Bloodwhetting",
        MinLevel = 82,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Shield | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 25f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Bloodwhetting,
        AppliedStatusDuration = 8f
    };

    public static readonly ActionDefinition ThrillOfBattle = new()
    {
        ActionId = 40,
        Name = "Thrill of Battle",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ThrillOfBattle,
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition Equilibrium = new()
    {
        ActionId = 3552,
        Name = "Equilibrium",
        MinLevel = 58,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        HealPotency = 1200,
        AppliedStatusId = StatusIds.EquilibriumHoT,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition ShakeItOff = new()
    {
        ActionId = 7388,
        Name = "Shake It Off",
        MinLevel = 68,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Shield | ActionEffectType.Cleanse,
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0,
        Radius = 30f,
        AppliedStatusId = StatusIds.ShakeItOff,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition NascentFlash = new()
    {
        ActionId = 16464,
        Name = "Nascent Flash",
        MinLevel = 76,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 25f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.NascentFlash,
        AppliedStatusDuration = 8f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint Defiance = 91;

        public const uint SurgingTempest = 2677;
        public const uint Berserk = 86;
        public const uint InnerRelease = 1177;
        public const uint NascentChaos = 1897;
        public const uint PrimalRendReady = 2624;
        public const uint PrimalRuinationReady = 3834;
        public const uint InnerStrength = 2663; // Inner Release enhanced state
        public const uint BurgeoningFury = 3833; // Fell Cleave stack accumulator (3 stacks → Wrathful)
        public const uint Wrathful = 3901; // Enables Primal Wrath at Lv.96+

        public const uint Holmgang = 409;
        public const uint Vengeance = 89;
        public const uint Damnation = 3832;
        public const uint RawIntuition = 735;
        public const uint Bloodwhetting = 2678;
        public const uint StemTheFlow = 2679; // From Bloodwhetting
        public const uint StemTheTide = 2680; // From Bloodwhetting
        public const uint ThrillOfBattle = 87;
        public const uint EquilibriumHoT = 2681;
        public const uint ShakeItOff = 1457;
        public const uint NascentFlash = 1857;
        public const uint NascentGlint = 1858; // Self buff from Nascent Flash

        public const uint Rampart = 1191;
        public const uint Reprisal = 1193;
        public const uint ArmsLength = 1209;
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetFellCleaveAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, FellCleave, InnerBeast);

    public static ActionDefinition GetDecimateAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Decimate, SteelCyclone);

    public static ActionDefinition GetDamageBuffAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, InnerRelease, Berserk);

    public static ActionDefinition GetVengeanceAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Damnation, Vengeance);

    public static ActionDefinition GetBloodwhettingAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Bloodwhetting, RawIntuition);

    public static bool IsInnerChaosReady(IActionService actionService)
        => actionService.GetAdjustedActionId(FellCleave.ActionId) == InnerChaos.ActionId;

    public static bool IsChaoticCycloneReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Decimate.ActionId) == ChaoticCyclone.ActionId;

    public static bool IsPrimalWrathReady(IActionService actionService)
        => actionService.GetAdjustedActionId(InnerRelease.ActionId) == PrimalWrath.ActionId;

    public static bool IsPrimalRuinationReady(IActionService actionService)
        => actionService.GetAdjustedActionId(PrimalRend.ActionId) == PrimalRuination.ActionId;

    public static ActionDefinition GetComboFinisher(byte level, bool needsSurgingTempest, IActionService? actionService = null)
    {
        if (needsSurgingTempest && ActionAvailability.MeetsLevelAndLearned(level, actionService, StormsEye))
            return StormsEye;

        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, StormsPath))
            return StormsPath;

        return Maim;
    }

    #endregion
}
