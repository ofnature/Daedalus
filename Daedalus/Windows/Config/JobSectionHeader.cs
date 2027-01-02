using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Daedalus.Windows.Common;

namespace Daedalus.Windows.Config;

/// <summary>
/// Header for job config sections: job name, codename and a right-aligned validation chip.
/// The ledger is hand-maintained: update it when a job's in-game validation status changes.
/// </summary>
public static class JobSectionHeader
{
    public enum JobValidation { Validated, Pending, Untested }

    private static readonly Dictionary<ConfigSection, (string Job, string Codename, JobValidation State)> Ledger = new()
    {
        [ConfigSection.Paladin]     = ("Paladin", "Themis", JobValidation.Validated),
        [ConfigSection.Warrior]     = ("Warrior", "Ares", JobValidation.Validated),
        [ConfigSection.DarkKnight]  = ("Dark Knight", "Nyx", JobValidation.Validated),
        [ConfigSection.Gunbreaker]  = ("Gunbreaker", "Hephaestus", JobValidation.Validated),
        [ConfigSection.WhiteMage]   = ("White Mage", "Apollo", JobValidation.Validated),
        [ConfigSection.Scholar]     = ("Scholar", "Athena", JobValidation.Validated),
        [ConfigSection.Astrologian] = ("Astrologian", "Astraea", JobValidation.Validated),
        [ConfigSection.Sage]        = ("Sage", "Asclepius", JobValidation.Pending),
        [ConfigSection.Monk]        = ("Monk", "Kratos", JobValidation.Validated),
        [ConfigSection.Dragoon]     = ("Dragoon", "Zeus", JobValidation.Validated),
        [ConfigSection.Ninja]       = ("Ninja", "Hermes", JobValidation.Validated),
        [ConfigSection.Samurai]     = ("Samurai", "Nike", JobValidation.Validated),
        [ConfigSection.Reaper]      = ("Reaper", "Thanatos", JobValidation.Validated),
        [ConfigSection.Viper]       = ("Viper", "Echidna", JobValidation.Validated),
        [ConfigSection.Beastmaster] = ("Beastmaster", "Artemis", JobValidation.Untested),
        [ConfigSection.Bard]        = ("Bard", "Calliope", JobValidation.Pending),
        [ConfigSection.Machinist]   = ("Machinist", "Prometheus", JobValidation.Validated),
        [ConfigSection.Dancer]      = ("Dancer", "Terpsichore", JobValidation.Validated),
        [ConfigSection.BlackMage]   = ("Black Mage", "Hecate", JobValidation.Validated),
        [ConfigSection.Summoner]    = ("Summoner", "Persephone", JobValidation.Validated),
        [ConfigSection.RedMage]     = ("Red Mage", "Circe", JobValidation.Validated),
        [ConfigSection.Pictomancer] = ("Pictomancer", "Iris", JobValidation.Validated),
        [ConfigSection.BlueMage]    = ("Blue Mage", "Proteus", JobValidation.Untested),
    };

    public static void Draw(ConfigSection section)
    {
        if (!Ledger.TryGetValue(section, out var entry))
            return;

        ImGui.TextColored(DaedalusTheme.AccentGold, entry.Job);
        ImGui.SameLine();
        ImGui.TextColored(DaedalusTheme.TextDisabled, entry.Codename);

        var (chipText, chipColor) = entry.State switch
        {
            JobValidation.Validated => ("● validated", DaedalusTheme.StatusGreen),
            JobValidation.Pending   => ("● pending", DaedalusTheme.StatusYellow),
            _                       => ("● untested", DaedalusTheme.StatusGrey),
        };
        // Align to the content region: GetWindowWidth includes the scrollbar.
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(chipText).X);
        ImGui.TextColored(chipColor, chipText);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("In-game validation status: has this job had a full\nTrust/AutoDuty pass since its last behavior change?");

        ImGui.Spacing();
    }
}
