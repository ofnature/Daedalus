using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AresCore.Abilities;

public static class AresAbilities
{
    public static readonly AbilityBehavior HeavySwing = new()
    {
        Action = WARActions.HeavySwing,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior Maim = new()
    {
        Action = WARActions.Maim,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior StormsPath = new()
    {
        Action = WARActions.StormsPath,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior StormsEye = new()
    {
        Action = WARActions.StormsEye,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior Overpower = new()
    {
        Action = WARActions.Overpower,
        Toggle = cfg => cfg.Tank.EnableAoEDamage,
    };

    public static readonly AbilityBehavior MythrilTempest = new()
    {
        Action = WARActions.MythrilTempest,
        Toggle = cfg => cfg.Tank.EnableAoEDamage,
    };

    public static readonly AbilityBehavior FellCleave = new()
    {
        Action = WARActions.FellCleave,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior InnerBeast = new()
    {
        Action = WARActions.InnerBeast,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior Decimate = new()
    {
        Action = WARActions.Decimate,
        Toggle = cfg => cfg.Tank.EnableAoEDamage,
    };

    public static readonly AbilityBehavior SteelCyclone = new()
    {
        Action = WARActions.SteelCyclone,
        Toggle = cfg => cfg.Tank.EnableAoEDamage,
    };

    public static readonly AbilityBehavior InnerChaos = new()
    {
        Action = WARActions.InnerChaos,
        Toggle = cfg => cfg.Tank.EnableDamage,
        ProcBuff = WARActions.StatusIds.NascentChaos,
    };

    public static readonly AbilityBehavior ChaoticCyclone = new()
    {
        Action = WARActions.ChaoticCyclone,
        Toggle = cfg => cfg.Tank.EnableAoEDamage,
        ProcBuff = WARActions.StatusIds.NascentChaos,
    };

    public static readonly AbilityBehavior PrimalRend = new()
    {
        Action = WARActions.PrimalRend,
        Toggle = cfg => cfg.Tank.EnablePrimalRend,
        ProcBuff = WARActions.StatusIds.PrimalRendReady,
    };

    public static readonly AbilityBehavior PrimalRuination = new()
    {
        Action = WARActions.PrimalRuination,
        Toggle = cfg => cfg.Tank.EnablePrimalRuination,
        ProcBuff = WARActions.StatusIds.PrimalRuinationReady,
    };

    public static readonly AbilityBehavior PrimalWrath = new()
    {
        Action = WARActions.PrimalWrath,
        Toggle = cfg => cfg.Tank.EnablePrimalWrath,
    };

    public static readonly AbilityBehavior Upheaval = new()
    {
        Action = WARActions.Upheaval,
        Toggle = cfg => cfg.Tank.EnableOrogeny,
    };

    public static readonly AbilityBehavior Orogeny = new()
    {
        Action = WARActions.Orogeny,
        Toggle = cfg => cfg.Tank.EnableOrogeny,
    };

    public static readonly AbilityBehavior Onslaught = new()
    {
        Action = WARActions.Onslaught,
        Toggle = cfg => cfg.Tank.EnableOnslaught,
    };

    public static readonly AbilityBehavior Tomahawk = new()
    {
        Action = WARActions.Tomahawk,
        Toggle = cfg => cfg.Tank.EnableDamage,
    };

    public static readonly AbilityBehavior InnerRelease = new()
    {
        Action = WARActions.InnerRelease,
        Toggle = cfg => cfg.Tank.EnableInnerRelease,
    };

    public static readonly AbilityBehavior Infuriate = new()
    {
        Action = WARActions.Infuriate,
        Toggle = cfg => cfg.Tank.EnableInfuriate,
    };

    public static readonly AbilityBehavior Defiance = new()
    {
        Action = WARActions.Defiance,
    };

    public static readonly AbilityBehavior Holmgang = new()
    {
        Action = WARActions.Holmgang,
        Toggle = cfg => cfg.Tank.EnableHolmgang,
    };

    public static readonly AbilityBehavior Vengeance = new()
    {
        Action = WARActions.Vengeance,
        Toggle = cfg => cfg.Tank.EnableVengeance,
        // Becomes Damnation at 92; the game rejects the base id (44) from then on.
        LevelReplacements = new[] { ((byte)92, WARActions.Damnation) },
    };

    public static readonly AbilityBehavior RawIntuition = new()
    {
        Action = WARActions.RawIntuition,
        Toggle = cfg => cfg.Tank.EnableBloodWhetting,
        // Becomes Bloodwhetting at 82.
        LevelReplacements = new[] { ((byte)82, WARActions.Bloodwhetting) },
    };

    public static readonly AbilityBehavior ThrillOfBattle = new()
    {
        Action = WARActions.ThrillOfBattle,
        Toggle = cfg => cfg.Tank.EnableThrillOfBattle,
    };

    public static readonly AbilityBehavior Equilibrium = new()
    {
        Action = WARActions.Equilibrium,
        Toggle = cfg => cfg.Tank.EnableEquilibrium,
    };

    public static readonly AbilityBehavior ShakeItOff = new()
    {
        Action = WARActions.ShakeItOff,
        Toggle = cfg => cfg.Tank.EnableShakeItOff,
    };

    public static readonly AbilityBehavior NascentFlash = new()
    {
        Action = WARActions.NascentFlash,
        Toggle = cfg => cfg.Tank.EnableNascentFlash,
    };

    public static readonly AbilityBehavior Rampart = new()
    {
        Action = RoleActions.Rampart,
    };

    public static readonly AbilityBehavior Reprisal = new()
    {
        Action = RoleActions.Reprisal,
        Toggle = cfg => cfg.Tank.EnableReprisal,
    };

    public static readonly AbilityBehavior ArmsLength = new()
    {
        Action = RoleActions.ArmsLength,
        Toggle = cfg => cfg.Tank.EnableArmsLength,
    };

    public static readonly AbilityBehavior Interject = new()
    {
        Action = RoleActions.Interject,
        Toggle = cfg => cfg.Tank.EnableInterject,
    };

    public static readonly AbilityBehavior LowBlow = new()
    {
        Action = RoleActions.LowBlow,
        Toggle = cfg => cfg.Tank.EnableLowBlow,
    };

    public static readonly AbilityBehavior Provoke = new()
    {
        Action = RoleActions.Provoke,
    };

    public static readonly AbilityBehavior Shirk = new()
    {
        Action = RoleActions.Shirk,
    };
}
