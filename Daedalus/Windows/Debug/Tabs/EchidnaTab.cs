using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Localization;
using Daedalus.Rotation.EchidnaCore.Context;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Windows.Debug;

namespace Daedalus.Windows.Debug.Tabs;

public static class EchidnaTab
{
    public static void Draw(EchidnaDebugState? state, Configuration config)
    {
        if (state == null)
        {
            ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.ViperNotActive, "Viper rotation not active."));
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.SwitchToViper, "Switch to Viper to see debug info."));
            return;
        }

        DrawGaugeSection(state);
        ImGui.Spacing();

        DrawReawakenSection(state);
        ImGui.Spacing();

        DrawBuffSection(state);
        ImGui.Spacing();

        DrawVenomSection(state);
        ImGui.Spacing();

        DrawPositionalSection(state);
    }

    private static void DrawGaugeSection(EchidnaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Gauge, "Gauge"), "VprGaugeTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.SerpentOffering, "Serpent Offering:"));
            ImGui.TableNextColumn();
            var offeringPercent = state.SerpentOffering / 100f;
            ImGui.ProgressBar(offeringPercent, new Vector2(-1, 0), $"{state.SerpentOffering}/100");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.RattlingCoils, "Rattling Coils:"));
            ImGui.TableNextColumn();
            var coilColor = state.RattlingCoils >= 3 ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(coilColor, $"{state.RattlingCoils}/3");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Combo, "Combo:"));
            ImGui.TableNextColumn();
            var comboColor = state.ComboStep > 0 ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(comboColor, state.ComboStep > 0 ? $"Step {state.ComboStep}" : Loc.T(LocalizedStrings.Debug.NoneLabel, "None"));

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.DreadCombo, "Dread Combo:"));
            ImGui.TableNextColumn();
            var dreadColor = state.DreadCombo != 0 ? new Vector4(0.8f, 0.5f, 1f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(dreadColor, state.DreadCombo.ToString());
        }, 140f);
    }

    private static void DrawReawakenSection(EchidnaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Reawaken, "Reawaken"), "VprReawakenTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Reawaken, "Reawaken:"));
            ImGui.TableNextColumn();
            var reawakenColor = state.IsReawakened ? new Vector4(0.5f, 1f, 0.8f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(reawakenColor, state.GetReawakenState());

            if (state.IsReawakened)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.Text(Loc.T(LocalizedStrings.Debug.AnguineTribute, "Anguine Tribute:"));
                ImGui.TableNextColumn();
                var tributeColor = state.AnguineTribute > 0 ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
                ImGui.TextColored(tributeColor, $"{state.AnguineTribute}");
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ReadyToReawaken, "Ready to Reawaken:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasReadyToReawaken);
        }, 140f);
    }

    private static void DrawBuffSection(EchidnaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Buffs, "Buffs"), "VprBuffTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.HuntersInstinct, "Hunter's Instinct:"));
            ImGui.TableNextColumn();
            if (state.HasHuntersInstinct)
            {
                var color = state.HuntersInstinctRemaining < 5f ? new Vector4(1f, 0.5f, 0.5f, 1f) : new Vector4(0.5f, 1f, 0.5f, 1f);
                ImGui.TextColored(color, $"{state.HuntersInstinctRemaining:F1}s");
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.JobInactiveLabel, "Inactive"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Swiftscaled, "Swiftscaled:"));
            ImGui.TableNextColumn();
            if (state.HasSwiftscaled)
            {
                var color = state.SwiftscaledRemaining < 5f ? new Vector4(1f, 0.5f, 0.5f, 1f) : new Vector4(0.5f, 1f, 0.5f, 1f);
                ImGui.TextColored(color, $"{state.SwiftscaledRemaining:F1}s");
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.JobInactiveLabel, "Inactive"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.NoxiousGnash, "Noxious Gnash:"));
            ImGui.TableNextColumn();
            if (state.HasNoxiousGnash)
            {
                var color = state.NoxiousGnashRemaining < 6f ? new Vector4(1f, 0.5f, 0.5f, 1f) : new Vector4(0.5f, 1f, 0.5f, 1f);
                ImGui.TextColored(color, $"{state.NoxiousGnashRemaining:F1}s");
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.NotApplied, "Not applied"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.HonedSteel, "Honed Steel:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasHonedSteel);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.HonedReavers, "Honed Reavers:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasHonedReavers);
        }, 140f);
    }

    private static void DrawVenomSection(EchidnaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Venom, "Venom"), "VprVenomTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ActiveVenom, "Active Venom:"));
            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(0.5f, 1f, 0.8f, 1f), state.GetVenomState());

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TwinfangReady, "Twinfang Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasPoisedForTwinfang);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TwinbloodReady, "Twinblood Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasPoisedForTwinblood);
        }, 140f);
    }

    private static void DrawPositionalSection(EchidnaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Positional, "Positional"), "VprPositionalTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Position, "Position:"));
            ImGui.TableNextColumn();
            if (state.TargetHasPositionalImmunity)
            {
                ImGui.TextColored(new Vector4(0.5f, 0.8f, 1f, 1f), Loc.T(LocalizedStrings.Debug.ImmuneOmni, "Immune (omni)"));
            }
            else if (state.IsAtRear)
            {
                ImGui.TextColored(new Vector4(0.5f, 1f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.Rear, "Rear"));
            }
            else if (state.IsAtFlank)
            {
                ImGui.TextColored(new Vector4(1f, 1f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.Flank, "Flank"));
            }
            else
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.Front, "Front"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TrueNorth, "True North:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasTrueNorth);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TargetLabel, "Target:"));
            ImGui.TableNextColumn();
            ImGui.Text(string.IsNullOrEmpty(state.CurrentTarget) ? Loc.T(LocalizedStrings.Debug.NoneLabel, "None") : state.CurrentTarget);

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
