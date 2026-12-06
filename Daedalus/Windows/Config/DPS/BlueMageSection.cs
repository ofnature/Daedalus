using System;
using Daedalus.Config.DPS;

namespace Daedalus.Windows.Config.DPS;

/// <summary>
/// Renders the Blue Mage (Proteus) settings section. The role dropdown is the centerpiece:
/// it selects the module set AND which archetype Aetheric Mimicry copies.
/// </summary>
public sealed class BlueMageSection
{
    /// <summary>Live party size for the Solo-role lock (set by Plugin; null = unknown, allow).</summary>
    public static Func<int>? PartySizeSource;

    private readonly Configuration config;
    private readonly Action save;
    private DateTime soloBlockedAtUtc = DateTime.MinValue;

    public BlueMageSection(Configuration config, Action save)
    {
        this.config = config;
        this.save = save;
    }

    public void Draw()
    {
        ConfigUIHelpers.JobHeader("Blue Mage", "Proteus", ConfigUIHelpers.BlackMageColor);

        if (ConfigUIHelpers.SectionHeader("Role", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            var role = config.BlueMage.Role;
            var partySize = PartySizeSource?.Invoke() ?? 0;
            if (ConfigUIHelpers.EnumCombo("Role", ref role,
                "What you're playing as. Drives the rotation (tank stance/mitigation, healer thresholds, DPS filler) AND which archetype Aetheric Mimicry copies. SOLO = overworld/farm mode: Basic Instinct first, then Mighty Guard on top (BI cancels its damage penalty), DPS mimicry, White Wind + Diamondback self-sustain. Solo is locked while in a party (Basic Instinct requires being partyless).", save))
            {
                if (role == BluRole.Solo && partySize > 0)
                {
                    // Solo in a party is nonsense (the game refuses Basic Instinct) — reject the
                    // selection instead of arming a mode that silently can't work.
                    soloBlockedAtUtc = DateTime.UtcNow;
                }
                else
                {
                    // EnumCombo saves before this assignment lands — save again so the rotation-
                    // facing config copy picks up the new role immediately (Toggle ordering trap).
                    config.BlueMage.Role = role;
                    save();
                }
            }

            if ((DateTime.UtcNow - soloBlockedAtUtc).TotalSeconds < 4)
                ConfigUIHelpers.WarningText("Solo requires being OUT of party — leave the party first.");

            ConfigUIHelpers.Toggle(
                "Auto Aetheric Mimicry",
                () => config.BlueMage.EnableMimicry,
                v => config.BlueMage.EnableMimicry = v,
                "Scan the party (players and Trust NPCs), then the surrounding AREA, for someone matching your role and copy them automatically. Turn OFF to control mimicry entirely from the BLU Mimicry window's role buttons instead.", save);

            ConfigUIHelpers.Toggle(
                "Mimicry window on BLU",
                () => config.BlueMage.ShowMimicryWindowOnBlu,
                v => config.BlueMage.ShowMimicryWindowOnBlu = v,
                "Pop the BLU Mimicry window (Mimic Tank/DPS/Healer buttons + Remove) whenever you switch to Blue Mage.", save);

            ConfigUIHelpers.Toggle(
                "Auto-load role loadout",
                () => config.BlueMage.AutoApplyRoleLoadout,
                v => config.BlueMage.AutoApplyRoleLoadout = v,
                "When the Role dropdown changes (out of combat, outside duties), REPLACE the active spell set with the Blue Academy reference loadout for that role — learned spells only. WARNING: this overwrites any hand-built loadout. Manual per-role Apply buttons live in the Missing window.", save);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("Tank", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Mighty Guard",
                () => config.BlueMage.EnableMightyGuard,
                v => config.BlueMage.EnableMightyGuard = v,
                "Maintain the tank stance while Role = Tank, or in SOLO role once Basic Instinct is up (BI cancels the -40% damage penalty). Dropped automatically when leaving those roles.", save);

            ConfigUIHelpers.Toggle(
                "Diamondback",
                () => config.BlueMage.EnableDiamondback,
                v => config.BlueMage.EnableDiamondback = v,
                "Emergency ~90% mitigation below the HP threshold (tank role). Locks all actions for its duration.", save);

            config.BlueMage.DiamondbackHpPercent = ConfigUIHelpers.IntSlider(
                "Diamondback HP %",
                config.BlueMage.DiamondbackHpPercent, 10, 90,
                "HP% at or below which Diamondback fires.", save,
                v => config.BlueMage.DiamondbackHpPercent = v);

            ConfigUIHelpers.Toggle(
                "Dragon Force",
                () => config.BlueMage.EnableDragonForce,
                v => config.BlueMage.EnableDragonForce = v,
                "20% mitigation for 15s (40% with the tank mimicry) into a forecast tankbuster or at low HP. Tank and solo role. Shares its recast with Matra Magic and Angel's Snack, so a tank that slots it keeps the recast for it.", save);

            ConfigUIHelpers.Toggle(
                "Chelonian Gate",
                () => config.BlueMage.EnableChelonianGate,
                v => config.BlueMage.EnableChelonianGate = v,
                "Tank role only, and only right before a forecast tankbuster: 20% mitigation that holds every other action for up to 10s, then Divine Cataract once enough damage has been taken.", save);

            ConfigUIHelpers.Toggle(
                "Force Field",
                () => config.BlueMage.EnableForceField,
                v => config.BlueMage.EnableForceField = v,
                "Low-HP button: a random physical or magical damage shield for 10s. Tank and solo role.", save);

            ConfigUIHelpers.Toggle(
                "Counter spells",
                () => config.BlueMage.EnableCounterSpells,
                v => config.BlueMage.EnableCounterSpells = v,
                "Schiltron (else Ice Spikes, else Veil of the Whorl) while three or more enemies are on you. Tank and solo role.", save);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("Survival", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Basic Instinct (solo, duty only)",
                () => config.BlueMage.EnableBasicInstinct,
                v => config.BlueMage.EnableBasicInstinct = v,
                "+100% damage while alone INSIDE a duty (the game refuses it in the open world). The unsynced-dungeon-farming multiplier — goes up automatically on zone-in with the Solo role, and Mighty Guard follows it.", save);

            ConfigUIHelpers.Toggle(
                "Toad Oil",
                () => config.BlueMage.EnableToadOil,
                v => config.BlueMage.EnableToadOil = v,
                "+20% evasion for 180s. Maintained in tank role and while solo.", save);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("Healing", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "White Wind",
                () => config.BlueMage.EnableWhiteWind,
                v => config.BlueMage.EnableWhiteWind = v,
                "Party heal (healer role: 2+ injured below threshold) and tank self-sustain. Heals scale with YOUR current HP, so it's skipped when you're nearly dead.", save);

            config.BlueMage.WhiteWindHpPercent = ConfigUIHelpers.IntSlider(
                "White Wind HP %",
                config.BlueMage.WhiteWindHpPercent, 20, 90,
                "HP% at or below which White Wind is considered.", save,
                v => config.BlueMage.WhiteWindHpPercent = v);

            ConfigUIHelpers.Toggle(
                "Pom Cure",
                () => config.BlueMage.EnablePomCure,
                v => config.BlueMage.EnablePomCure = v,
                "Single-target heal on the most injured ally (healer role). Requires the healer mimicry — it's a 100-potency joke without it.", save);

            config.BlueMage.PomCureHpPercent = ConfigUIHelpers.IntSlider(
                "Pom Cure HP %",
                config.BlueMage.PomCureHpPercent, 20, 90,
                "HP% at or below which Pom Cure is cast.", save,
                v => config.BlueMage.PomCureHpPercent = v);

            ConfigUIHelpers.Toggle(
                "Gobskin",
                () => config.BlueMage.EnableGobskin,
                v => config.BlueMage.EnableGobskin = v,
                "Party barrier (20y) kept rolling while allies are injured (healer role). Does not stack with SCH/SGE shields.", save);

            ConfigUIHelpers.Toggle(
                "Exuviation (cleanse)",
                () => config.BlueMage.EnableExuviation,
                v => config.BlueMage.EnableExuviation = v,
                "The BLU esuna: heals and removes one debuff from party members within 6y of you (healer role).", save);

            ConfigUIHelpers.Toggle(
                "Angel's Snack",
                () => config.BlueMage.EnableAngelsSnack,
                v => config.BlueMage.EnableAngelsSnack = v,
                "Party heal on a 120s recast (healer role, two or more injured). Shares its recast with Matra Magic and Dragon Force, so a healer that slots it keeps the recast for it.", save);

            ConfigUIHelpers.Toggle(
                "Stotram (heal)",
                () => config.BlueMage.EnableStotram,
                v => config.BlueMage.EnableStotram = v,
                "With the healer mimicry Stotram is a no-cooldown party heal: used when two or more are injured. Without the mimicry it is an attack and is used as one.", save);

            ConfigUIHelpers.Toggle(
                "Rehydration",
                () => config.BlueMage.EnableRehydration,
                v => config.BlueMage.EnableRehydration = v,
                "5s self heal below 40% HP, any role. Only when White Wind is not slotted.", save);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("Damage", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Song of Torment (DoT)",
                () => config.BlueMage.EnableSongOfTorment,
                v => config.BlueMage.EnableSongOfTorment = v,
                "Maintain the 30s Bleeding DoT.", save);

            ConfigUIHelpers.Toggle(
                "Breath of Magic (DoT)",
                () => config.BlueMage.EnableBreathOfMagic,
                v => config.BlueMage.EnableBreathOfMagic = v,
                "Maintain the 60s Breath of Magic DoT (the strongest DoT in the kit).", save);

            ConfigUIHelpers.Toggle(
                "Mortal Flame",
                () => config.BlueMage.EnableMortalFlame,
                v => config.BlueMage.EnableMortalFlame = v,
                "INFINITE DoT, cast exactly once per target (recasting replaces the snapshot).", save);

            ConfigUIHelpers.Toggle(
                "Bristle snapshot",
                () => config.BlueMage.EnableBristle,
                v => config.BlueMage.EnableBristle = v,
                "Cast Bristle (+50%) right before Breath of Magic / Mortal Flame so the whole DoT ticks harder.", save);

            ConfigUIHelpers.Toggle(
                "The Rose of Destruction",
                () => config.BlueMage.EnableRoseOfDestruction,
                v => config.BlueMage.EnableRoseOfDestruction = v,
                "30s-cooldown single-target nuke, used on cooldown.", save);

            ConfigUIHelpers.Toggle(
                "Matra Magic",
                () => config.BlueMage.EnableMatraMagic,
                v => config.BlueMage.EnableMatraMagic = v,
                "120s-cooldown single-target nuke, used on cooldown.", save);

            ConfigUIHelpers.Toggle(
                "Offensive oGCDs",
                () => config.BlueMage.EnableOffensiveOgcds,
                v => config.BlueMage.EnableOffensiveOgcds = v,
                "Weave Feather Rain, Glass Dance and Both Ends off cooldown.", save);

            ConfigUIHelpers.Toggle(
                "Surpanakha",
                () => config.BlueMage.EnableSurpanakha,
                v => config.BlueMage.EnableSurpanakha = v,
                "Dump all 4 charges back-to-back (each press buffs the next; anything in between drops the stack).", save);

            ConfigUIHelpers.Toggle(
                "Cold Fog / White Death",
                () => config.BlueMage.EnableColdFog,
                v => config.BlueMage.EnableColdFog = v,
                "Cast Cold Fog when something is about to hit you; getting hit unlocks 15s of instant 400-potency White Death spam.", save);

            ConfigUIHelpers.Toggle(
                "Missile cheese (death-vulnerable bosses)",
                () => config.BlueMage.EnableMissileCheese,
                v => config.BlueMage.EnableMissileCheese = v,
                "In duties, chain Missile (50% of CURRENT HP per cast) on big targets until the HP floor. Unknown bosses get ONE probe cast — the outcome feeds the Death-Immunity Ledger (BLU window), which permanently remembers who's immune.", save);

            config.BlueMage.MissileHpFloorPercent = ConfigUIHelpers.IntSlider(
                "Missile HP Floor %",
                config.BlueMage.MissileHpFloorPercent, 10, 60,
                "Stop missiling below this target HP% — the normal rotation finishes faster there.", save,
                v => config.BlueMage.MissileHpFloorPercent = v);

            config.BlueMage.MissileMinTargetMaxHp = ConfigUIHelpers.IntSlider(
                "Missile Min Target Max HP",
                config.BlueMage.MissileMinTargetMaxHp, 10_000, 1_000_000,
                "Only consider targets at/above this max HP (bosses, not trash).", save,
                v => config.BlueMage.MissileMinTargetMaxHp = v);

            ConfigUIHelpers.Toggle(
                "Moon Flute burst window",
                () => config.BlueMage.EnableMoonFlute,
                v => config.BlueMage.EnableMoonFlute = v,
                "+50% damage for 15s, then 15s of TOTAL action lockout (Waning Nocturne). Fires only when every slotted big cooldown (Matra, Rose, Both Ends, Glass Dance, Feather Rain, Surpanakha ×4) is ready and the fight will outlast the window. DoTs are re-snapshotted buffed inside it.", save);

            config.BlueMage.MoonFluteMinTtkSeconds = ConfigUIHelpers.IntSlider(
                "Moon Flute Min TTK (s)",
                config.BlueMage.MoonFluteMinTtkSeconds, 0, 120,
                "Hold the Flute when the pack is estimated to die within this many seconds (0 = no hold).", save,
                v => config.BlueMage.MoonFluteMinTtkSeconds = v);

            ConfigUIHelpers.Toggle(
                "Sync Moon Flute with party (multi-BLU)",
                () => config.BlueMage.SyncMoonFluteWithParty,
                v => config.BlueMage.SyncMoonFluteWithParty = v,
                "With 2+ BLU toons on the LAN bus, every toon announces readiness and Flutes on the shared burst signal (same tick fleet-wide). In T13 the fleet splits into two groups 30s apart so half the party is never locked in Waning at a Gigaflare push. No effect solo.", save);

            ConfigUIHelpers.Toggle(
                "Cactguard the tank (BossMod busters)",
                () => config.BlueMage.EnableCactguard,
                v => config.BlueMage.EnableCactguard = v,
                "When BossMod forecasts a tankbuster within 5s, cast Cactguard on the party tank (5% damage down, 15% if you carry tank mimicry). One designated caster per multi-BLU fleet; the tank-role toon never casts it.", save);

            ConfigUIHelpers.Toggle(
                "Final Sting (SOLO execute)",
                () => config.BlueMage.EnableFinalSting,
                v => config.BlueMage.EnableFinalSting = v,
                "~2000 potency that KILLS YOUR CHARACTER and locks itself out for 10 minutes. Solo role only, fires on the LAST engaged enemy at/below the HP threshold. For finishing tough solo targets — leave OFF for farm loops.", save);

            ConfigUIHelpers.Toggle(
                "Join fleet Final Sting orders (multi-BLU)",
                () => config.BlueMage.EnableFleetSting,
                v => config.BlueMage.EnableFleetSting = v,
                "Opt this toon into coordinated fleet stings (the LAN window's FLEET STING button, plus the auto trigger in Coil T5/T9 below the fight's HP threshold). Stingers execute 3s apart in a deterministic order; each sting KILLS its caster; a healer-mimic is always held back for raises. Tank-role toons never sting.", save);

            config.BlueMage.FleetStingSafetyPercent = ConfigUIHelpers.IntSlider(
                "Fleet sting safety (%)",
                config.BlueMage.FleetStingSafetyPercent, 10, 100,
                "Over-provisioning for the stinger count: needed = boss HP ÷ (estimated sting × this). Lower = more stingers planned (safer kill, more deaths). Uses the Final Sting Calculator's calibration; uncalibrated fleets plan every opted-in toon.", save,
                v => config.BlueMage.FleetStingSafetyPercent = v);

            config.BlueMage.FinalStingTargetHpPercent = ConfigUIHelpers.IntSlider(
                "Final Sting Target HP %",
                config.BlueMage.FinalStingTargetHpPercent, 5, 50,
                "Target HP% at or below which Final Sting fires.", save,
                v => config.BlueMage.FinalStingTargetHpPercent = v);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("AoE", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Freeze → Shatter",
                () => config.BlueMage.EnableFreezeShatter,
                v => config.BlueMage.EnableFreezeShatter = v,
                "The Ram's Voice (Deep Freeze) → Ultravibration: instantly KILLS every frozen enemy around you. All other damage is held between the freeze and the shatter (damage breaks the freeze). Freeze-immune packs are detected and skipped.", save);

            config.BlueMage.UltravibrationMinTargets = ConfigUIHelpers.IntSlider(
                "Freeze → Shatter Min Targets",
                config.BlueMage.UltravibrationMinTargets, 1, 8,
                "Enemies within the 6y freeze radius before the combo starts.", save,
                v => config.BlueMage.UltravibrationMinTargets = v);

            ConfigUIHelpers.Toggle(
                "Bad Breath",
                () => config.BlueMage.EnableBadBreath,
                v => config.BlueMage.EnableBadBreath = v,
                "Once per pack: 8y cone with Slow, Blind, Paralysis, Poison and damage-down on everything it hits.", save);

            ConfigUIHelpers.Toggle(
                "AoE Rotation (Plaincracker)",
                () => config.BlueMage.EnableAoERotation,
                v => config.BlueMage.EnableAoERotation = v,
                "6-yalm self-centered AoE — only fires when enough enemies are around YOU (never counts a distant pack).", save);

            config.BlueMage.AoEMinTargets = ConfigUIHelpers.IntSlider(
                "AoE Min Targets",
                config.BlueMage.AoEMinTargets, 2, 8,
                "Enemies within 6y of you before AoE replaces the single-target filler.", save,
                v => config.BlueMage.AoEMinTargets = v);

            ConfigUIHelpers.EndIndent();
        }

        if (ConfigUIHelpers.SectionHeader("Spellbook", "BLU"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Other damage spells",
                () => config.BlueMage.EnableSpellbookFillers,
                v => config.BlueMage.EnableSpellbookFillers = v,
                "Any other slotted damage spell is cast when it beats the usual filler for the enemies in reach (and carries the rotation when Sonic Boom and Water Cannon are not slotted). Knockbacks, sleeps and instant-death spells are never used.", save);

            ConfigUIHelpers.Toggle(
                "1000 Needles",
                () => config.BlueMage.EnableThousandNeedles,
                v => config.BlueMage.EnableThousandNeedles = v,
                "Fixed 1,000 damage split between every enemy within 4y of you. Cast only when your target's share kills it, and only on an enemy still above half health — the cast is 6s.", save);

            ConfigUIHelpers.Toggle(
                "Whistle → Tingle → Triple Trident",
                () => config.BlueMage.EnablePhysicalBurst,
                v => config.BlueMage.EnablePhysicalBurst = v,
                "Sets up Triple Trident with both buffs. Every other physical spell waits while either buff is up, because the next physical cast eats them.", save);

            ConfigUIHelpers.Toggle(
                "Winged Reprobation",
                () => config.BlueMage.EnableWingedReprobation,
                v => config.BlueMage.EnableWingedReprobation = v,
                "Chains the four casts, then spends Winged Redemption on Conviction Marcato.", save);

            ConfigUIHelpers.Toggle(
                "Phantom Flurry",
                () => config.BlueMage.EnablePhantomFlurry,
                v => config.BlueMage.EnablePhantomFlurry = v,
                "5s channel in front of you; nothing else is cast until it ends, and the finisher is pressed at the end. With Moon Flute slotted it is saved for the last seconds of the window.", save);

            ConfigUIHelpers.Toggle(
                "Jump attacks",
                () => config.BlueMage.EnableJumpAttacks,
                v => config.BlueMage.EnableJumpAttacks = v,
                "J Kick and Flying Frenzy leap onto the target. Used only from within 8y; the landing spot is not checked for hazards. Off = never jump.", save);

            ConfigUIHelpers.Toggle(
                "Off-guard / Peculiar Light",
                () => config.BlueMage.EnableOffGuard,
                v => config.BlueMage.EnableOffGuard = v,
                "+5% damage taken on the target. Cast in a party of four or more, or inside your own Moon Flute window, and never on something about to die.", save);

            ConfigUIHelpers.Toggle(
                "MP recovery",
                () => config.BlueMage.EnableMpRecovery,
                v => config.BlueMage.EnableMpRecovery = v,
                "Magic Hammer / Candy Cane on cooldown once the refund fits, and Blood Drain / Divination Rune in place of the filler when MP is low.", save);

            config.BlueMage.MpRecoveryPercent = ConfigUIHelpers.IntSlider(
                "Low MP %",
                config.BlueMage.MpRecoveryPercent, 5, 80,
                "MP% at or below which Blood Drain / Divination Rune replace the filler.", save,
                v => config.BlueMage.MpRecoveryPercent = v);

            ConfigUIHelpers.Toggle(
                "Flying Sardine (interrupt)",
                () => config.BlueMage.EnableSardineInterrupt,
                v => config.BlueMage.EnableSardineInterrupt = v,
                "Interrupts your target's cast when the cast can be interrupted.", save);

            ConfigUIHelpers.Toggle(
                "Devour",
                () => config.BlueMage.EnableDevour,
                v => config.BlueMage.EnableDevour = v,
                "On cooldown in melee reach: damage, a heal for the damage dealt, and +20% max HP.", save);

            ConfigUIHelpers.Toggle(
                "Wild Rage (costs half your HP)",
                () => config.BlueMage.EnableWildRage,
                v => config.BlueMage.EnableWildRage = v,
                "Off by default. 500 potency around you for HALF your max HP: only in a party, above 80% HP, with two or more enemies in reach.", save);

            ConfigUIHelpers.EndIndent();
        }
    }
}
