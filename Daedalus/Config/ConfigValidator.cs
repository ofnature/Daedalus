using System;
using System.Collections.Generic;
using Daedalus.Config.DPS;

namespace Daedalus.Config;

/// <summary>Checks that configured thresholds are consistent with each other.</summary>
public static class ConfigValidator
{
    public sealed class ValidationIssue
    {
        public ValidationSeverity Severity { get; init; }
        public string Category { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public string? SuggestedFix { get; init; }
    }

    public enum ValidationSeverity
    {
        Info,
        Warning,
        Error
    }

    public static List<ValidationIssue> Validate(Configuration config)
    {
        var issues = new List<ValidationIssue>();

        ValidateHealingThresholds(config.Healing, issues);
        ValidateTriageWeights(config.Healing, issues);
        ValidateDefensiveSettings(config.Defensive, issues);

        ValidateTankSettings(config.Tank, issues);
        ValidatePartyCoordinationSettings(config.PartyCoordination, issues);
        ValidateDpsSettings(config, issues);

        return issues;
    }

    private static void ValidateHealingThresholds(HealingConfig healing, List<ValidationIssue> issues)
    {
        if (healing.BenedictionEmergencyThreshold >= healing.OgcdEmergencyThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Healing",
                Message = $"Benediction threshold ({healing.BenedictionEmergencyThreshold:P0}) should be lower than oGCD emergency threshold ({healing.OgcdEmergencyThreshold:P0})",
                SuggestedFix = "Set Benediction threshold to 0.30 or lower, oGCD threshold to 0.50+"
            });
        }

        // GCD heals cost damage, so they fire below the oGCD threshold.
        if (healing.GcdEmergencyThreshold >= healing.OgcdEmergencyThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Healing",
                Message = $"GCD emergency threshold ({healing.GcdEmergencyThreshold:P0}) should be strictly lower than oGCD emergency threshold ({healing.OgcdEmergencyThreshold:P0})",
                SuggestedFix = "Set GCD threshold below oGCD threshold (e.g., oGCD=0.45, GCD=0.35)"
            });
        }

        if (healing.EnableProactiveBenediction &&
            healing.ProactiveBenedictionHpThreshold <= healing.BenedictionEmergencyThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Healing",
                Message = $"Proactive Benediction HP threshold ({healing.ProactiveBenedictionHpThreshold:P0}) should be higher than emergency threshold ({healing.BenedictionEmergencyThreshold:P0})",
                SuggestedFix = "Set proactive threshold above emergency threshold"
            });
        }

        if (healing.EnablePreemptiveHealing)
        {
            if (healing.PreemptiveHealingThreshold < healing.BenedictionEmergencyThreshold)
            {
                issues.Add(new ValidationIssue
                {
                    Severity = ValidationSeverity.Info,
                    Category = "Healing",
                    Message = $"Preemptive healing threshold ({healing.PreemptiveHealingThreshold:P0}) is very low. May not trigger preemptive healing often.",
                    SuggestedFix = "Consider raising to 0.35-0.50 for more proactive healing"
                });
            }
        }

        // 0.90 is the normal Regen threshold.
        if (healing.EnableDynamicRegenThreshold && healing.RegenHighDamageThreshold <= 0.90f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Healing",
                Message = $"Regen high damage threshold ({healing.RegenHighDamageThreshold:P0}) is at or below default. Dynamic threshold has no effect.",
                SuggestedFix = "Set to 0.92-0.98 for proactive Regen during damage"
            });
        }

        if (healing.EnableDamageAwareLilySelection &&
            healing.ModerateLilyDamageRate >= healing.AggressiveLilyDamageRate)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Healing",
                Message = $"Moderate lily damage rate ({healing.ModerateLilyDamageRate}) should be less than aggressive rate ({healing.AggressiveLilyDamageRate})",
                SuggestedFix = "Set moderate to ~200 and aggressive to ~400"
            });
        }

        if (healing.AoEHealMinTargets < 2)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Healing",
                Message = "AoE heal minimum targets is 1. Consider single-target heals for single targets.",
                SuggestedFix = "Set to 2-3 for efficient AoE healing"
            });
        }

        if (healing.EnableAssizeHealing && healing.AssizeHealingMinTargets < 2)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Healing",
                Message = "Assize healing minimum targets is 1. May use Assize inefficiently for single target healing.",
                SuggestedFix = "Set to 2-3 for better Assize efficiency"
            });
        }
    }

    private static void ValidateTriageWeights(HealingConfig healing, List<ValidationIssue> issues)
    {
        if (healing.TriagePreset != TriagePreset.Custom)
            return;

        var weights = healing.CustomTriageWeights;
        var totalCore = weights.DamageRate + weights.TankBonus + weights.MissingHp + weights.DamageAcceleration;

        if (totalCore < 0.8f || totalCore > 1.2f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Triage",
                Message = $"Core triage weights sum to {totalCore:F2}. Should be close to 1.0 for balanced triage.",
                SuggestedFix = "Adjust DamageRate, TankBonus, MissingHp, and DamageAcceleration to sum to ~1.0"
            });
        }

        var totalEnhanced = weights.ShieldPenalty + weights.MitigationPenalty + weights.HealerBonus + weights.TtdUrgency;
        if (totalEnhanced > 0.5f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Triage",
                Message = $"Enhanced triage modifiers sum to {totalEnhanced:F2}. High values may cause erratic priority.",
                SuggestedFix = "Keep enhanced weights below 0.50 total"
            });
        }
    }

    private static void ValidateDefensiveSettings(DefensiveConfig defensive, List<ValidationIssue> issues)
    {
        // Aquaveil mitigates more, so it should trigger at a lower damage rate than Benison.
        if (defensive.EnableProactiveCooldowns && defensive.EnableAquaveil && defensive.EnableDivineBenison)
        {
            if (defensive.ProactiveAquaveilDamageRate >= defensive.ProactiveBenisonDamageRate)
            {
                issues.Add(new ValidationIssue
                {
                    Severity = ValidationSeverity.Info,
                    Category = "Defensive",
                    Message = $"Proactive Aquaveil damage rate ({defensive.ProactiveAquaveilDamageRate}) is at or above Benison rate ({defensive.ProactiveBenisonDamageRate}). Aquaveil provides more mitigation.",
                    SuggestedFix = "Set Aquaveil rate lower (~300) to apply it more readily"
                });
            }
        }

        if (defensive.DefensiveCooldownThreshold < 0.50f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Defensive",
                Message = $"Defensive cooldown threshold ({defensive.DefensiveCooldownThreshold:P0}) is very low. Defensives may not trigger until emergency.",
                SuggestedFix = "Set to 0.70-0.85 for proactive mitigation"
            });
        }
    }

    private static void ValidateTankSettings(TankConfig tank, List<ValidationIssue> issues)
    {
        if (tank.MitigationThreshold < 0f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = "TankConfig.MitigationThreshold is negative — resetting to default",
                SuggestedFix = "Set to 0.70 (default)"
            });
        }

        if (tank.ClemencyThreshold < 0f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = "TankConfig.ClemencyThreshold is negative — resetting to default",
                SuggestedFix = "Set to 0.30 (default)"
            });
        }

        if (tank.MitigationThreshold < 0.50f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = $"Mitigation threshold ({tank.MitigationThreshold:P0}) is very low. Mitigations may not trigger until emergency.",
                SuggestedFix = "Set to 0.65-0.80 for proactive mitigation"
            });
        }

        // TBN is proactive: it should go on at high HP so the hits it absorbs grant Dark Arts.
        if (tank.TBNThreshold < 0.60f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = $"TBN threshold ({tank.TBNThreshold:P0}) is very low. TBN should be applied at high HP to absorb incoming hits for Dark Arts.",
                SuggestedFix = "Set TBN threshold to 0.70–0.85 for proactive usage"
            });
        }

        if (tank.HeartOfCorundumThreshold < 0.60f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = $"Heart of Corundum threshold ({tank.HeartOfCorundumThreshold:P0}) is very low. Heart of Corundum should be applied at high HP to absorb incoming hits.",
                SuggestedFix = "Set Heart of Corundum threshold to 0.70–0.85 for proactive usage"
            });
        }

        if (tank.InvulnerabilityStaggerWindowSeconds < tank.DefensiveStaggerWindowSeconds)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Tank",
                Message = $"Invuln stagger window ({tank.InvulnerabilityStaggerWindowSeconds}s) is shorter than defensive stagger ({tank.DefensiveStaggerWindowSeconds}s). Consider longer invuln stagger.",
                SuggestedFix = "Set invuln window to at least 5 seconds"
            });
        }

        if (tank.ProvokeDelay > 3.0f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Tank",
                Message = $"Provoke delay ({tank.ProvokeDelay}s) is very long. May lose aggro before recovery.",
                SuggestedFix = "Set to 1-2 seconds for responsive aggro recovery"
            });
        }

        if (tank.SheltronMinGauge > 75)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Tank",
                Message = $"Sheltron minimum gauge ({tank.SheltronMinGauge}) is very high. May waste gauge if capping.",
                SuggestedFix = "Set to 50 for balanced gauge usage"
            });
        }
    }

    private static void ValidatePartyCoordinationSettings(PartyCoordinationConfig coord, List<ValidationIssue> issues)
    {
        if (coord.InstanceTimeoutMs < coord.HeartbeatIntervalMs * 2)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Party Coordination",
                Message = $"Instance timeout ({coord.InstanceTimeoutMs}ms) should be at least 2x heartbeat interval ({coord.HeartbeatIntervalMs}ms) for reliability.",
                SuggestedFix = "Set timeout to at least 2000ms"
            });
        }

        if (coord.CooldownOverlapWindowSeconds < 1.5f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Party Coordination",
                Message = $"Cooldown overlap window ({coord.CooldownOverlapWindowSeconds}s) is very short. May not prevent cooldown stacking.",
                SuggestedFix = "Set to 2-4 seconds to prevent overlap"
            });
        }

        if (coord.RaidBuffAlignmentWindowSeconds > coord.MaxBuffDesyncSeconds)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Party Coordination",
                Message = $"Raid buff alignment window ({coord.RaidBuffAlignmentWindowSeconds}s) exceeds max desync ({coord.MaxBuffDesyncSeconds}s). Alignment may never trigger.",
                SuggestedFix = "Set alignment window lower than max desync"
            });
        }

        if (coord.SecondaryHealAssistThreshold < 0.40f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Party Coordination",
                Message = $"Secondary heal assist threshold ({coord.SecondaryHealAssistThreshold:P0}) is low. Secondary healer may intervene too early.",
                SuggestedFix = "Set to 0.50-0.60 for responsive backup healing"
            });
        }

        if (coord.GroundEffectOverlapThreshold < 0.4f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Party Coordination",
                Message = $"Ground effect overlap threshold ({coord.GroundEffectOverlapThreshold:P1}) is very conservative. May skip useful ground effects.",
                SuggestedFix = "Set to 0.5 for balanced ground effect usage"
            });
        }
    }

    /// <summary>Only cross-field relationships that silently lock out an ability.</summary>
    private static void ValidateDpsSettings(Configuration config, List<ValidationIssue> issues)
    {
        // Min above overcap: the overcap dump runs before the minimum check can pass, so the spender is never reached.
        if (config.Ninja.NinkiMinGauge > config.Ninja.NinkiOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Ninja",
                Message = $"Ninja Ninki minimum gauge ({config.Ninja.NinkiMinGauge}) exceeds overcap threshold ({config.Ninja.NinkiOvercapThreshold}) — Ninki will never be spent.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Samurai.KenkiMinGauge > config.Samurai.KenkiOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Samurai",
                Message = $"Samurai Kenki minimum gauge ({config.Samurai.KenkiMinGauge}) exceeds overcap threshold ({config.Samurai.KenkiOvercapThreshold}) — Shinten and Kyuten will never be spent.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Reaper.SoulMinGauge > config.Reaper.SoulOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Reaper",
                Message = $"Reaper Soul minimum gauge ({config.Reaper.SoulMinGauge}) exceeds overcap threshold ({config.Reaper.SoulOvercapThreshold}) — Blood Stalk and Grim Swathe will never be spent.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Machinist.HeatMinGauge > config.Machinist.HeatOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Machinist",
                Message = $"Machinist Heat minimum gauge ({config.Machinist.HeatMinGauge}) exceeds overcap threshold ({config.Machinist.HeatOvercapThreshold}) — Hypercharge will never fire.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Machinist.BatteryMinGauge > config.Machinist.BatteryOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Machinist",
                Message = $"Machinist Battery minimum gauge ({config.Machinist.BatteryMinGauge}) exceeds overcap threshold ({config.Machinist.BatteryOvercapThreshold}) — Automaton Queen will never be summoned.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Dancer.SaberDanceMinGauge > config.Dancer.EspritOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Dancer",
                Message = $"Dancer Saber Dance minimum Esprit ({config.Dancer.SaberDanceMinGauge}) exceeds overcap threshold ({config.Dancer.EspritOvercapThreshold}) — Saber Dance will never fire.",
                SuggestedFix = "Lower the minimum gauge or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (config.Dancer.FanDanceMinFeathers > config.Dancer.FeatherOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Dancer",
                Message = $"Dancer Fan Dance minimum feathers ({config.Dancer.FanDanceMinFeathers}) exceeds overcap threshold ({config.Dancer.FeatherOvercapThreshold}) — Fan Dance will never fire.",
                SuggestedFix = "Lower the minimum feathers or raise the overcap threshold so the minimum is at or below the overcap value."
            });
        }

        if (!config.Dragoon.EnableGeirskogul && config.Dragoon.GeirskogulMinEyes > 0)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Dragoon",
                Message = "Dragoon: GeirskogulMinEyes is set but EnableGeirskogul is off — Life of the Dragon cannot be entered",
                SuggestedFix = "Enable Geirskogul or set GeirskogulMinEyes to 0."
            });
        }

        if (!config.Pictomancer.EnableHolyInWhite && config.Pictomancer.HolyMinPalette > 0)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Pictomancer",
                Message = "Pictomancer: HolyMinPalette is set but EnableHolyInWhite is off",
                SuggestedFix = "Enable Holy in White or set HolyMinPalette to 0."
            });
        }

        // Reserve at or above overcap: the overcap dump fires before the reserve is saved.
        if (config.Samurai.EnableBurstPooling &&
            config.Samurai.KenkiReserveForBurst >= config.Samurai.KenkiOvercapThreshold)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Warning,
                Category = "Samurai",
                Message = $"Samurai Kenki burst reserve ({config.Samurai.KenkiReserveForBurst}) is at or above overcap threshold ({config.Samurai.KenkiOvercapThreshold}) — Kenki will be dumped before the reserve can be saved.",
                SuggestedFix = "Lower the burst reserve below the overcap threshold (e.g., reserve 25, overcap 80)."
            });
        }

        if (config.Bard.UsePitchPerfectEarly && config.Bard.PitchPerfectEarlyThreshold <= 0f)
        {
            issues.Add(new ValidationIssue
            {
                Severity = ValidationSeverity.Info,
                Category = "Bard",
                Message = "Bard: Use Pitch Perfect Early is enabled but early threshold is 0 — Pitch Perfect will never fire early.",
                SuggestedFix = "Set the early threshold to 2-4 seconds to use Pitch Perfect before the song ends."
            });
        }
    }

    /// <summary>Fixes the inversions that lock out abilities; returns how many were fixed.</summary>
    public static int AutoFix(Configuration config)
    {
        int fixes = 0;

        if (config.Healing.BenedictionEmergencyThreshold >= config.Healing.OgcdEmergencyThreshold)
        {
            config.Healing.BenedictionEmergencyThreshold = 0.30f;
            config.Healing.OgcdEmergencyThreshold = 0.50f;
            fixes++;
        }

        if (config.Healing.GcdEmergencyThreshold >= config.Healing.OgcdEmergencyThreshold)
        {
            config.Healing.GcdEmergencyThreshold = Math.Max(0.05f, config.Healing.OgcdEmergencyThreshold - 0.10f);
            fixes++;
        }

        if (config.Healing.ModerateLilyDamageRate >= config.Healing.AggressiveLilyDamageRate)
        {
            config.Healing.ModerateLilyDamageRate = 200f;
            config.Healing.AggressiveLilyDamageRate = 400f;
            fixes++;
        }

        if (config.Tank.MitigationThreshold < 0.50f)
        {
            config.Tank.MitigationThreshold = 0.70f;
            fixes++;
        }

        if (config.Tank.ClemencyThreshold < 0f)
        {
            config.Tank.ClemencyThreshold = 0.30f;
            fixes++;
        }

        if (config.Tank.InvulnerabilityStaggerWindowSeconds < config.Tank.DefensiveStaggerWindowSeconds)
        {
            config.Tank.InvulnerabilityStaggerWindowSeconds = config.Tank.DefensiveStaggerWindowSeconds + 2f;
            fixes++;
        }

        if (config.PartyCoordination.InstanceTimeoutMs < config.PartyCoordination.HeartbeatIntervalMs * 2)
        {
            config.PartyCoordination.InstanceTimeoutMs = config.PartyCoordination.HeartbeatIntervalMs * 2;
            fixes++;
        }

        if (config.PartyCoordination.RaidBuffAlignmentWindowSeconds > config.PartyCoordination.MaxBuffDesyncSeconds)
        {
            config.PartyCoordination.RaidBuffAlignmentWindowSeconds = config.PartyCoordination.MaxBuffDesyncSeconds * 0.5f;
            fixes++;
        }

        // Gauge min/overcap inversions: min becomes overcap - 10, floor 50 as the property setters clamp.
        if (config.Ninja.NinkiMinGauge > config.Ninja.NinkiOvercapThreshold)
        {
            config.Ninja.NinkiOvercapThreshold = Math.Max(50, config.Ninja.NinkiOvercapThreshold);
            config.Ninja.NinkiMinGauge = Math.Max(50, config.Ninja.NinkiOvercapThreshold - 10);
            fixes++;
        }

        if (config.Samurai.KenkiMinGauge > config.Samurai.KenkiOvercapThreshold)
        {
            config.Samurai.KenkiOvercapThreshold = Math.Max(50, config.Samurai.KenkiOvercapThreshold);
            config.Samurai.KenkiMinGauge = Math.Max(50, config.Samurai.KenkiOvercapThreshold - 10);
            fixes++;
        }

        if (config.Reaper.SoulMinGauge > config.Reaper.SoulOvercapThreshold)
        {
            config.Reaper.SoulOvercapThreshold = Math.Max(50, config.Reaper.SoulOvercapThreshold);
            config.Reaper.SoulMinGauge = Math.Max(50, config.Reaper.SoulOvercapThreshold - 10);
            fixes++;
        }

        if (config.Machinist.HeatMinGauge > config.Machinist.HeatOvercapThreshold)
        {
            config.Machinist.HeatOvercapThreshold = Math.Max(50, config.Machinist.HeatOvercapThreshold);
            config.Machinist.HeatMinGauge = Math.Max(50, config.Machinist.HeatOvercapThreshold - 10);
            fixes++;
        }

        if (config.Machinist.BatteryMinGauge > config.Machinist.BatteryOvercapThreshold)
        {
            config.Machinist.BatteryOvercapThreshold = Math.Max(50, config.Machinist.BatteryOvercapThreshold);
            config.Machinist.BatteryMinGauge = Math.Max(50, config.Machinist.BatteryOvercapThreshold - 10);
            fixes++;
        }

        if (config.Dancer.SaberDanceMinGauge > config.Dancer.EspritOvercapThreshold)
        {
            config.Dancer.EspritOvercapThreshold = Math.Max(50, config.Dancer.EspritOvercapThreshold);
            config.Dancer.SaberDanceMinGauge = Math.Max(50, config.Dancer.EspritOvercapThreshold - 10);
            fixes++;
        }

        // FanDanceMinFeathers ranges 1-4, so step by 1 with a floor of 1.
        if (config.Dancer.FanDanceMinFeathers > config.Dancer.FeatherOvercapThreshold)
        {
            config.Dancer.FeatherOvercapThreshold = Math.Max(1, config.Dancer.FeatherOvercapThreshold);
            config.Dancer.FanDanceMinFeathers = Math.Max(1, config.Dancer.FeatherOvercapThreshold - 1);
            fixes++;
        }

        return fixes;
    }
}
