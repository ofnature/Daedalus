using Daedalus.Models.Action;

namespace Daedalus.Data;

public static class VPRActions
{
    #region Dual Wield Combo GCDs

    public static readonly ActionDefinition SteelFangs = new()
    {
        ActionId = 34606,
        Name = "Steel Fangs",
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

    public static readonly ActionDefinition ReavingFangs = new()
    {
        ActionId = 34607,
        Name = "Reaving Fangs",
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

    public static readonly ActionDefinition HuntersSting = new()
    {
        ActionId = 34608,
        Name = "Hunter's Sting",
        MinLevel = 5,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition SwiftskinsString = new()
    {
        ActionId = 34609,
        Name = "Swiftskin's Sting",
        MinLevel = 5,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition FlankstingStrike = new()
    {
        ActionId = 34610,
        Name = "Flanksting Strike",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition FlanksbaneFang = new()
    {
        ActionId = 34611,
        Name = "Flanksbane Fang",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition HindstingStrike = new()
    {
        ActionId = 34612,
        Name = "Hindsting Strike",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition HindsbaneFang = new()
    {
        ActionId = 34613,
        Name = "Hindsbane Fang",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    #endregion

    #region AoE Dual Wield Combo

    public static readonly ActionDefinition SteelMaw = new()
    {
        ActionId = 34614,
        Name = "Steel Maw",
        MinLevel = 12,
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

    public static readonly ActionDefinition ReavingMaw = new()
    {
        ActionId = 34615,
        Name = "Reaving Maw",
        MinLevel = 12,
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

    public static readonly ActionDefinition HuntersBite = new()
    {
        ActionId = 34616,
        Name = "Hunter's Bite",
        MinLevel = 20,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 120
    };

    public static readonly ActionDefinition SwiftskinsBite = new()
    {
        ActionId = 34617,
        Name = "Swiftskin's Bite",
        MinLevel = 20,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 120
    };

    public static readonly ActionDefinition JaggedMaw = new()
    {
        ActionId = 34618,
        Name = "Jagged Maw",
        MinLevel = 20,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140
    };

    public static readonly ActionDefinition BloodiedMaw = new()
    {
        ActionId = 34619,
        Name = "Bloodied Maw",
        MinLevel = 20,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140
    };

    #endregion

    #region Twinblade Combo GCDs (3s GCD)

    public static readonly ActionDefinition Vicewinder = new()
    {
        ActionId = 34620,
        Name = "Vicewinder",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 40f, // Charge-based
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition HuntersCoil = new()
    {
        ActionId = 34621,
        Name = "Hunter's Coil",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 3f, // Twinblade GCD
        Range = 3f,
        MpCost = 0,
        DamagePotency = 550
    };

    public static readonly ActionDefinition SwiftskinsCoil = new()
    {
        ActionId = 34622,
        Name = "Swiftskin's Coil",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 3f, // Twinblade GCD
        Range = 3f,
        MpCost = 0,
        DamagePotency = 550
    };

    public static readonly ActionDefinition Vicepit = new()
    {
        ActionId = 34623,
        Name = "Vicepit",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 200
    };

    public static readonly ActionDefinition HuntersDen = new()
    {
        ActionId = 34624,
        Name = "Hunter's Den",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 3f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 220
    };

    public static readonly ActionDefinition SwiftskinsDen = new()
    {
        ActionId = 34625,
        Name = "Swiftskin's Den",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 3f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 220
    };

    #endregion

    #region Twinblade Follow-up oGCDs

    public static readonly ActionDefinition Twinfang = new()
    {
        ActionId = 35921,
        Name = "Twinfang",
        MinLevel = 75,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition Twinblood = new()
    {
        ActionId = 35922,
        Name = "Twinblood",
        MinLevel = 75,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 150
    };

    public static readonly ActionDefinition TwinfangBite = new()
    {
        ActionId = 34636,
        Name = "Twinfang Bite",
        MinLevel = 75,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 80
    };

    public static readonly ActionDefinition TwinbloodBite = new()
    {
        ActionId = 34637,
        Name = "Twinblood Bite",
        MinLevel = 75,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 80
    };

    public static readonly ActionDefinition TwinfangThresh = new()
    {
        ActionId = 34638,
        Name = "Twinfang Thresh",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 80
    };

    public static readonly ActionDefinition TwinbloodThresh = new()
    {
        ActionId = 34639,
        Name = "Twinblood Thresh",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 80
    };

    #endregion

    #region Uncoiled Fury (Rattling Coil Consumer)

    public static readonly ActionDefinition UncoiledFury = new()
    {
        ActionId = 34633,
        Name = "Uncoiled Fury",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 3.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 680
    };

    public static readonly ActionDefinition UncoiledTwinfang = new()
    {
        ActionId = 34644,
        Name = "Uncoiled Twinfang",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition UncoiledTwinblood = new()
    {
        ActionId = 34645,
        Name = "Uncoiled Twinblood",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 100
    };

    #endregion

    #region Writhing Snap (Ranged)

    public static readonly ActionDefinition WrithingSnap = new()
    {
        ActionId = 34632,
        Name = "Writhing Snap",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 200
    };

    #endregion

    #region Reawaken Burst Sequence

    public static readonly ActionDefinition Reawaken = new()
    {
        ActionId = 34626,
        Name = "Reawaken",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition FirstGeneration = new()
    {
        ActionId = 34627,
        Name = "First Generation",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition SecondGeneration = new()
    {
        ActionId = 34628,
        Name = "Second Generation",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition ThirdGeneration = new()
    {
        ActionId = 34629,
        Name = "Third Generation",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition FourthGeneration = new()
    {
        ActionId = 34630,
        Name = "Fourth Generation",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition FirstLegacy = new()
    {
        ActionId = 34640,
        Name = "First Legacy",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 250
    };

    public static readonly ActionDefinition SecondLegacy = new()
    {
        ActionId = 34641,
        Name = "Second Legacy",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 250
    };

    public static readonly ActionDefinition ThirdLegacy = new()
    {
        ActionId = 34642,
        Name = "Third Legacy",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 250
    };

    public static readonly ActionDefinition FourthLegacy = new()
    {
        ActionId = 34643,
        Name = "Fourth Legacy",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 250
    };

    public static readonly ActionDefinition Ouroboros = new()
    {
        ActionId = 34631,
        Name = "Ouroboros",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 1050
    };

    #endregion

    #region Serpent's Ire (Party Buff)

    /// <summary>2 charges, 3 from Lv.84 (Enhanced Slither).</summary>
    public static readonly ActionDefinition Slither = new()
    {
        ActionId = 34646,
        Name = "Slither",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 20f,
        MpCost = 0
    };

    public static readonly ActionDefinition SerpentsIre = new()
    {
        ActionId = 34647,
        Name = "Serpent's Ire",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0
    };

    #endregion

    #region Dawntrail Actions

    public static readonly ActionDefinition DeathRattle = new()
    {
        ActionId = 34634,
        Name = "Death Rattle",
        MinLevel = 55,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 280
    };

    public static readonly ActionDefinition LastLash = new()
    {
        ActionId = 34635,
        Name = "Last Lash",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100
    };

    /// <summary>Button that becomes Death Rattle or Last Lash.</summary>
    public static readonly ActionDefinition SerpentsTail = new()
    {
        ActionId = 35920,
        Name = "Serpent's Tail",
        MinLevel = 55,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 0
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint NoxiousGnash = 3667;

        public const uint HuntersInstinct = 3668;
        public const uint Swiftscaled = 3669;
        public const uint Reawakened = 3670;

        public const uint HonedSteel = 3672;
        public const uint HonedReavers = 3772;

        public const uint FlankstungVenom = 3645;
        public const uint HindstungVenom = 3647;
        public const uint FlanksbaneVenom = 3646;
        public const uint HindsbaneVenom = 3648;

        public const uint GrimskinsVenom = 3649;
        public const uint GrimhuntersVenom = 3650;

        public const uint PoisedForTwinfang = 3665;
        public const uint PoisedForTwinblood = 3666;

        public const uint ReadyToReawaken = 3671;

        public const uint TrueNorth = 1250;
        public const uint Bloodbath = 84;
        public const uint ArmsLength = 1209;
        public const uint Feint = 1195;
    }

    #endregion

    #region Combo Enums

    /// <summary>
    /// Twinblade gauge state, named by the step still owed. The game stores the last twinblade action
    /// (ClientStructs DreadCombo: 1 Dreadwinder, 2 Hunter's Coil, 3 Swiftskin's Coil, 4 Pit of Dread,
    /// 5 Hunter's Den, 6 Swiftskin's Den), so after one Coil or Den the other is owed.
    /// </summary>
    public enum DreadCombo : byte
    {
        None = 0,
        DreadwindyReady = 1,    // Vicewinder used → either Coil
        SwiftskinCoilReady = 2, // Hunter's Coil used
        HunterCoilReady = 3,    // Swiftskin's Coil used
        PitReady = 4,           // Vicepit used → either Den
        SwiftskinDenReady = 5,  // Hunter's Den used
        HunterDenReady = 6,     // Swiftskin's Den used
    }

    public enum SerpentCombo : byte
    {
        None = 0,
        DeathRattle = 1,
        LastLash = 2,
        FirstLegacy = 3,
        SecondLegacy = 4,
        ThirdLegacy = 5,
        FourthLegacy = 6,
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetPositionalFinisher(bool hasFlankstungVenom, bool hasHindstungVenom,
        bool hasFlanksbaneVenom, bool hasHindsbaneVenom, bool isFromHunters)
    {
        if (isFromHunters)
        {
            if (hasHindstungVenom)
                return HindstingStrike;
            if (hasFlankstungVenom)
                return FlankstingStrike;
            return FlankstingStrike;
        }
        else
        {
            if (hasHindsbaneVenom)
                return HindsbaneFang;
            if (hasFlanksbaneVenom)
                return FlanksbaneFang;
            return FlanksbaneFang;
        }
    }

    public static ActionDefinition? GetDreadComboOgcd(DreadCombo state, bool isAoe)
    {
        return state switch
        {
            // The state names the step still owed, so the pending oGCD is the one from the step just used.
            DreadCombo.SwiftskinCoilReady => Twinfang,
            DreadCombo.HunterCoilReady => Twinblood,
            DreadCombo.SwiftskinDenReady => isAoe ? TwinfangBite : Twinfang,
            DreadCombo.HunterDenReady => isAoe ? TwinbloodBite : Twinblood,
            _ => null
        };
    }

    public static ActionDefinition? GetLegacyOgcd(SerpentCombo state)
    {
        return state switch
        {
            SerpentCombo.FirstLegacy => FirstLegacy,
            SerpentCombo.SecondLegacy => SecondLegacy,
            SerpentCombo.ThirdLegacy => ThirdLegacy,
            SerpentCombo.FourthLegacy => FourthLegacy,
            SerpentCombo.DeathRattle => DeathRattle,
            SerpentCombo.LastLash => LastLash,
            _ => null
        };
    }

    public static ActionDefinition GetGenerationGcd(int anguineTribute)
    {
        return anguineTribute switch
        {
            5 => FirstGeneration,
            4 => SecondGeneration,
            3 => ThirdGeneration,
            2 => FourthGeneration,
            1 => Ouroboros,
            _ => Reawaken
        };
    }

    #endregion
}
