using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.KratosCore.Abilities;

/// <summary>Ability behaviors for every action the Monk rotation fires.</summary>
public static class KratosAbilities
{
    public static readonly AbilityBehavior DragonKick = new() { Action = MNKActions.DragonKick };
    public static readonly AbilityBehavior Bootshine = new() { Action = MNKActions.Bootshine };
    public static readonly AbilityBehavior LeapingOpo = new() { Action = MNKActions.LeapingOpo };

    public static readonly AbilityBehavior TwinSnakes = new() { Action = MNKActions.TwinSnakes };
    public static readonly AbilityBehavior TrueStrike = new() { Action = MNKActions.TrueStrike };
    public static readonly AbilityBehavior RisingRaptor = new() { Action = MNKActions.RisingRaptor };

    public static readonly AbilityBehavior Demolish = new() { Action = MNKActions.Demolish };
    public static readonly AbilityBehavior SnapPunch = new() { Action = MNKActions.SnapPunch };
    public static readonly AbilityBehavior PouncingCoeurl = new() { Action = MNKActions.PouncingCoeurl };

    public static readonly AbilityBehavior ArmOfTheDestroyer = new() { Action = MNKActions.ArmOfTheDestroyer, Toggle = cfg => cfg.Monk.EnableAoERotation };
    public static readonly AbilityBehavior ShadowOfTheDestroyer = new() { Action = MNKActions.ShadowOfTheDestroyer, Toggle = cfg => cfg.Monk.EnableAoERotation };
    public static readonly AbilityBehavior FourPointFury = new() { Action = MNKActions.FourPointFury, Toggle = cfg => cfg.Monk.EnableAoERotation };
    public static readonly AbilityBehavior Rockbreaker = new() { Action = MNKActions.Rockbreaker, Toggle = cfg => cfg.Monk.EnableAoERotation };

    public static readonly AbilityBehavior FiresReply = new()
    {
        Action = MNKActions.FiresReply,
        Toggle = cfg => cfg.Monk.EnableFiresReply,
    };

    public static readonly AbilityBehavior WindsReply = new()
    {
        Action = MNKActions.WindsReply,
        Toggle = cfg => cfg.Monk.EnableWindsReply,
    };

    // Blitz finishers are dispatched by their own ids, not through Masterful Blitz.
    public static readonly AbilityBehavior ElixirField = new() { Action = MNKActions.ElixirField, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };
    public static readonly AbilityBehavior FlintStrike = new() { Action = MNKActions.FlintStrike, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };
    public static readonly AbilityBehavior RisingPhoenix = new() { Action = MNKActions.RisingPhoenix, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };
    public static readonly AbilityBehavior PhantomRush = new() { Action = MNKActions.PhantomRush, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };
    public static readonly AbilityBehavior CelestialRevolution = new() { Action = MNKActions.CelestialRevolution, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };
    public static readonly AbilityBehavior ElixirBurst = new() { Action = MNKActions.ElixirBurst, Toggle = cfg => cfg.Monk.EnableMasterfulBlitz };

    public static readonly AbilityBehavior SteelPeak = new() { Action = MNKActions.SteelPeak, Toggle = cfg => cfg.Monk.EnableChakraSpenders };
    public static readonly AbilityBehavior TheForbiddenChakra = new() { Action = MNKActions.TheForbiddenChakra, Toggle = cfg => cfg.Monk.EnableChakraSpenders };
    public static readonly AbilityBehavior HowlingFist = new() { Action = MNKActions.HowlingFist, Toggle = cfg => cfg.Monk.EnableChakraSpenders };
    public static readonly AbilityBehavior Enlightenment = new() { Action = MNKActions.Enlightenment, Toggle = cfg => cfg.Monk.EnableChakraSpenders };
    public static readonly AbilityBehavior Thunderclap = new() { Action = MNKActions.Thunderclap, Toggle = cfg => cfg.Monk.EnableThunderclap };

    public static readonly AbilityBehavior RiddleOfFire = new() { Action = MNKActions.RiddleOfFire, Toggle = cfg => cfg.Monk.EnableRiddleOfFire };
    public static readonly AbilityBehavior Brotherhood = new() { Action = MNKActions.Brotherhood, Toggle = cfg => cfg.Monk.EnableBrotherhood };
    public static readonly AbilityBehavior PerfectBalance = new() { Action = MNKActions.PerfectBalance, Toggle = cfg => cfg.Monk.EnablePerfectBalance };
    public static readonly AbilityBehavior RiddleOfWind = new() { Action = MNKActions.RiddleOfWind, Toggle = cfg => cfg.Monk.EnableRiddleOfWind };

    public static readonly AbilityBehavior SixSidedStar = new() { Action = MNKActions.SixSidedStar, Toggle = cfg => cfg.Monk.EnableSixSidedStar };

    public static readonly AbilityBehavior Meditation = new() { Action = MNKActions.Meditation };

    public static readonly AbilityBehavior SecondWind = new() { Action = RoleActions.SecondWind, Toggle = cfg => cfg.MeleeShared.EnableSecondWind };
    public static readonly AbilityBehavior Bloodbath = new() { Action = RoleActions.Bloodbath, Toggle = cfg => cfg.MeleeShared.EnableBloodbath };
    public static readonly AbilityBehavior Feint = new() { Action = RoleActions.Feint, Toggle = cfg => cfg.Monk.EnableFeint };
}
