using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class SAMActions
{
    #region Single Target Combo GCDs

    public static readonly ActionDefinition Hakaze = new()
    {
        ActionId = 7477,
        Name = "Hakaze",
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

    public static readonly ActionDefinition Gyofu = new()
    {
        ActionId = 36963,
        Name = "Gyofu",
        MinLevel = 92,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 240
    };

    public static readonly ActionDefinition Jinpu = new()
    {
        ActionId = 7478,
        Name = "Jinpu",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 320,
        AppliedStatusId = StatusIds.Fugetsu,
        AppliedStatusDuration = 40f
    };

    public static readonly ActionDefinition Shifu = new()
    {
        ActionId = 7479,
        Name = "Shifu",
        MinLevel = 18,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 320,
        AppliedStatusId = StatusIds.Fuka,
        AppliedStatusDuration = 40f
    };

    public static readonly ActionDefinition Yukikaze = new()
    {
        ActionId = 7480,
        Name = "Yukikaze",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 380
    };

    public static readonly ActionDefinition Gekko = new()
    {
        ActionId = 7481,
        Name = "Gekko",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 440
    };

    public static readonly ActionDefinition Kasha = new()
    {
        ActionId = 7482,
        Name = "Kasha",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 440
    };

    #endregion

    #region AoE Combo GCDs

    public static readonly ActionDefinition Fuko = new()
    {
        ActionId = 25780,
        Name = "Fuko",
        MinLevel = 86,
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

    public static readonly ActionDefinition Fuga = new()
    {
        ActionId = 7483,
        Name = "Fuga",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        // Hostile-targeted cone (Range 8), unlike Fuko which is self-centred.
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 90
    };

    public static readonly ActionDefinition Mangetsu = new()
    {
        ActionId = 7484,
        Name = "Mangetsu",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 120,
        AppliedStatusId = StatusIds.Fugetsu,
        AppliedStatusDuration = 40f
    };

    public static readonly ActionDefinition Oka = new()
    {
        ActionId = 7485,
        Name = "Oka",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 120,
        AppliedStatusId = StatusIds.Fuka,
        AppliedStatusDuration = 40f
    };

    #endregion

    #region Iaijutsu (Sen Spenders)

    public static readonly ActionDefinition Iaijutsu = new()
    {
        ActionId = 7867,
        Name = "Iaijutsu",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 0 // Varies by Sen count
    };

    public static readonly ActionDefinition Higanbana = new()
    {
        ActionId = 7489,
        Name = "Higanbana",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 200, // Initial + DoT
        AppliedStatusId = StatusIds.Higanbana,
        AppliedStatusDuration = 60f
    };

    public static readonly ActionDefinition TenkaGoken = new()
    {
        ActionId = 7488,
        Name = "Tenka Goken",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition MidareSetsugekka = new()
    {
        ActionId = 7487,
        Name = "Midare Setsugekka",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 640
    };

    #endregion

    #region Tsubame-gaeshi (Iaijutsu Follow-ups)

    public static readonly ActionDefinition TsubameGaeshi = new()
    {
        ActionId = 16483,
        Name = "Tsubame-gaeshi",
        MinLevel = 74,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f, // 2 charges at Lv.84
        Range = 6f,
        MpCost = 0,
        DamagePotency = 0 // Varies by last Iaijutsu
    };

    public static readonly ActionDefinition KaeshiHiganbana = new()
    {
        ActionId = 16484,
        Name = "Kaeshi: Higanbana",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 200,
        AppliedStatusId = StatusIds.Higanbana,
        AppliedStatusDuration = 60f
    };

    public static readonly ActionDefinition KaeshiGoken = new()
    {
        ActionId = 16485,
        Name = "Kaeshi: Goken",
        MinLevel = 74,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition KaeshiSetsugekka = new()
    {
        ActionId = 16486,
        Name = "Kaeshi: Setsugekka",
        MinLevel = 74,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 640
    };

    #endregion

    #region Ogi Namikiri (Lv.90)

    public static readonly ActionDefinition OgiNamikiri = new()
    {
        ActionId = 25781,
        Name = "Ogi Namikiri",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 860
    };

    public static readonly ActionDefinition KaeshiNamikiri = new()
    {
        ActionId = 25782,
        Name = "Kaeshi: Namikiri",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 860
    };

    public static readonly ActionDefinition TendoGoken = new()
    {
        ActionId = 36965,
        Name = "Tendo Goken",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 410
    };

    public static readonly ActionDefinition TendoSetsugekka = new()
    {
        ActionId = 36966,
        Name = "Tendo Setsugekka",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.8f,
        RecastTime = 2.5f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition TendoKaeshiGoken = new()
    {
        ActionId = 36967,
        Name = "Tendo Kaeshi Goken",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 410
    };

    public static readonly ActionDefinition TendoKaeshiSetsugekka = new()
    {
        ActionId = 36968,
        Name = "Tendo Kaeshi Setsugekka",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 6f,
        MpCost = 0,
        DamagePotency = 1100
    };

    #endregion

    #region Kenki Spenders (oGCD)

    public static readonly ActionDefinition Shinten = new()
    {
        ActionId = 7490,
        Name = "Hissatsu: Shinten",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 250
    };

    public static readonly ActionDefinition Kyuten = new()
    {
        ActionId = 7491,
        Name = "Hissatsu: Kyuten",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 120
    };

    public static readonly ActionDefinition Senei = new()
    {
        ActionId = 16481,
        Name = "Hissatsu: Senei",
        MinLevel = 72,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 800
    };

    public static readonly ActionDefinition Guren = new()
    {
        ActionId = 7496,
        Name = "Hissatsu: Guren",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 0f,
        Radius = 10f,
        MpCost = 0,
        DamagePotency = 500
    };

    public static readonly ActionDefinition Zanshin = new()
    {
        ActionId = 36964,
        Name = "Zanshin",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 880
    };

    #endregion

    #region Meditation Spender

    public static readonly ActionDefinition Shoha = new()
    {
        ActionId = 16487,
        Name = "Shoha",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 15f,
        Range = 3f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 640
    };

    #endregion

    #region Buff Actions (oGCD)

    public static readonly ActionDefinition MeikyoShisui = new()
    {
        ActionId = 7499,
        Name = "Meikyo Shisui",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 55f, // 2 charges
        MpCost = 0,
        AppliedStatusId = StatusIds.MeikyoShisui,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Ikishoten = new()
    {
        ActionId = 16482,
        Name = "Ikishoten",
        MinLevel = 68,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.OgiNamikiriReady,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition Hagakure = new()
    {
        ActionId = 7495,
        Name = "Hagakure",
        MinLevel = 68,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 5f,
        MpCost = 0
    };

    #endregion

    #region Utility Actions (oGCD)

    public static readonly ActionDefinition Gyoten = new()
    {
        ActionId = 7492,
        Name = "Hissatsu: Gyoten",
        MinLevel = 54,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 5f,
        Range = 20f,
        MpCost = 0,
        GaugeCost = 10,
        DamagePotency = 100
    };

    public static readonly ActionDefinition Yaten = new()
    {
        ActionId = 7493,
        Name = "Hissatsu: Yaten",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Movement | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 10f,
        Range = 5f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.EnhancedEnpi,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Enpi = new()
    {
        ActionId = 7486,
        Name = "Enpi",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 100 // Enhanced: 280
    };

    public static readonly ActionDefinition ThirdEye = new()
    {
        ActionId = 7498,
        Name = "Third Eye",
        MinLevel = 6,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 15f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ThirdEye,
        AppliedStatusDuration = 4f
    };

    public static readonly ActionDefinition Tengentsu = new()
    {
        ActionId = 36962,
        Name = "Tengentsu",
        MinLevel = 82,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 15f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Tengentsu,
        AppliedStatusDuration = 4f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint Fugetsu = 1298;  // 13% damage up
        public const uint Fuka = 1299;     // 13% haste

        public const uint MeikyoShisui = 1233;
        public const uint OgiNamikiriReady = 2959;
        public const uint KaeshiNamikiriReady = 2960;
        public const uint ZanshinReady = 3855;

        public const uint TsubameGaeshiReady = 4216;

        public const uint Tendo = 3856; // granted by Meikyo Shisui at Lv.100
        public const uint TendoKaeshiGoken = 4217;
        public const uint TendoKaeshiSetsugekka = 4218;

        public const uint Higanbana = 1228;

        public const uint EnhancedEnpi = 1236;    // from Yaten
        public const uint ThirdEye = 1232;
        public const uint Tengentsu = 3853;

        public const uint TrueNorth = 1250;
        public const uint Bloodbath = 84;
        public const uint ArmsLength = 1209;
        public const uint Feint = 1195;
    }

    #endregion

    #region Sen Enum

    /// <summary>Sen bit flags as stored in the gauge.</summary>
    [System.Flags]
    public enum SenType : byte
    {
        None = 0,
        Setsu = 1, // Snow (Yukikaze)
        Getsu = 2, // Moon (Gekko/Mangetsu)
        Ka = 4     // Flower (Kasha/Oka)
    }

    public enum IaijutsuType
    {
        None,
        Higanbana,
        TenkaGoken,
        MidareSetsugekka
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetComboStarter(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Gyofu, Hakaze);

    public static ActionDefinition GetAoeComboStarter(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Fuko, Fuga);

    public static IaijutsuType GetIaijutsuType(int senCount)
    {
        return senCount switch
        {
            1 => IaijutsuType.Higanbana,
            2 => IaijutsuType.TenkaGoken,
            3 => IaijutsuType.MidareSetsugekka,
            _ => IaijutsuType.None
        };
    }

    public static ActionDefinition GetIaijutsuAction(IaijutsuType type)
    {
        return type switch
        {
            IaijutsuType.Higanbana => Higanbana,
            IaijutsuType.TenkaGoken => TenkaGoken,
            IaijutsuType.MidareSetsugekka => MidareSetsugekka,
            _ => Iaijutsu
        };
    }

    public static ActionDefinition GetKaeshiAction(IaijutsuType lastIaijutsu)
    {
        return lastIaijutsu switch
        {
            IaijutsuType.Higanbana => KaeshiHiganbana,
            IaijutsuType.TenkaGoken => KaeshiGoken,
            IaijutsuType.MidareSetsugekka => KaeshiSetsugekka,
            _ => TsubameGaeshi
        };
    }

    public static ActionDefinition GetKenkiSpender(byte level, bool hasZanshinReady, IActionService? actionService = null)
    {
        if (hasZanshinReady && ActionAvailability.MeetsLevelAndLearned(level, actionService, Zanshin))
            return Zanshin;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Shinten))
            return Shinten;
        return Shinten;
    }

    public static ActionDefinition GetBurstKenkiSpender(byte level, bool isAoe, IActionService? actionService = null)
    {
        if (isAoe && ActionAvailability.MeetsLevelAndLearned(level, actionService, Guren))
            return Guren;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Senei))
            return Senei;
        return Guren;
    }

    public static ActionDefinition GetThirdEyeAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Tengentsu, ThirdEye);

    public static int CountSen(SenType sen)
    {
        var count = 0;
        if ((sen & SenType.Setsu) != 0) count++;
        if ((sen & SenType.Getsu) != 0) count++;
        if ((sen & SenType.Ka) != 0) count++;
        return count;
    }

    /// <summary>
    /// The finisher the next Meikyo Shisui stack goes on, single target: the missing Sen in the
    /// order Getsu, Ka, Setsu, and Gekko once all three are held. When Getsu and Ka are both
    /// missing and <paramref name="standingAtFlank"/> is true, Kasha goes first so the first stack
    /// needs no walk (the stack is spent about a second after Meikyo goes up).
    /// <paramref name="standingAtFlank"/> is false under True North or against a target without
    /// positionals.
    /// </summary>
    public static ActionDefinition NextMeikyoFinisher(bool hasGetsu, bool hasKa, bool hasSetsu, bool standingAtFlank)
    {
        if (!hasGetsu && !hasKa)
            return standingAtFlank ? Kasha : Gekko;
        if (!hasGetsu)
            return Gekko;
        if (!hasKa)
            return Kasha;
        return hasSetsu ? Gekko : Yukikaze;
    }

    public static string FormatSen(SenType sen)
    {
        var s = (sen & SenType.Setsu) != 0 ? "S" : "-";
        var g = (sen & SenType.Getsu) != 0 ? "G" : "-";
        var k = (sen & SenType.Ka) != 0 ? "K" : "-";
        return $"[{s}{g}{k}]";
    }

    #endregion

    #region Slot Probes (RSR parity)

    public static bool IsHiganbanaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Iaijutsu.ActionId) == Higanbana.ActionId;

    public static bool IsTenkaGokenReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Iaijutsu.ActionId) == TenkaGoken.ActionId;

    public static bool IsMidareSetsugekkaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Iaijutsu.ActionId) == MidareSetsugekka.ActionId;

    public static bool IsTendoGokenReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Iaijutsu.ActionId) == TendoGoken.ActionId;

    public static bool IsTendoSetsugekkaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(Iaijutsu.ActionId) == TendoSetsugekka.ActionId;

    public static bool IsTsubameGaeshiActionReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) != TsubameGaeshi.ActionId;

    public static bool IsKaeshiGokenReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) == KaeshiGoken.ActionId;

    public static bool IsKaeshiSetsugekkaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) == KaeshiSetsugekka.ActionId;

    public static bool IsKaeshiHiganbanaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) == KaeshiHiganbana.ActionId;

    public static bool IsTendoKaeshiGokenReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) == TendoKaeshiGoken.ActionId;

    public static bool IsTendoKaeshiSetsugekkaReady(IActionService actionService)
        => actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) == TendoKaeshiSetsugekka.ActionId;

    public static bool IsKaeshiNamikiriReady(IActionService actionService)
        => actionService.GetAdjustedActionId(OgiNamikiri.ActionId) == KaeshiNamikiri.ActionId;

    public static ActionDefinition? GetTsubameKaeshiAction(IActionService actionService)
    {
        if (!IsTsubameGaeshiActionReady(actionService))
            return null;

        return actionService.GetAdjustedActionId(TsubameGaeshi.ActionId) switch
        {
            var id when id == KaeshiHiganbana.ActionId => KaeshiHiganbana,
            var id when id == KaeshiGoken.ActionId => KaeshiGoken,
            var id when id == KaeshiSetsugekka.ActionId => KaeshiSetsugekka,
            var id when id == TendoKaeshiGoken.ActionId => TendoKaeshiGoken,
            var id when id == TendoKaeshiSetsugekka.ActionId => TendoKaeshiSetsugekka,
            _ => null,
        };
    }

    #endregion
}
