using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Localization;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;

namespace Daedalus.Windows.Debug.Tabs;

public static class TimelineTab
{
    public static void Draw(ITimelineService? timelineService, Configuration config)
    {
        if (timelineService == null)
        {
            ImGui.TextColored(new Vector4(1, 0.5f, 0, 1), Loc.T(LocalizedStrings.Debug.TimelineNotAvailable, "Timeline service not available"));
            return;
        }

        DrawSimulationControls(timelineService);
        ImGui.Spacing();

        DrawTimelineState(timelineService);
        ImGui.Spacing();

        DrawPredictions(timelineService);
        ImGui.Spacing();

        DrawUpcomingMechanics(timelineService);
    }

    private static void DrawSimulationControls(ITimelineService timelineService)
    {
        ImGui.Text(Loc.T(LocalizedStrings.Debug.SimulationControls, "Simulation Controls"));
        ImGui.Separator();

        if (timelineService.IsSimulating)
        {
            ImGui.TextColored(new Vector4(0, 1, 0, 1), Loc.T(LocalizedStrings.Debug.SimulationActive, "● SIMULATION ACTIVE"));
            ImGui.SameLine();

            if (ImGui.Button(Loc.T(LocalizedStrings.Debug.StopSimulation, "Stop Simulation")))
            {
                timelineService.StopSimulation();
            }

            ImGui.Spacing();

            ImGui.Text(Loc.T(LocalizedStrings.Debug.TimeControls, "Time Controls:"));
            ImGui.SameLine();

            if (ImGui.Button("+5s"))
                timelineService.AdvanceSimulationTime(5f);
            ImGui.SameLine();

            if (ImGui.Button("+10s"))
                timelineService.AdvanceSimulationTime(10f);
            ImGui.SameLine();

            if (ImGui.Button("+30s"))
                timelineService.AdvanceSimulationTime(30f);
            ImGui.SameLine();

            if (ImGui.Button(Loc.T(LocalizedStrings.Debug.ResetButton, "Reset")))
            {
                timelineService.StopSimulation();
                timelineService.StartSimulation();
            }
        }
        else
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), Loc.T(LocalizedStrings.Debug.SimulationInactive, "○ Simulation Inactive"));
            ImGui.SameLine();

            if (ImGui.Button(Loc.T(LocalizedStrings.Debug.StartSimulation, "Start Simulation")))
            {
                timelineService.StartSimulation();
            }

            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T(LocalizedStrings.Debug.SimulationDescription, "Start a simulation to test the timeline system without entering actual content. The simulation runs a fake 2-minute fight with raidwides, tankbusters, and phase transitions."));
        }
    }

    private static void DrawTimelineState(ITimelineService timelineService)
    {
        ImGui.Text(Loc.T(LocalizedStrings.Debug.TimelineState, "Timeline State"));
        ImGui.Separator();

        if (ImGui.BeginTable("TimelineStateTable", 2, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("Label", ImGuiTableColumnFlags.WidthFixed, 120);
            ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.StatusLabel, "Status:"));
            ImGui.TableNextColumn();
            var statusColor = timelineService.IsActive
                ? new Vector4(0, 1, 0, 1)
                : new Vector4(0.5f, 0.5f, 0.5f, 1);
            var statusText = timelineService.IsActive
                ? (timelineService.IsSimulating
                    ? Loc.T(LocalizedStrings.Debug.ActiveSimulating, "Active (Simulating)")
                    : Loc.T(LocalizedStrings.Debug.Active, "Active"))
                : Loc.T(LocalizedStrings.Debug.Inactive, "Inactive");
            ImGui.TextColored(statusColor, statusText);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Fight, "Fight:"));
            ImGui.TableNextColumn();
            ImGui.Text(string.IsNullOrEmpty(timelineService.FightName) ? Loc.T(LocalizedStrings.Debug.NoneLabel, "None") : timelineService.FightName);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TimeLabel, "Time:"));
            ImGui.TableNextColumn();
            ImGui.Text($"{timelineService.CurrentTime:F1}s");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Phase, "Phase:"));
            ImGui.TableNextColumn();
            ImGui.Text(string.IsNullOrEmpty(timelineService.CurrentPhase) ? Loc.T(LocalizedStrings.Debug.NoneLabel, "None") : timelineService.CurrentPhase);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Confidence, "Confidence:"));
            ImGui.TableNextColumn();
            var confidence = timelineService.Confidence;
            var confColor = confidence >= 0.8f ? new Vector4(0, 1, 0, 1)
                : confidence >= 0.5f ? new Vector4(1, 1, 0, 1)
                : new Vector4(1, 0.5f, 0, 1);
            ImGui.TextColored(confColor, $"{confidence:P0}");

            ImGui.EndTable();
        }
    }

    private static void DrawPredictions(ITimelineService timelineService)
    {
        ImGui.Text(Loc.T(LocalizedStrings.Debug.CurrentPredictions, "Current Predictions"));
        ImGui.Separator();

        if (!timelineService.IsActive)
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), Loc.T(LocalizedStrings.Debug.NoActiveTimeline, "No active timeline"));
            return;
        }

        if (ImGui.BeginTable("PredictionsTable", 4, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn(Loc.T(LocalizedStrings.Debug.Type, "Type"), ImGuiTableColumnFlags.WidthFixed, 100);
            ImGui.TableSetupColumn(Loc.T(LocalizedStrings.Debug.Name, "Name"), ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn(Loc.T(LocalizedStrings.Debug.In, "In"), ImGuiTableColumnFlags.WidthFixed, 60);
            ImGui.TableSetupColumn(Loc.T(LocalizedStrings.Debug.StatusHeader, "Status"), ImGuiTableColumnFlags.WidthFixed, 80);
            ImGui.TableHeadersRow();

            var raidwide = timelineService.NextRaidwide;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(1, 0.3f, 0.3f, 1), Loc.T(LocalizedStrings.Debug.Raidwide, "Raidwide"));
            ImGui.TableNextColumn();
            ImGui.Text(raidwide?.Name ?? "-");
            ImGui.TableNextColumn();
            if (raidwide.HasValue)
            {
                var timeColor = GetTimeColor(raidwide.Value.SecondsUntil);
                ImGui.TextColored(timeColor, $"{raidwide.Value.SecondsUntil:F1}s");
            }
            else
            {
                ImGui.Text("-");
            }
            ImGui.TableNextColumn();
            DrawImminenceStatus(raidwide);

            var tankbuster = timelineService.NextTankBuster;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(1, 0.6f, 0, 1), Loc.T(LocalizedStrings.Debug.TankBuster, "TankBuster"));
            ImGui.TableNextColumn();
            ImGui.Text(tankbuster?.Name ?? "-");
            ImGui.TableNextColumn();
            if (tankbuster.HasValue)
            {
                var timeColor = GetTimeColor(tankbuster.Value.SecondsUntil);
                ImGui.TextColored(timeColor, $"{tankbuster.Value.SecondsUntil:F1}s");
            }
            else
            {
                ImGui.Text("-");
            }
            ImGui.TableNextColumn();
            DrawImminenceStatus(tankbuster);

            ImGui.EndTable();
        }
    }

    private static void DrawUpcomingMechanics(ITimelineService timelineService)
    {
        ImGui.Text(Loc.T(LocalizedStrings.Debug.UpcomingMechanics, "Upcoming Mechanics (30s)"));
        ImGui.Separator();

        if (!timelineService.IsActive)
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), Loc.T(LocalizedStrings.Debug.NoActiveTimeline, "No active timeline"));
            return;
        }

        var upcoming = timelineService.GetUpcomingMechanics(30f);

        if (upcoming.Count == 0)
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), Loc.T(LocalizedStrings.Debug.NoMechanicsInNext30s, "No mechanics in the next 30 seconds"));
            return;
        }

        if (ImGui.BeginTable("UpcomingTable", 3, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.RowBg))
        {
            ImGui.TableSetupColumn("Time", ImGuiTableColumnFlags.WidthFixed, 60);
            ImGui.TableSetupColumn("Type", ImGuiTableColumnFlags.WidthFixed, 100);
            ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableHeadersRow();

            foreach (var mechanic in upcoming)
            {
                ImGui.TableNextRow();

                ImGui.TableNextColumn();
                var timeColor = GetTimeColor(mechanic.SecondsUntil);
                ImGui.TextColored(timeColor, $"{mechanic.SecondsUntil:F1}s");

                ImGui.TableNextColumn();
                var typeColor = GetTypeColor(mechanic.Type);
                ImGui.TextColored(typeColor, mechanic.Type.ToString());

                ImGui.TableNextColumn();
                ImGui.Text(mechanic.Name);
            }

            ImGui.EndTable();
        }
    }

    private static void DrawImminenceStatus(MechanicPrediction? prediction)
    {
        if (!prediction.HasValue)
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), "-");
            return;
        }

        var seconds = prediction.Value.SecondsUntil;

        if (seconds <= 3f)
        {
            ImGui.TextColored(new Vector4(1, 0, 0, 1), Loc.T(LocalizedStrings.Debug.Imminent, "IMMINENT!"));
        }
        else if (seconds <= 8f)
        {
            ImGui.TextColored(new Vector4(1, 1, 0, 1), Loc.T(LocalizedStrings.Debug.PreShield, "Pre-shield"));
        }
        else if (seconds <= 15f)
        {
            ImGui.TextColored(new Vector4(0, 1, 0, 1), Loc.T(LocalizedStrings.Debug.Prepare, "Prepare"));
        }
        else
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1), Loc.T(LocalizedStrings.Debug.Upcoming, "Upcoming"));
        }
    }

    private static Vector4 GetTimeColor(float seconds)
    {
        if (seconds <= 3f)
            return new Vector4(1, 0, 0, 1);
        if (seconds <= 8f)
            return new Vector4(1, 1, 0, 1);
        if (seconds <= 15f)
            return new Vector4(0, 1, 0, 1);
        return new Vector4(0.7f, 0.7f, 0.7f, 1);
    }

    private static Vector4 GetTypeColor(TimelineEntryType type)
    {
        return type switch
        {
            TimelineEntryType.Raidwide => new Vector4(1, 0.3f, 0.3f, 1),
            TimelineEntryType.TankBuster => new Vector4(1, 0.6f, 0, 1),
            TimelineEntryType.Stack => new Vector4(0.3f, 0.3f, 1, 1),
            TimelineEntryType.Spread => new Vector4(0.6f, 0, 1, 1),
            TimelineEntryType.Adds => new Vector4(0, 0.8f, 0.8f, 1),
            TimelineEntryType.Enrage => new Vector4(1, 0, 0, 1),
            TimelineEntryType.Phase => new Vector4(0, 1, 0.5f, 1),
            _ => new Vector4(0.7f, 0.7f, 0.7f, 1),
        };
    }
}
