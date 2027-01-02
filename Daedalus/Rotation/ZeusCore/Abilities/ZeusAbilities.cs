using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.ZeusCore.Abilities;

public static class ZeusAbilities
{
    public static readonly AbilityBehavior TrueThrust = new()
    {
        Action = DRGActions.TrueThrust,
        Toggle = null,
    };

    public static readonly AbilityBehavior VorpalThrust = new()
    {
        Action = DRGActions.VorpalThrust,
        Toggle = null,
    };

    public static readonly AbilityBehavior Disembowel = new()
    {
        Action = DRGActions.Disembowel,
        Toggle = null,
    };

    public static readonly AbilityBehavior VorpalFinisher = new()
    {
        Action = DRGActions.FullThrust,
        Toggle = null,
        LevelReplacements = new[] { ((byte)86, DRGActions.HeavensThrust) },
    };

    public static readonly AbilityBehavior DisembowelFinisher = new()
    {
        Action = DRGActions.ChaosThrust,
        Toggle = null,
        LevelReplacements = new[] { ((byte)86, DRGActions.ChaoticSpring) },
    };

    // Steps 4 and 5 are plain combo continuations with no proc status to gate on.
    public static readonly AbilityBehavior FangAndClaw = new()
    {
        Action = DRGActions.FangAndClaw,
        Toggle = null,
    };

    public static readonly AbilityBehavior WheelingThrust = new()
    {
        Action = DRGActions.WheelingThrust,
        Toggle = null,
    };

    public static readonly AbilityBehavior Drakesbane = new()
    {
        Action = DRGActions.Drakesbane,
        Toggle = null,
    };

    public static readonly AbilityBehavior DoomSpike = new()
    {
        Action = DRGActions.DoomSpike,
        Toggle = cfg => cfg.Dragoon.EnableAoERotation,
    };

    public static readonly AbilityBehavior SonicThrust = new()
    {
        Action = DRGActions.SonicThrust,
        Toggle = cfg => cfg.Dragoon.EnableAoERotation,
    };

    public static readonly AbilityBehavior CoerthanTorment = new()
    {
        Action = DRGActions.CoerthanTorment,
        Toggle = cfg => cfg.Dragoon.EnableAoERotation,
    };

    public static readonly AbilityBehavior Jump = new()
    {
        Action = DRGActions.Jump,
        Toggle = cfg => cfg.Dragoon.EnableJumps,
        LevelReplacements = new[] { ((byte)74, DRGActions.HighJump) },
    };

    public static readonly AbilityBehavior MirageDive = new()
    {
        Action = DRGActions.MirageDive,
        Toggle = cfg => cfg.Dragoon.EnableMirageDive,
        ProcBuff = DRGActions.StatusIds.DiveReady,
    };

    public static readonly AbilityBehavior SpineshatterDive = new()
    {
        Action = DRGActions.SpineshatterDive,
        Toggle = cfg => cfg.Dragoon.EnableSpineshatterDive,
    };

    public static readonly AbilityBehavior DragonfireDive = new()
    {
        Action = DRGActions.DragonfireDive,
        Toggle = cfg => cfg.Dragoon.EnableDragonfireDive,
    };

    public static readonly AbilityBehavior RiseOfTheDragon = new()
    {
        Action = DRGActions.RiseOfTheDragon,
        Toggle = cfg => cfg.Dragoon.EnableDragonfireDive,
        // Dragon's Flight from Dragonfire Dive; Draconian Fire is the combo-starter morph.
        ProcBuff = DRGActions.StatusIds.DragonsFlight,
    };

    public static readonly AbilityBehavior Geirskogul = new()
    {
        Action = DRGActions.Geirskogul,
        Toggle = cfg => cfg.Dragoon.EnableGeirskogul,
    };

    public static readonly AbilityBehavior Nastrond = new()
    {
        Action = DRGActions.Nastrond,
        Toggle = cfg => cfg.Dragoon.EnableNastrond,
    };

    public static readonly AbilityBehavior Stardiver = new()
    {
        Action = DRGActions.Stardiver,
        Toggle = cfg => cfg.Dragoon.EnableStardiver,
    };

    public static readonly AbilityBehavior Starcross = new()
    {
        Action = DRGActions.Starcross,
        Toggle = cfg => cfg.Dragoon.EnableStardiver,
        ProcBuff = DRGActions.StatusIds.StarcrossReady,
    };

    public static readonly AbilityBehavior WyrmwindThrust = new()
    {
        Action = DRGActions.WyrmwindThrust,
        Toggle = cfg => cfg.Dragoon.EnableWyrmwindThrust,
    };

    public static readonly AbilityBehavior LifeSurge = new()
    {
        Action = DRGActions.LifeSurge,
        Toggle = cfg => cfg.Dragoon.EnableLifeSurge,
    };

    public static readonly AbilityBehavior LanceCharge = new()
    {
        Action = DRGActions.LanceCharge,
        Toggle = cfg => cfg.Dragoon.EnableLanceCharge,
    };

    public static readonly AbilityBehavior BattleLitany = new()
    {
        Action = DRGActions.BattleLitany,
        Toggle = cfg => cfg.Dragoon.EnableBattleLitany,
    };

    public static readonly AbilityBehavior PiercingTalon = new()
    {
        Action = DRGActions.PiercingTalon,
        Toggle = null,
    };

    public static readonly AbilityBehavior SecondWind = new() { Action = RoleActions.SecondWind, Toggle = cfg => cfg.MeleeShared.EnableSecondWind };
    public static readonly AbilityBehavior Bloodbath = new() { Action = RoleActions.Bloodbath, Toggle = cfg => cfg.MeleeShared.EnableBloodbath };
    public static readonly AbilityBehavior Feint = new() { Action = RoleActions.Feint, Toggle = cfg => cfg.Dragoon.EnableFeint };
}
