using Daedalus.Data;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>Role-based stand distances and positional for the BMR AI movement preset.</summary>
public static class BmrAiConfigPolicy
{
    /// <summary>BMR's default melee stand distance.</summary>
    public const float MeleeStandDistance = 2.6f;

    public static bool IsBacklineJob(uint jobId) =>
        JobRegistry.IsHealer(jobId)
        || JobRegistry.IsRangedPhysicalDps(jobId)
        || JobRegistry.IsCasterDps(jobId);

    public static float ResolveMaxDistance(uint jobId, float rangedDistance) =>
        IsBacklineJob(jobId) ? rangedDistance : MeleeStandDistance;

    /// <summary>
    /// Minimum distance from the target's hitbox. Without a floor a caster under the boss has no reason to leave;
    /// BMR turns a non-zero value into a donut goal. Melee keep none.
    /// </summary>
    public static float ResolveMinDistance(uint jobId, float rangedMinDistance) =>
        IsBacklineJob(jobId) ? System.Math.Clamp(rangedMinDistance, 0f, MaxRangedMinDistance) : 0f;

    public const float MaxRangedMinDistance = 3f;

    /// <summary>
    /// Party role the backline holds range off. BMR's <c>StayCloseToPartyRole</c> does nothing when the role is None,
    /// its default.
    /// </summary>
    public const string BacklineAnchorRole = "Tank";

    public const string PresetName = "Daedalus";

    /// <summary>
    /// True for a named foreign preset. An empty name means the slot was cleared (zone change, BMR reload),
    /// so nobody owns it.
    /// </summary>
    public static bool CountsAsForeignOwner(string? activePresetName) =>
        !string.IsNullOrEmpty(activePresetName) && activePresetName != PresetName;

    /// <summary>The BMR module fed the live per-GCD positional via a transient strategy.</summary>
    public const string GoToPositionalModule = "BossMod.Autorotation.MiscAI.GoToPositional";

    /// <summary>
    /// Builds the movement-only BMR preset JSON (schema as AutoDuty's presets). Melee and tanks hug the target
    /// with a GoToPositional slot; backline holds range off the tank.
    /// </summary>
    public static string BuildPresetJson(bool backline, float rangedDistance)
    {
        var range = ((int)System.MathF.Round(rangedDistance)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var modules = backline
            ? $$"""
                    "BossMod.Autorotation.MiscAI.StayCloseToPartyRole": [
                      { "Track": "Role", "Option": "{{BacklineAnchorRole}}" },
                      { "Track": "range", "Option": "{{range}}" }
                    ],
                    "BossMod.Autorotation.MiscAI.NormalMovement": [
                      { "Track": "Destination", "Option": "Pathfind" }
                    ]
                """
            : $$"""
                    "BossMod.Autorotation.MiscAI.StayCloseToTarget": [],
                    "{{GoToPositionalModule}}": [],
                    "BossMod.Autorotation.MiscAI.NormalMovement": [
                      { "Track": "Destination", "Option": "Pathfind" }
                    ]
                """;

        return $$"""
            {
              "Name": "{{PresetName}}",
              "Modules": {
            {{modules}}
              }
            }
            """;
    }

    /// <summary>
    /// Maps the next required positional to BMR's <c>Positional</c> enum name. Returns <c>Any</c> for backline,
    /// while boundary camping (Daedalus owns the angle), and while forbidden zones are live (BMR's positional goal
    /// ring sits at 2.6y, inside boss-centred AoEs).
    /// </summary>
    public static string ResolveDesiredPositional(uint jobId, PositionalType? requiredPositional, bool boundaryCampingActive, bool forbiddenZonesLive = false)
    {
        if (IsBacklineJob(jobId) || boundaryCampingActive || forbiddenZonesLive)
            return "Any";

        return requiredPositional switch
        {
            PositionalType.Rear => "Rear",
            PositionalType.Flank => "Flank",
            PositionalType.Front => "Front",
            _ => "Any",
        };
    }
}
