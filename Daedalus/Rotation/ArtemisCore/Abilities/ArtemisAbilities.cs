using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.ArtemisCore.Abilities;

/// <summary>Every action the Beastmaster rotation fires. Beastmaster has no role actions; Battlehorns are left to the player.</summary>
public static class ArtemisAbilities
{
    public static readonly AbilityBehavior SmashAxe = new() { Action = BSTActions.SmashAxe };
    public static readonly AbilityBehavior AxebladeBite = new() { Action = BSTActions.AxebladeBite };
    public static readonly AbilityBehavior Shieldsplitter = new() { Action = BSTActions.Shieldsplitter };

    // Instinctual skills are weaponskills that do not consume the GCD, so they weave.
    public static readonly AbilityBehavior AvalancheAxe = new()
        { Action = BSTActions.AvalancheAxe, Toggle = cfg => cfg.Beastmaster.EnableInstinctualSkills };
    public static readonly AbilityBehavior MistralAxe = new()
        { Action = BSTActions.MistralAxe, Toggle = cfg => cfg.Beastmaster.EnableInstinctualSkills };
    public static readonly AbilityBehavior SpinningAxe = new()
        { Action = BSTActions.SpinningAxe, Toggle = cfg => cfg.Beastmaster.EnableInstinctualSkills };
    public static readonly AbilityBehavior GaleAxe = new()
        { Action = BSTActions.GaleAxe, Toggle = cfg => cfg.Beastmaster.EnableInstinctualSkills };

    public static readonly AbilityBehavior Trick = new()
        { Action = BSTActions.Trick, Toggle = cfg => cfg.Beastmaster.EnableTrick };
    public static readonly AbilityBehavior PartingBlow = new()
        { Action = BSTActions.PartingBlow, Toggle = cfg => cfg.Beastmaster.EnablePartingBlow };

    /// <summary>Parting Blow to retreat a falling familiar on a Crucible board; behind the Crucible toggle, not EnablePartingBlow.</summary>
    public static readonly AbilityBehavior PartingBlowRetreat = new()
        { Action = BSTActions.PartingBlow, Toggle = cfg => cfg.Beastmaster.CruciblePartingBlowWhenFalling };
    /// <summary>Parting Blow sent by the Crucible rules (bunched adds, cycling the Wespe out); behind the Crucible toggle.</summary>
    public static readonly AbilityBehavior CruciblePartingBlow = new()
        { Action = BSTActions.PartingBlow, Toggle = cfg => cfg.Beastmaster.CruciblePartingBlowWhenFalling };
    public static readonly AbilityBehavior TemperedRelease = new()
        { Action = BSTActions.TemperedRelease, Toggle = cfg => cfg.Beastmaster.EnableTemperedRelease };

    public static readonly AbilityBehavior Rally = new()
        { Action = BSTActions.Rally, Toggle = cfg => cfg.Beastmaster.EnableRally };
    public static readonly AbilityBehavior RallyingCheer = new()
        { Action = BSTActions.RallyingCheer, Toggle = cfg => cfg.Beastmaster.EnableRally };
    public static readonly AbilityBehavior ShieldCharge = new()
        { Action = BSTActions.ShieldCharge, Toggle = cfg => cfg.Beastmaster.EnableShieldCharge };
    public static readonly AbilityBehavior Borrow = new()
        { Action = BSTActions.Borrow, Toggle = cfg => cfg.Beastmaster.EnableBorrow };

    public static readonly AbilityBehavior Snarl = new()
        { Action = BSTActions.Snarl, Toggle = cfg => cfg.Beastmaster.EnableSnarl };
    public static readonly AbilityBehavior Challenge = new()
        { Action = BSTActions.Challenge, Toggle = cfg => cfg.Beastmaster.EnableChallenge };

    // Beast Mode is sent by its base id: the usable action is whatever the game substituted, and the module
    // has already checked that one.
    public static readonly AbilityBehavior BeastMode = new()
    {
        Action = BSTActions.BeastMode, Toggle = cfg => cfg.Beastmaster.EnableBorrow,
        ReplacementBaseId = BSTActions.BeastMode.ActionId,
    };
    public static readonly AbilityBehavior BeastModeAtEnemy = new()
    {
        Action = BSTActions.BeastModeAtEnemy, Toggle = cfg => cfg.Beastmaster.EnableBorrow,
        ReplacementBaseId = BSTActions.BeastMode.ActionId,
    };
    public static readonly AbilityBehavior BeastModeRanged = new()
    {
        Action = BSTActions.BeastModeRanged, Toggle = cfg => cfg.Beastmaster.EnableBorrow,
        ReplacementBaseId = BSTActions.BeastMode.ActionId,
    };

    public static readonly AbilityBehavior Capture = new()
        { Action = BSTActions.Capture, Toggle = cfg => cfg.Beastmaster.EnableAutoCapture };

    /// <summary>The instinctual behavior carrying an affinity, or null.</summary>
    public static AbilityBehavior? InstinctualFor(InstinctAffinity affinity) => affinity switch
    {
        InstinctAffinity.Volant => GaleAxe,
        InstinctAffinity.Rampant => AvalancheAxe,
        InstinctAffinity.Durant => MistralAxe,
        InstinctAffinity.Eldritch => SpinningAxe,
        _ => null,
    };
}
