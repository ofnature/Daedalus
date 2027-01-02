namespace Daedalus.Services.Training;

using System;

/// <summary>A real-time coaching tip for a struggling concept, shown in combat.</summary>
public sealed class CoachingHint
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public DateTime CreatedAt { get; init; } = DateTime.Now;

    /// <summary>E.g. "whm.lily_management".</summary>
    public string ConceptId { get; init; } = string.Empty;

    public string ConceptName { get; init; } = string.Empty;

    public string TipText { get; init; } = string.Empty;

    public string? RecommendedAction { get; init; }

    public HintPriority Priority { get; init; } = HintPriority.Normal;

    public bool IsDismissed { get; set; }

    /// <summary>0 to 1.</summary>
    public float ConceptSuccessRate { get; init; }

    /// <summary>0 never auto-dismisses.</summary>
    public float DisplayDurationSeconds { get; init; } = 8f;

    public bool AutoDismiss => DisplayDurationSeconds > 0;

    public float ElapsedSeconds => (float)(DateTime.Now - CreatedAt).TotalSeconds;

    public bool IsExpired => AutoDismiss && ElapsedSeconds >= DisplayDurationSeconds;

    /// <summary>1 is full, 0 expired.</summary>
    public float RemainingFraction => AutoDismiss
        ? Math.Max(0f, 1f - (ElapsedSeconds / DisplayDurationSeconds))
        : 1f;
}

public enum HintPriority
{
    Low = 0,

    Normal = 1,

    High = 2,

    Critical = 3,
}

public static class ConceptTips
{
    /// <summary>Context-aware tip for a concept id, or null.</summary>
    public static string? GetTipForConcept(string conceptId, float successRate)
    {
        // Concept name after the job prefix.
        var conceptName = conceptId.Contains('.')
            ? conceptId.Substring(conceptId.IndexOf('.') + 1)
            : conceptId;

        return conceptName.ToLowerInvariant() switch
        {
            "emergency_healing" => successRate < 0.5f
                ? "Save Benediction for true emergencies (<25% HP). Don't panic heal!"
                : "Good emergency heal timing! Keep watching for critical moments.",
            "lily_management" => "Blood Lily is ready! Use Afflatus Misery for big DPS.",
            "ogcd_weaving" => "Weave oGCDs between GCDs - never clip your GCD timer.",
            "benediction_usage" => "Benediction is your panic button. Optimal use is 20-25% HP.",
            "assize_usage" => "Assize deals damage AND heals. Use it on cooldown for DPS!",
            "tetragrammaton_usage" => "Tetra is free healing. Use it often on the tank.",
            "regen_maintenance" => "Keep Regen on the tank between pulls. Free healing!",
            "temperance_usage" => "Temperance before raidwides gives party mitigation + heal boost.",
            "glare_priority" => "ABC: Always Be Casting. Glare when nobody needs healing.",
            "dot_maintenance" => "Keep Dia up on the boss. 30s of free damage!",

            "aetherflow_management" => "Don't cap Aetherflow stacks! Use them or Energy Drain.",
            "lustrate_usage" => "Lustrate is instant. Perfect for emergency tank healing.",
            "sacred_soil_usage" => "Sacred Soil: 10% mitigation + regen. Great for party damage.",
            "excogitation_usage" => "Excog triggers automatically at 50% HP. Pre-cast before busters!",
            "chain_stratagem_timing" => "Chain Stratagem during party burst windows for max DPS.",

            "card_management" => "Draw on cooldown! Don't let cards cap.",
            "earthly_star_placement" => "Place Earthly Star 10-15s before raidwides to cook.",
            "essential_dignity_usage" => "Essential Dignity heals more on low HP targets.",
            "divination_timing" => "Align Divination with party 2-minute burst windows.",

            "addersgall_management" => "Addersgall regenerates every 20s. Don't cap at 3!",
            "kardia_management" => "Keep Kardia on whoever is taking damage.",
            "kerachole_usage" => "Kerachole: party mitigation + regen. Use before raidwides.",
            "taurochole_usage" => "Taurochole is your best single-target heal. Use it often.",

            "mitigation_stacking" => "Don't stack all mitigations at once. Rotate them!",
            "invuln_timing" => "Invulns are powerful but long CD. Save for big hits.",
            "tank_swap" => "Watch for swap mechanics. Provoke takes hate instantly.",

            "positionals" => "Positionals matter! Flank and rear give bonus damage.",
            "burst_window" or "burst_alignment" => "Save cooldowns for party buff windows!",
            "aoe_rotation" => "Use AoE rotation at 3+ enemies for better damage.",

            _ => null,
        };
    }

    public static string? GetRecommendedAction(string conceptId)
    {
        var conceptName = conceptId.Contains('.')
            ? conceptId.Substring(conceptId.IndexOf('.') + 1)
            : conceptId;

        return conceptName.ToLowerInvariant() switch
        {
            "lily_management" => "Use Afflatus Misery now!",
            "assize_usage" => "Use Assize on cooldown",
            "aetherflow_management" => "Spend stacks or Energy Drain",
            "earthly_star_placement" => "Pre-place Earthly Star",
            "addersgall_management" => "Use a heal to prevent capping",
            "card_management" => "Draw a card now",
            "burst_window" or "burst_alignment" => "Align buffs with party",
            _ => null,
        };
    }
}
