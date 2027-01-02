using Daedalus.Services.Content;

namespace Daedalus.Config;

public enum ConfigurationPreset
{
    Custom,

    Raid,

    Dungeon,

    Casual,

    Conservative,

    Balanced,

    Aggressive,

    Proactive
}

public enum JobRole
{
    Healer,
    Tank,
    MeleeDps,
    RangedDps,
    CasterDps
}

/// <summary>Presets change behaviour settings and leave spell toggles and targeting alone.</summary>
public static class ConfigurationPresets
{
    /// <summary>Null for a non-combat job.</summary>
    public static JobRole? GetJobRole(uint jobId) => jobId switch
    {
        // Healers: WHM (24), SCH (28), AST (33), SGE (40)
        24 or 28 or 33 or 40 => JobRole.Healer,
        // Tanks: PLD (19), WAR (21), DRK (32), GNB (37)
        19 or 21 or 32 or 37 => JobRole.Tank,
        // Melee DPS: MNK (20), DRG (22), NIN (30), SAM (34), RPR (39), VPR (41)
        20 or 22 or 30 or 34 or 39 or 41 => JobRole.MeleeDps,
        // Ranged Physical: BRD (23), MCH (31), DNC (38)
        23 or 31 or 38 => JobRole.RangedDps,
        // Casters: BLM (25), SMN (27), RDM (35), PCT (42)
        25 or 27 or 35 or 42 => JobRole.CasterDps,
        _ => null
    };

    public static string GetDescription(ConfigurationPreset preset) => preset switch
    {
        ConfigurationPreset.Raid => "Balanced healing/DPS for 8-player raids. Co-healer aware, proactive cooldowns.",
        ConfigurationPreset.Dungeon => "Aggressive DPS for 4-player dungeons. Solo healer mode, reactive healing.",
        ConfigurationPreset.Casual => "Safe mode for easy content. Conservative thresholds, healing priority.",
        ConfigurationPreset.Conservative => "Safety first. Higher thresholds, defensive priority, resource reserves.",
        ConfigurationPreset.Balanced => "Middle-ground settings. Suitable for most content.",
        ConfigurationPreset.Aggressive => "DPS maximization. Lower thresholds, offensive priority, no reserves.",
        ConfigurationPreset.Proactive => "Timeline-aware. Pre-emptive abilities, burst window coordination.",
        _ => "Custom settings. Manually configured."
    };

    /// <summary>Leaves spell toggles, targeting, debug and calibration settings alone.</summary>
    public static void ApplyPreset(Configuration config, ConfigurationPreset preset, JobRole? currentRole = null)
    {
        if (preset == ConfigurationPreset.Custom)
            return;

        switch (preset)
        {
            case ConfigurationPreset.Raid:
                ApplyDutyProfile(config, EffectiveDutyProfile.Raid);
                break;
            case ConfigurationPreset.Dungeon:
                ApplyDutyProfile(config, EffectiveDutyProfile.Dungeon);
                break;
            case ConfigurationPreset.Casual:
                ApplyCasualPreset(config);
                break;
            case ConfigurationPreset.Conservative:
                ApplyConservativePreset(config, currentRole);
                break;
            case ConfigurationPreset.Balanced:
                ApplyBalancedPreset(config, currentRole);
                break;
            case ConfigurationPreset.Aggressive:
                ApplyAggressivePreset(config, currentRole);
                break;
            case ConfigurationPreset.Proactive:
                ApplyProactivePreset(config, currentRole);
                break;
        }

        config.ActivePreset = preset;
    }

    /// <summary>
    /// Tuning for auto-detected content. Runs on every zone change and settings save into the copy the rotations
    /// read, so whatever it sets overrules the user's saved value unseen. It must not touch resurrection settings,
    /// which have their own toggle, overlay button and chat command.
    /// </summary>
    public static void ApplyDutyProfile(Configuration config, EffectiveDutyProfile profile, JobRole? currentRole = null)
    {
        switch (profile)
        {
            case EffectiveDutyProfile.Dungeon:
                ApplyDungeonDutyProfile(config);
                break;
            case EffectiveDutyProfile.Trial:
                ApplyTrialDutyProfile(config);
                break;
            case EffectiveDutyProfile.Raid:
                ApplyRaidDutyProfile(config);
                break;
            case EffectiveDutyProfile.HighEndRaid:
                ApplyRaidDutyProfile(config);
                ApplyProactivePreset(config, currentRole);
                break;
        }
    }

    public static void ApplyRaidDutyProfile(Configuration config)
    {
        config.Damage.DpsPriority = DpsPriorityMode.Balanced;
        config.MovementTolerance = 0.1f;

        config.Healing.EnableCoHealerAwareness = true;
        config.Healing.EnableMechanicAwareness = true;
        config.Healing.EnablePreemptiveHealing = true;
        config.Healing.BenedictionEmergencyThreshold = 0.25f;
        config.Healing.OgcdEmergencyThreshold = 0.45f;
        config.Healing.GcdEmergencyThreshold = 0.35f;
        config.Healing.AoEHealMinTargets = 3;
        config.Healing.AoEHealHpThreshold = 0.85f;
        config.Healing.LilyStrategy = LilyGenerationStrategy.Balanced;
        config.Healing.TriagePreset = TriagePreset.ShieldAware;

        config.Defensive.EnableProactiveCooldowns = true;
        config.Defensive.UseDynamicDefensiveThresholds = true;
        config.Defensive.DefensiveCooldownThreshold = 0.75f;

        // Resurrection is not touched here: see ApplyDutyProfile.

        config.Damage.AoEDamageMinTargets = 3;

        config.Scholar.AetherflowStrategy = AetherflowUsageStrategy.Balanced;
        config.Scholar.AetherflowReserve = 1;
        config.Scholar.EnableEnergyDrain = true;

        config.Astrologian.CardStrategy = CardPlayStrategy.DpsFocused;
        config.Astrologian.MinorArcanaStrategy = MinorArcanaUsageStrategy.EmergencyOnly;

        config.Sage.AddersgallReserve = 1;
        config.Sage.PreventAddersgallCap = true;
    }

    public static void ApplyTrialDutyProfile(Configuration config)
    {
        ApplyRaidDutyProfile(config);
        config.Healing.EnablePreemptiveHealing = false;
    }

    public static void ApplyDungeonDutyProfile(Configuration config)
    {
        config.Damage.DpsPriority = DpsPriorityMode.DpsFirst;
        config.MovementTolerance = 0.05f;

        config.Healing.EnableCoHealerAwareness = false;
        config.Healing.EnableMechanicAwareness = false;
        config.Healing.EnablePreemptiveHealing = false;
        config.Healing.BenedictionEmergencyThreshold = 0.35f;
        config.Healing.OgcdEmergencyThreshold = 0.55f;
        config.Healing.GcdEmergencyThreshold = 0.45f;
        config.Healing.AoEHealMinTargets = 2;
        config.Healing.AoEHealHpThreshold = 0.90f;
        config.Healing.LilyStrategy = LilyGenerationStrategy.Aggressive;
        config.Healing.TriagePreset = TriagePreset.Balanced;

        config.Defensive.EnableProactiveCooldowns = false;
        config.Defensive.UseDynamicDefensiveThresholds = false;
        config.Defensive.DefensiveCooldownThreshold = 0.85f;

        // Resurrection is not touched here: see ApplyDutyProfile.

        // WHM stays at 2 targets: Holy's stun is worth the small potency loss on trash (300 vs 340 at 2 targets).
        config.Damage.AoEDamageMinTargets = 2;

        // SCH Art of War stays at 3: 2x140 = 280 is below Broil's 310.
        config.Scholar.AetherflowStrategy = AetherflowUsageStrategy.AggressiveDps;
        config.Scholar.AetherflowReserve = 0;
        config.Scholar.EnableEnergyDrain = true;
        config.Scholar.AoEDamageMinTargets = 3;

        config.Astrologian.CardStrategy = CardPlayStrategy.DpsFocused;
        config.Astrologian.MinorArcanaStrategy = MinorArcanaUsageStrategy.OnCooldown;
        config.Astrologian.DivinationOnBurst = false;
        config.Astrologian.CardsUnderDivinationOnly = false;
        config.Astrologian.AoEDamageMinTargets = 2;
        config.Astrologian.AoEHealMinTargets = 2;
        config.Astrologian.EarthlyStarMinTargets = 2;

        // Dyskrasia stays at 3 targets: 2x170 = 340 is below Dosis's 380.
        config.Sage.AddersgallReserve = 0;
        config.Sage.PreventAddersgallCap = true;
        config.Sage.AoEHealMinTargets = 2;
        config.Sage.AoEDamageMinTargets = 3;
        config.Sage.AoEHealCountMode = SageAoEHealCountMode.TankCentered;
        // No AoEDamageCountMode: Dyskrasia is self-centred, so the count is always player-centred.

        ApplyDungeonDpsBurstSettings(config);
    }

    private static void ApplyDungeonDpsBurstSettings(Configuration config)
    {
        config.Dragoon.EnableBurstPooling = false;
        config.Monk.EnableBurstPooling = false;
        config.Ninja.EnableBurstPooling = false;
        config.Samurai.EnableBurstPooling = false;
        config.Reaper.EnableBurstPooling = false;
        config.Viper.EnableBurstPooling = false;
        config.Bard.EnableBurstPooling = false;
        config.Machinist.EnableBurstPooling = false;
        config.Dancer.EnableBurstPooling = false;
        config.BlackMage.EnableBurstPooling = false;
        config.Summoner.EnableBurstPooling = false;
        config.RedMage.EnableBurstPooling = false;
        config.Pictomancer.EnableBurstPooling = false;
    }

    private static void ApplyCasualPreset(Configuration config)
    {
        config.Damage.DpsPriority = DpsPriorityMode.HealFirst;
        config.MovementTolerance = 0.15f;

        config.Healing.EnableCoHealerAwareness = true;
        config.Healing.EnableMechanicAwareness = true;
        config.Healing.EnablePreemptiveHealing = true;
        config.Healing.BenedictionEmergencyThreshold = 0.40f;
        config.Healing.OgcdEmergencyThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.50f;
        config.Healing.AoEHealMinTargets = 3;
        config.Healing.AoEHealHpThreshold = 0.90f;
        config.Healing.LilyStrategy = LilyGenerationStrategy.Conservative;
        config.Healing.TriagePreset = TriagePreset.TankFocus;

        config.Defensive.EnableProactiveCooldowns = true;
        config.Defensive.UseDynamicDefensiveThresholds = true;
        config.Defensive.DefensiveCooldownThreshold = 0.70f;

        config.Resurrection.RaiseMode = RaiseExecutionMode.HealFirst;
        config.Resurrection.AllowHardcastRaise = false;

        config.Damage.AoEDamageMinTargets = 3;

        config.Scholar.AetherflowStrategy = AetherflowUsageStrategy.HealingPriority;
        config.Scholar.AetherflowReserve = 2;
        config.Scholar.EnableEnergyDrain = false;

        config.Astrologian.CardStrategy = CardPlayStrategy.SafetyFocused;
        config.Astrologian.MinorArcanaStrategy = MinorArcanaUsageStrategy.EmergencyOnly;

        config.Sage.AddersgallReserve = 2;
        config.Sage.PreventAddersgallCap = false;
    }

    private static void ApplyConservativePreset(Configuration config, JobRole? role)
    {
        config.MovementTolerance = 0.15f;

        if (role is null or JobRole.Healer)
        {
            config.Damage.DpsPriority = DpsPriorityMode.HealFirst;
            config.Healing.BenedictionEmergencyThreshold = 0.40f;
            config.Healing.OgcdEmergencyThreshold = 0.60f;
            config.Healing.GcdEmergencyThreshold = 0.50f;
            config.Healing.LilyStrategy = LilyGenerationStrategy.Conservative;
            config.Healing.EnablePreemptiveHealing = true;
            config.Healing.EnableMechanicAwareness = true;
            config.Defensive.DefensiveCooldownThreshold = 0.70f;
            config.Scholar.AetherflowReserve = 2;
            config.Scholar.EnableEnergyDrain = false;
            config.Sage.AddersgallReserve = 2;
        }

        if (role is null or JobRole.Tank)
        {
            config.Tank.MitigationThreshold = 0.80f;
            config.Tank.UseRampartOnCooldown = true;
            config.Tank.SheltronMinGauge = 70;
        }

        config.PartyCoordination.CooldownOverlapWindowSeconds = 4.0f;

        if (role is null or JobRole.MeleeDps or JobRole.RangedDps or JobRole.CasterDps)
        {
            config.Dragoon.EnableBurstPooling = false;
            config.Monk.EnableBurstPooling = false;
            config.Ninja.EnableBurstPooling = false;
            config.Samurai.EnableBurstPooling = false;
            config.Reaper.EnableBurstPooling = false;
            config.Viper.EnableBurstPooling = false;
            config.Bard.EnableBurstPooling = false;
            config.Machinist.EnableBurstPooling = false;
            config.Dancer.EnableBurstPooling = false;
            config.BlackMage.EnableBurstPooling = false;
            config.Summoner.EnableBurstPooling = false;
            config.RedMage.EnableBurstPooling = false;
            config.Pictomancer.EnableBurstPooling = false;
        }
    }

    private static void ApplyBalancedPreset(Configuration config, JobRole? role)
    {
        config.MovementTolerance = 0.10f;

        if (role is null or JobRole.Healer)
        {
            config.Damage.DpsPriority = DpsPriorityMode.Balanced;
            config.Healing.BenedictionEmergencyThreshold = 0.30f;
            config.Healing.OgcdEmergencyThreshold = 0.50f;
            config.Healing.GcdEmergencyThreshold = 0.40f;
            config.Healing.LilyStrategy = LilyGenerationStrategy.Balanced;
            config.Healing.EnablePreemptiveHealing = true;
            config.Healing.EnableMechanicAwareness = true;
            config.Defensive.DefensiveCooldownThreshold = 0.75f;
            config.Scholar.AetherflowReserve = 1;
            config.Scholar.EnableEnergyDrain = true;
            config.Sage.AddersgallReserve = 1;
        }

        if (role is null or JobRole.Tank)
        {
            config.Tank.MitigationThreshold = 0.70f;
            config.Tank.UseRampartOnCooldown = false;
            config.Tank.SheltronMinGauge = 50;
        }

        config.PartyCoordination.CooldownOverlapWindowSeconds = 3.0f;

        if (role is null or JobRole.MeleeDps or JobRole.RangedDps or JobRole.CasterDps)
        {
            config.Dragoon.EnableBurstPooling = true;
            config.Monk.EnableBurstPooling = true;
            config.Ninja.EnableBurstPooling = true;
            config.Samurai.EnableBurstPooling = true;
            config.Reaper.EnableBurstPooling = true;
            config.Viper.EnableBurstPooling = true;
            config.Bard.EnableBurstPooling = true;
            config.Machinist.EnableBurstPooling = true;
            config.Dancer.EnableBurstPooling = true;
            config.BlackMage.EnableBurstPooling = true;
            config.Summoner.EnableBurstPooling = true;
            config.RedMage.EnableBurstPooling = true;
            config.Pictomancer.EnableBurstPooling = true;
        }
    }

    private static void ApplyAggressivePreset(Configuration config, JobRole? role)
    {
        config.MovementTolerance = 0.05f;

        if (role is null or JobRole.Healer)
        {
            config.Damage.DpsPriority = DpsPriorityMode.DpsFirst;
            config.Healing.BenedictionEmergencyThreshold = 0.25f;
            config.Healing.OgcdEmergencyThreshold = 0.40f;
            config.Healing.GcdEmergencyThreshold = 0.30f;
            config.Healing.LilyStrategy = LilyGenerationStrategy.Aggressive;
            config.Healing.EnablePreemptiveHealing = false;
            config.Healing.EnableMechanicAwareness = false;
            config.Defensive.DefensiveCooldownThreshold = 0.65f;
            config.Scholar.AetherflowReserve = 0;
            config.Scholar.EnableEnergyDrain = true;
            config.Sage.AddersgallReserve = 0;
        }

        if (role is null or JobRole.Tank)
        {
            config.Tank.MitigationThreshold = 0.60f;
            config.Tank.UseRampartOnCooldown = false;
            config.Tank.SheltronMinGauge = 30;
        }

        config.PartyCoordination.CooldownOverlapWindowSeconds = 2.0f;

        if (role is null or JobRole.MeleeDps or JobRole.RangedDps or JobRole.CasterDps)
        {
            config.Dragoon.EnableBurstPooling = true;
            config.Monk.EnableBurstPooling = true;
            config.Ninja.EnableBurstPooling = true;
            config.Samurai.EnableBurstPooling = true;
            config.Reaper.EnableBurstPooling = true;
            config.Viper.EnableBurstPooling = true;
            config.Bard.EnableBurstPooling = true;
            config.Machinist.EnableBurstPooling = true;
            config.Dancer.EnableBurstPooling = true;
            config.BlackMage.EnableBurstPooling = true;
            config.Summoner.EnableBurstPooling = true;
            config.RedMage.EnableBurstPooling = true;
            config.Pictomancer.EnableBurstPooling = true;
        }
    }

    private static void ApplyProactivePreset(Configuration config, JobRole? role)
    {
        config.MovementTolerance = 0.10f;

        if (role is null or JobRole.Healer)
        {
            config.Damage.DpsPriority = DpsPriorityMode.Balanced;
            config.Healing.EnablePreemptiveHealing = true;
            config.Healing.EnableMechanicAwareness = true;
            config.Healing.BenedictionEmergencyThreshold = 0.30f;
            config.Healing.OgcdEmergencyThreshold = 0.50f;
            config.Healing.GcdEmergencyThreshold = 0.40f;
            config.Healing.LilyStrategy = LilyGenerationStrategy.Balanced;
            config.Defensive.EnableProactiveCooldowns = true;
            config.Defensive.UseDynamicDefensiveThresholds = true;
            config.Scholar.AetherflowReserve = 1;
            config.Sage.AddersgallReserve = 1;
        }

        if (role is null or JobRole.Tank)
        {
            config.Tank.EnableMitigation = true;
            config.Tank.MitigationThreshold = 0.75f;
            config.Tank.UseRampartOnCooldown = false; // Save for tankbusters
        }

        config.PartyCoordination.EnableHealerBurstAwareness = true;
        config.PartyCoordination.EnableRaidBuffCoordination = true;
        config.PartyCoordination.CooldownOverlapWindowSeconds = 3.0f;

        if (role is null or JobRole.MeleeDps or JobRole.RangedDps or JobRole.CasterDps)
        {
            config.Dragoon.EnableBurstPooling = true;
            config.Monk.EnableBurstPooling = true;
            config.Ninja.EnableBurstPooling = true;
            config.Samurai.EnableBurstPooling = true;
            config.Reaper.EnableBurstPooling = true;
            config.Viper.EnableBurstPooling = true;
            config.Bard.EnableBurstPooling = true;
            config.Machinist.EnableBurstPooling = true;
            config.Dancer.EnableBurstPooling = true;
            config.BlackMage.EnableBurstPooling = true;
            config.Summoner.EnableBurstPooling = true;
            config.RedMage.EnableBurstPooling = true;
            config.Pictomancer.EnableBurstPooling = true;
        }
    }
}
