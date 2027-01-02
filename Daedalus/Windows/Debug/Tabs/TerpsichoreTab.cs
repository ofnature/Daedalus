using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Localization;
using Daedalus.Rotation.TerpsichoreCore.Context;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Windows.Debug;

namespace Daedalus.Windows.Debug.Tabs;

/// <summary>Dancer debug tab.</summary>
public static class TerpsichoreTab
{
    public static void Draw(TerpsichoreDebugState? state, Configuration config)
    {
        if (state == null)
        {
            ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.DancerNotActive, "Dancer rotation not active."));
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.SwitchToDancer, "Switch to Dancer to see debug info."));
            return;
        }

        DrawDanceSection(state);
        ImGui.Spacing();

        DrawGaugeSection(state);
        ImGui.Spacing();

        DrawProcSection(state);
        ImGui.Spacing();

        DrawBuffSection(state);
        ImGui.Spacing();

        DrawTargetSection(state);
    }

    private static void DrawDanceSection(TerpsichoreDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Dance, "Dance"), "DncDanceTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Dancing, "Dancing:"));
            ImGui.TableNextColumn();
            if (state.IsDancing)
            {
                ImGui.TextColored(new Vector4(1f, 0.6f, 0.8f, 1f), $"Yes (Step {state.StepIndex})");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            if (state.IsDancing)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.Text(Loc.T(LocalizedStrings.Debug.NextStep, "Next Step:"));
                ImGui.TableNextColumn();
                ImGui.TextColored(new Vector4(0.5f, 1f, 0.5f, 1f), state.CurrentStep);
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.StandardFinish, "Standard Finish:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasStandardFinish);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TechnicalFinish, "Technical Finish:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasTechnicalFinish);
        }, 140f);
    }

    private static void DrawGaugeSection(TerpsichoreDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Gauge, "Gauge"), "DncGaugeTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Esprit, "Esprit:"));
            ImGui.TableNextColumn();
            var espritPercent = state.Esprit / 100f;
            ImGui.ProgressBar(espritPercent, new Vector2(-1, 0), $"{state.Esprit}/100");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Feathers, "Feathers:"));
            ImGui.TableNextColumn();
            var featherColor = state.Feathers >= 4 ? new Vector4(0.5f, 1f, 0.5f, 1f) : state.Feathers >= 3 ? new Vector4(1f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(featherColor, $"{state.Feathers}/4");
        }, 140f);
    }

    private static void DrawProcSection(TerpsichoreDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Procs, "Procs"), "DncProcTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.SilkenSymmetry, "Silken Symmetry:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasSilkenSymmetry);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.SilkenFlow, "Silken Flow:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasSilkenFlow);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ThreefoldFan, "Threefold Fan:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasThreefoldFanDance);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FourfoldFan, "Fourfold Fan:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasFourfoldFanDance);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FlourishingFinish, "Flourishing Finish:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasFlourishingFinish);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FlourishingStarfall, "Flourishing Starfall:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasFlourishingStarfall);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.LastDance, "Last Dance:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasLastDanceReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FinishingMove, "Finishing Move:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasFinishingMoveReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.DanceOfDawn, "Dance of Dawn:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasDanceOfTheDawnReady);
        }, 140f);
    }

    private static void DrawBuffSection(TerpsichoreDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Buffs, "Buffs"), "DncBuffTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Devilment, "Devilment:"));
            ImGui.TableNextColumn();
            if (state.HasDevilment)
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.2f, 1f), $"{state.DevilmentRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.JobInactiveLabel, "Inactive"));
            }
        }, 140f);
    }

    private static void DrawTargetSection(TerpsichoreDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.TargetPartner, "Target & Partner"), "DncTargetTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.DancePartner, "Dance Partner:"));
            ImGui.TableNextColumn();
            if (state.HasDancePartner)
            {
                ImGui.TextColored(new Vector4(0.5f, 1f, 0.8f, 1f), state.DancePartner);
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.NoneLabel, "None"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TargetLabel, "Target:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.CurrentTarget);

            EnemyPackDebugHelper.DrawEnemyPackTableRows(state, JobAoERadiusYalms.Melee);
        }, 140f);
    }

    private static void DrawProcStatus(bool hasProc)
    {
        if (hasProc)
        {
            ImGui.TextColored(new Vector4(0.5f, 1f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.Ready, "Ready"));
        }
        else
        {
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
        }
    }
}
