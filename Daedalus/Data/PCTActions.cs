using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class PCTActions
{
    #region Base Combo GCDs (Subtractive Colors)

    public static readonly ActionDefinition FireInRed = new()
    {
        ActionId = 34650,
        Name = "Fire in Red",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 440
    };

    public static readonly ActionDefinition AeroInGreen = new()
    {
        ActionId = 34651,
        Name = "Aero in Green",
        MinLevel = 5,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 480
    };

    public static readonly ActionDefinition WaterInBlue = new()
    {
        ActionId = 34652,
        Name = "Water in Blue",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 520
    };

    #endregion

    #region Subtractive Combo GCDs (Additive Colors)

    public static readonly ActionDefinition BlizzardInCyan = new()
    {
        ActionId = 34653,
        Name = "Blizzard in Cyan",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 840
    };

    public static readonly ActionDefinition StoneInYellow = new()
    {
        ActionId = 34654,
        Name = "Stone in Yellow",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 880
    };

    public static readonly ActionDefinition ThunderInMagenta = new()
    {
        ActionId = 34655,
        Name = "Thunder in Magenta",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 920
    };

    #endregion

    #region AoE Base Combo

    public static readonly ActionDefinition Fire2InRed = new()
    {
        ActionId = 34656,
        Name = "Fire II in Red",
        MinLevel = 25,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Aero2InGreen = new()
    {
        ActionId = 34657,
        Name = "Aero II in Green",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 160
    };

    public static readonly ActionDefinition Water2InBlue = new()
    {
        ActionId = 34658,
        Name = "Water II in Blue",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 180
    };

    #endregion

    #region AoE Subtractive Combo

    public static readonly ActionDefinition Blizzard2InCyan = new()
    {
        ActionId = 34659,
        Name = "Blizzard II in Cyan",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 280
    };

    public static readonly ActionDefinition Stone2InYellow = new()
    {
        ActionId = 34660,
        Name = "Stone II in Yellow",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 300
    };

    public static readonly ActionDefinition Thunder2InMagenta = new()
    {
        ActionId = 34661,
        Name = "Thunder II in Magenta",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.3f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 320
    };

    #endregion

    #region Paint Spenders

    public static readonly ActionDefinition HolyInWhite = new()
    {
        ActionId = 34662,
        Name = "Holy in White",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 560
    };

    public static readonly ActionDefinition CometInBlack = new()
    {
        ActionId = 34663,
        Name = "Comet in Black",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 880
    };

    #endregion

    #region Motif GCDs

    public static readonly ActionDefinition CreatureMotif = new()
    {
        ActionId = 34689,
        Name = "Creature Motif",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition PomMotif = new()
    {
        ActionId = 34664,
        Name = "Pom Motif",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition WingMotif = new()
    {
        ActionId = 34665,
        Name = "Wing Motif",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition ClawMotif = new()
    {
        ActionId = 34666,
        Name = "Claw Motif",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition MawMotif = new()
    {
        ActionId = 34667,
        Name = "Maw Motif",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition WeaponMotif = new()
    {
        ActionId = 34690,
        Name = "Weapon Motif",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition HammerMotif = new()
    {
        ActionId = 34668,
        Name = "Hammer Motif",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition LandscapeMotif = new()
    {
        ActionId = 34691,
        Name = "Landscape Motif",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    public static readonly ActionDefinition StarrySkyMotif = new()
    {
        ActionId = 34669,
        Name = "Starry Sky Motif",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    #endregion

    #region Muse oGCDs

    public static readonly ActionDefinition LivingMuse = new()
    {
        ActionId = 35347,
        Name = "Living Muse",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition PomMuse = new()
    {
        ActionId = 34670,
        Name = "Pom Muse",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition WingedMuse = new()
    {
        ActionId = 34671,
        Name = "Winged Muse",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition ClawedMuse = new()
    {
        ActionId = 34672,
        Name = "Clawed Muse",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition FangedMuse = new()
    {
        ActionId = 34673,
        Name = "Fanged Muse",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 40f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition SteelMuse = new()
    {
        ActionId = 35348,
        Name = "Steel Muse",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0
    };

    public static readonly ActionDefinition StrikingMuse = new()
    {
        ActionId = 34674,
        Name = "Striking Muse",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0
    };

    public static readonly ActionDefinition ScenicMuse = new()
    {
        ActionId = 35349,
        Name = "Scenic Muse",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0
    };

    public static readonly ActionDefinition StarryMuse = new()
    {
        ActionId = 34675,
        Name = "Starry Muse",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.StarryMuse,
        AppliedStatusDuration = 20f
    };

    #endregion

    #region Hammer Combo GCDs

    public static readonly ActionDefinition HammerStamp = new()
    {
        ActionId = 34678,
        Name = "Hammer Stamp",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 560
    };

    public static readonly ActionDefinition HammerBrush = new()
    {
        ActionId = 34679,
        Name = "Hammer Brush",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 620
    };

    public static readonly ActionDefinition PolishingHammer = new()
    {
        ActionId = 34680,
        Name = "Polishing Hammer",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 680
    };

    #endregion

    #region Portraits

    public static readonly ActionDefinition MogOfTheAges = new()
    {
        ActionId = 34676,
        Name = "Mog of the Ages",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1300
    };

    public static readonly ActionDefinition RetributionOfTheMadeen = new()
    {
        ActionId = 34677,
        Name = "Retribution of the Madeen",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 1400
    };

    #endregion

    #region Finishers

    public static readonly ActionDefinition RainbowDrip = new()
    {
        ActionId = 34688,
        Name = "Rainbow Drip",
        MinLevel = 92,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 4.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 1000
    };

    public static readonly ActionDefinition StarPrism = new()
    {
        ActionId = 34681,
        Name = "Star Prism",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 25f, // damage and party heal
        MpCost = 0,
        DamagePotency = 1400,
        HealPotency = 500
    };

    #endregion

    #region Utility oGCDs

    public static readonly ActionDefinition SubtractivePalette = new()
    {
        ActionId = 34683,
        Name = "Subtractive Palette",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        MpCost = 0,
        AppliedStatusId = StatusIds.SubtractivePalette,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition TemperaCoat = new()
    {
        ActionId = 34685,
        Name = "Tempera Coat",
        MinLevel = 10,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.TemperaCoat,
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition TemperaGrassa = new()
    {
        ActionId = 34686,
        Name = "Tempera Grassa",
        MinLevel = 88,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.TemperaGrassa,
        AppliedStatusDuration = 10f
    };

    /// <summary>Forward dash of 15 yalms in the facing direction, then a sprint buff. Guarded by ForwardDashGuard.</summary>
    public static readonly ActionDefinition Smudge = new()
    {
        ActionId = 34684,
        Name = "Smudge",
        MinLevel = 20,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 20f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Smudge,
        AppliedStatusDuration = 5f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint Swiftcast = 167;
        public const uint LucidDreaming = 1204;
        public const uint Surecast = 160;

        public const uint SubtractivePalette = 3674;
        public const uint MonochromeTones = 3691;
        public const uint StarryMuse = 3685;
        public const uint Starstruck = 3681;
        public const uint Hyperphantasia = 3688;
        public const uint Inspiration = 3689;
        public const uint SubtractiveSpectrum = 3690;
        public const uint RainbowBright = 3679;
        public const uint HammerTime = 3680;
        public const uint Aetherhues = 3675;

        public const uint TemperaCoat = 3686;
        public const uint TemperaGrassa = 3687;
        public const uint Smudge = 3684;

        public const uint Addle = 1203;
    }

    #endregion

    #region Canvas State Enums

    public enum CreatureMotifType : byte
    {
        None = 0,
        Pom = 1,
        Wing = 2,
        Claw = 3,
        Maw = 4
    }

    [System.Flags]
    public enum CanvasFlags : byte
    {
        None = 0,
        Pom = 1,
        Wing = 2,
        Claw = 4,
        Maw = 8,
        Weapon = 16,
        Landscape = 32
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetCreatureMotif(byte level, int creatureCount, IActionService? actionService = null)
    {
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, ClawMotif))
            return creatureCount % 2 == 0 ? ClawMotif : MawMotif;

        return creatureCount % 2 == 0 ? PomMotif : WingMotif;
    }

    public static ActionDefinition GetLivingMuse(CreatureMotifType creatureType)
    {
        return creatureType switch
        {
            CreatureMotifType.Pom => PomMuse,
            CreatureMotifType.Wing => WingedMuse,
            CreatureMotifType.Claw => ClawedMuse,
            CreatureMotifType.Maw => FangedMuse,
            _ => LivingMuse
        };
    }

    public static ActionDefinition? GetHammerComboAction(int comboStep, byte level, IActionService? actionService = null)
    {
        return comboStep switch
        {
            0 => ActionAvailability.MeetsLevelAndLearned(level, actionService, HammerStamp) ? HammerStamp : null,
            1 => ActionAvailability.MeetsLevelAndLearned(level, actionService, HammerBrush) ? HammerBrush : HammerStamp,
            2 => ActionAvailability.MeetsLevelAndLearned(level, actionService, PolishingHammer) ? PolishingHammer : null,
            _ => null
        };
    }

    public static ActionDefinition? GetPortrait(int museCount, byte level, IActionService? actionService = null)
    {
        if (museCount >= 4 && ActionAvailability.MeetsLevelAndLearned(level, actionService, RetributionOfTheMadeen))
            return RetributionOfTheMadeen;
        if (museCount >= 2)
            return MogOfTheAges;
        return null;
    }

    public static bool ShouldUseAoe(int enemyCount, byte level, int minTargets, bool aoeEnabled = true, IActionService? actionService = null)
    {
        if (!aoeEnabled)
            return false;

        return enemyCount >= minTargets && ActionAvailability.MeetsLevelAndLearned(level, actionService, Fire2InRed);
    }

    public static ActionDefinition GetBaseComboAction(int comboStep, bool isAoe, byte level, IActionService? actionService = null)
    {
        if (isAoe && ActionAvailability.MeetsLevelAndLearned(level, actionService, Fire2InRed))
        {
            return comboStep switch
            {
                0 => Fire2InRed,
                1 => ActionAvailability.MeetsLevelAndLearned(level, actionService, Aero2InGreen) ? Aero2InGreen : Fire2InRed,
                2 => ActionAvailability.MeetsLevelAndLearned(level, actionService, Water2InBlue) ? Water2InBlue : (ActionAvailability.MeetsLevelAndLearned(level, actionService, Aero2InGreen) ? Aero2InGreen : Fire2InRed),
                _ => Fire2InRed
            };
        }

        return comboStep switch
        {
            0 => FireInRed,
            1 => ActionAvailability.MeetsLevelAndLearned(level, actionService, AeroInGreen) ? AeroInGreen : FireInRed,
            2 => ActionAvailability.MeetsLevelAndLearned(level, actionService, WaterInBlue) ? WaterInBlue : (ActionAvailability.MeetsLevelAndLearned(level, actionService, AeroInGreen) ? AeroInGreen : FireInRed),
            _ => FireInRed
        };
    }

    public static ActionDefinition GetSubtractiveComboAction(int comboStep, bool isAoe, byte level, IActionService? actionService = null)
    {
        if (!ActionAvailability.MeetsLevelAndLearned(level, actionService, BlizzardInCyan))
            return GetBaseComboAction(comboStep, isAoe, level, actionService);

        if (isAoe)
        {
            return comboStep switch
            {
                0 => Blizzard2InCyan,
                1 => Stone2InYellow,
                2 => Thunder2InMagenta,
                _ => Blizzard2InCyan
            };
        }

        return comboStep switch
        {
            0 => BlizzardInCyan,
            1 => StoneInYellow,
            2 => ThunderInMagenta,
            _ => BlizzardInCyan
        };
    }

    #endregion
}
