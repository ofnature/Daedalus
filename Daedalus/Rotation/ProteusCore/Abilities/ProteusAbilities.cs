using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.ProteusCore.Abilities;

/// <summary>
/// Declarative <see cref="AbilityBehavior"/> for the Blue Mage kit. BLU spells that aren't SLOTTED
/// in the active set are rejected by the scheduler's dispatch-time status gate, so a push is only a
/// candidate — unslotted spells fall through to the next priority instead of stalling.
/// </summary>
public static class ProteusAbilities
{
    // --- Fillers ---
    public static readonly AbilityBehavior SonicBoom = new() { Action = BLUActions.SonicBoom };
    public static readonly AbilityBehavior WaterCannon = new() { Action = BLUActions.WaterCannon };
    public static readonly AbilityBehavior GoblinPunch = new() { Action = BLUActions.GoblinPunch };
    public static readonly AbilityBehavior Plaincracker = new() { Action = BLUActions.Plaincracker, Toggle = cfg => cfg.BlueMage.EnableAoERotation };

    // --- Nukes / DoT ---
    public static readonly AbilityBehavior TheRoseOfDestruction = new() { Action = BLUActions.TheRoseOfDestruction, Toggle = cfg => cfg.BlueMage.EnableRoseOfDestruction };
    public static readonly AbilityBehavior SongOfTorment = new() { Action = BLUActions.SongOfTorment, Toggle = cfg => cfg.BlueMage.EnableSongOfTorment };

    // --- Role / utility ---
    public static readonly AbilityBehavior AethericMimicry = new() { Action = BLUActions.AethericMimicry, Toggle = cfg => cfg.BlueMage.EnableMimicry };
    /// <summary>
    /// Manual/fleet mimicry requests (window buttons) — NO toggle: the Toggle gate re-fires at
    /// DISPATCH, so routing a manual request through the auto behavior with Auto Mimicry off
    /// pushed a candidate the dispatcher then silently rejected — the scan "saw" the target,
    /// nothing cast, the 4s grace blacklisted it (field report 2026-07-17, BLU→BLU DPS mimic).
    /// </summary>
    public static readonly AbilityBehavior AethericMimicryManual = new() { Action = BLUActions.AethericMimicry };
    public static readonly AbilityBehavior MightyGuard = new() { Action = BLUActions.MightyGuard, Toggle = cfg => cfg.BlueMage.EnableMightyGuard };
    public static readonly AbilityBehavior Diamondback = new() { Action = BLUActions.Diamondback, Toggle = cfg => cfg.BlueMage.EnableDiamondback };
    public static readonly AbilityBehavior WhiteWind = new() { Action = BLUActions.WhiteWind, Toggle = cfg => cfg.BlueMage.EnableWhiteWind };

    // --- Burst ---
    public static readonly AbilityBehavior MoonFlute = new() { Action = BLUActions.MoonFlute, Toggle = cfg => cfg.BlueMage.EnableMoonFlute };

    // --- DoTs / snapshot (loadout wave 2) ---
    public static readonly AbilityBehavior Bristle = new() { Action = BLUActions.Bristle, Toggle = cfg => cfg.BlueMage.EnableBristle };
    public static readonly AbilityBehavior BreathOfMagic = new() { Action = BLUActions.BreathOfMagic, Toggle = cfg => cfg.BlueMage.EnableBreathOfMagic };
    public static readonly AbilityBehavior MortalFlame = new() { Action = BLUActions.MortalFlame, Toggle = cfg => cfg.BlueMage.EnableMortalFlame };

    // --- Nukes / procs ---
    public static readonly AbilityBehavior MatraMagic = new() { Action = BLUActions.MatraMagic, Toggle = cfg => cfg.BlueMage.EnableMatraMagic };
    public static readonly AbilityBehavior ColdFog = new() { Action = BLUActions.ColdFog, Toggle = cfg => cfg.BlueMage.EnableColdFog };
    public static readonly AbilityBehavior WhiteDeath = new() { Action = BLUActions.WhiteDeath, Toggle = cfg => cfg.BlueMage.EnableColdFog, ProcBuff = BLUActions.StatusIds.TouchOfFrost };
    public static readonly AbilityBehavior BadBreath = new() { Action = BLUActions.BadBreath, Toggle = cfg => cfg.BlueMage.EnableBadBreath };

    // --- Freeze→shatter ---
    public static readonly AbilityBehavior TheRamsVoice = new() { Action = BLUActions.TheRamsVoice, Toggle = cfg => cfg.BlueMage.EnableFreezeShatter };
    public static readonly AbilityBehavior Ultravibration = new() { Action = BLUActions.Ultravibration, Toggle = cfg => cfg.BlueMage.EnableFreezeShatter };

    // --- oGCD weaves ---
    public static readonly AbilityBehavior FeatherRain = new() { Action = BLUActions.FeatherRain, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior GlassDance = new() { Action = BLUActions.GlassDance, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior BothEnds = new() { Action = BLUActions.BothEnds, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior Surpanakha = new() { Action = BLUActions.Surpanakha, Toggle = cfg => cfg.BlueMage.EnableSurpanakha, ChargeSource = 18323 };

    // --- Cheese / execute ---
    public static readonly AbilityBehavior Missile = new() { Action = BLUActions.Missile, Toggle = cfg => cfg.BlueMage.EnableMissileCheese };

    // --- Execute ---
    public static readonly AbilityBehavior FinalSting = new() { Action = BLUActions.FinalSting, Toggle = cfg => cfg.BlueMage.EnableFinalSting };
    /// <summary>The same cast under the FLEET opt-in (v3.4 orders) — separate from the Solo execute toggle.</summary>
    public static readonly AbilityBehavior FleetFinalSting = new() { Action = BLUActions.FinalSting, Toggle = cfg => cfg.BlueMage.EnableFleetSting };

    // --- Self buffs ---
    public static readonly AbilityBehavior BasicInstinct = new() { Action = BLUActions.BasicInstinct, Toggle = cfg => cfg.BlueMage.EnableBasicInstinct };
    public static readonly AbilityBehavior ToadOil = new() { Action = BLUActions.ToadOil, Toggle = cfg => cfg.BlueMage.EnableToadOil };

    // --- v3 coordination ---
    public static readonly AbilityBehavior Cactguard = new() { Action = BLUActions.Cactguard, Toggle = cfg => cfg.BlueMage.EnableCactguard };

    // --- Healer kit ---
    public static readonly AbilityBehavior PomCure = new() { Action = BLUActions.PomCure, Toggle = cfg => cfg.BlueMage.EnablePomCure };
    /// <summary>The BLU raise (raid audit 2026-07-18): healer-role kit, global Resurrection toggle.</summary>
    public static readonly AbilityBehavior AngelWhisper = new() { Action = BLUActions.AngelWhisper, Toggle = cfg => cfg.Resurrection.EnableRaise };
    public static readonly AbilityBehavior BluSwiftcast = new() { Action = RoleActions.Swiftcast };
    public static readonly AbilityBehavior Gobskin = new() { Action = BLUActions.Gobskin, Toggle = cfg => cfg.BlueMage.EnableGobskin };
    public static readonly AbilityBehavior Exuviation = new() { Action = BLUActions.Exuviation, Toggle = cfg => cfg.BlueMage.EnableExuviation };

    // ── Spellbook wave (2026-12-06) ─────────────────────────────────────────

    // oGCD weaves — the same toggle as Feather Rain / Glass Dance / Both Ends.
    public static readonly AbilityBehavior BeingMortal = new() { Action = BLUActions.BeingMortal, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior SeaShanty = new() { Action = BLUActions.SeaShanty, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior ShockStrike = new() { Action = BLUActions.ShockStrike, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior MountainBuster = new() { Action = BLUActions.MountainBuster, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior Quasar = new() { Action = BLUActions.Quasar, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior Nightbloom = new() { Action = BLUActions.Nightbloom, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior Eruption = new() { Action = BLUActions.Eruption, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds };
    public static readonly AbilityBehavior JKick = new() { Action = BLUActions.JKick, Toggle = cfg => cfg.BlueMage.EnableOffensiveOgcds && cfg.BlueMage.EnableJumpAttacks };
    public static readonly AbilityBehavior PhantomFlurry = new() { Action = BLUActions.PhantomFlurry, Toggle = cfg => cfg.BlueMage.EnablePhantomFlurry };
    public static readonly AbilityBehavior PhantomFlurryFinisher = new() { Action = BLUActions.PhantomFlurryFinisher, Toggle = cfg => cfg.BlueMage.EnablePhantomFlurry, ProcBuff = BLUActions.StatusIds.PhantomFlurry };

    // Physical burst.
    public static readonly AbilityBehavior Whistle = new() { Action = BLUActions.Whistle, Toggle = cfg => cfg.BlueMage.EnablePhysicalBurst };
    public static readonly AbilityBehavior Tingle = new() { Action = BLUActions.Tingle, Toggle = cfg => cfg.BlueMage.EnablePhysicalBurst };
    public static readonly AbilityBehavior TripleTrident = new() { Action = BLUActions.TripleTrident, Toggle = cfg => cfg.BlueMage.EnablePhysicalBurst };
    public static readonly AbilityBehavior WingedReprobation = new() { Action = BLUActions.WingedReprobation, Toggle = cfg => cfg.BlueMage.EnableWingedReprobation };
    /// <summary>The 440-potency cast under Winged Redemption (the plain 220p one rides the filler ladder).</summary>
    public static readonly AbilityBehavior ConvictionMarcatoRedeemed = new() { Action = BLUActions.ConvictionMarcato, Toggle = cfg => cfg.BlueMage.EnableWingedReprobation, ProcBuff = BLUActions.StatusIds.WingedRedemption };

    // Debuffs / MP / utility.
    public static readonly AbilityBehavior OffGuard = new() { Action = BLUActions.OffGuard, Toggle = cfg => cfg.BlueMage.EnableOffGuard };
    public static readonly AbilityBehavior PeculiarLight = new() { Action = BLUActions.PeculiarLight, Toggle = cfg => cfg.BlueMage.EnableOffGuard };
    public static readonly AbilityBehavior MagicHammer = new() { Action = BLUActions.MagicHammer, Toggle = cfg => cfg.BlueMage.EnableMpRecovery };
    public static readonly AbilityBehavior CandyCane = new() { Action = BLUActions.CandyCane, Toggle = cfg => cfg.BlueMage.EnableMpRecovery };
    public static readonly AbilityBehavior BloodDrain = new() { Action = BLUActions.BloodDrain, Toggle = cfg => cfg.BlueMage.EnableMpRecovery };
    public static readonly AbilityBehavior DivinationRune = new() { Action = BLUActions.DivinationRune, Toggle = cfg => cfg.BlueMage.EnableMpRecovery };
    public static readonly AbilityBehavior FlyingSardine = new() { Action = BLUActions.FlyingSardine, Toggle = cfg => cfg.BlueMage.EnableSardineInterrupt };
    public static readonly AbilityBehavior ThousandNeedles = new() { Action = BLUActions.ThousandNeedles, Toggle = cfg => cfg.BlueMage.EnableThousandNeedles };
    public static readonly AbilityBehavior RevengeBlast = new() { Action = BLUActions.RevengeBlast, Toggle = cfg => cfg.BlueMage.EnableSpellbookFillers };
    public static readonly AbilityBehavior WildRage = new() { Action = BLUActions.WildRage, Toggle = cfg => cfg.BlueMage.EnableWildRage };
    public static readonly AbilityBehavior HydroPull = new() { Action = BLUActions.HydroPull, Toggle = cfg => cfg.BlueMage.EnableFreezeShatter };
    public static readonly AbilityBehavior AetherialSpark = new() { Action = BLUActions.AetherialSpark, Toggle = cfg => cfg.BlueMage.EnableSongOfTorment };

    // Tank kit.
    public static readonly AbilityBehavior Devour = new() { Action = BLUActions.Devour, Toggle = cfg => cfg.BlueMage.EnableDevour };
    public static readonly AbilityBehavior DragonForce = new() { Action = BLUActions.DragonForce, Toggle = cfg => cfg.BlueMage.EnableDragonForce };
    public static readonly AbilityBehavior ChelonianGate = new() { Action = BLUActions.ChelonianGate, Toggle = cfg => cfg.BlueMage.EnableChelonianGate };
    public static readonly AbilityBehavior DivineCataract = new() { Action = BLUActions.DivineCataract, Toggle = cfg => cfg.BlueMage.EnableChelonianGate, ProcBuff = BLUActions.StatusIds.AuspiciousTrance };
    public static readonly AbilityBehavior ForceField = new() { Action = BLUActions.ForceField, Toggle = cfg => cfg.BlueMage.EnableForceField };
    public static readonly AbilityBehavior Schiltron = new() { Action = BLUActions.Schiltron, Toggle = cfg => cfg.BlueMage.EnableCounterSpells };
    public static readonly AbilityBehavior IceSpikes = new() { Action = BLUActions.IceSpikes, Toggle = cfg => cfg.BlueMage.EnableCounterSpells };
    public static readonly AbilityBehavior VeilOfTheWhorl = new() { Action = BLUActions.VeilOfTheWhorl, Toggle = cfg => cfg.BlueMage.EnableCounterSpells };

    // Healer kit.
    public static readonly AbilityBehavior StotramHeal = new() { Action = BLUActions.Stotram, Toggle = cfg => cfg.BlueMage.EnableStotram };
    public static readonly AbilityBehavior AngelsSnack = new() { Action = BLUActions.AngelsSnack, Toggle = cfg => cfg.BlueMage.EnableAngelsSnack };
    public static readonly AbilityBehavior Rehydration = new() { Action = BLUActions.Rehydration, Toggle = cfg => cfg.BlueMage.EnableRehydration };
}
