using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Localization;
using Daedalus.Rotation.AthenaCore.Context;
using Daedalus.Services.Debug;
using Daedalus.Windows.Debug;

namespace Daedalus.Windows.Debug.Tabs;

/// <summary>Scholar debug tab.</summary>
public static class ScholarTab
{
    public static void Draw(AthenaDebugState? athenaState, Configuration config)
    {
        if (athenaState == null)
        {
            ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.ScholarNotActive, "Scholar rotation not active."));
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.SwitchToScholar, "Switch to Scholar to see debug info."));
            return;
        }

        DrawResourcesSection(athenaState);
        ImGui.Spacing();

        DrawFairySection(athenaState);
        ImGui.Spacing();

        DrawHealingSection(athenaState);
        ImGui.Spacing();

        DrawDpsSection(athenaState);
    }

    private static void DrawResourcesSection(AthenaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Resources, "Resources"), "SchResourcesTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Aetherflow, "Aetherflow:"));
            ImGui.TableNextColumn();
            var stackColor = state.AetherflowStacks switch
            {
                0 => new Vector4(1f, 0.5f, 0.5f, 1f),
                1 => new Vector4(1f, 1f, 0.5f, 1f),
                2 => new Vector4(0.7f, 1f, 0.7f, 1f),
                3 => new Vector4(0.5f, 1f, 0.5f, 1f),
                _ => new Vector4(1f, 1f, 1f, 1f)
            };
            ImGui.TextColored(stackColor, $"{state.AetherflowStacks}/3");
            ImGui.SameLine();
            ImGui.TextDisabled($"({state.AetherflowState})");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FairyGauge, "Fairy Gauge:"));
            ImGui.TableNextColumn();
            var gaugePercent = state.FairyGauge / 100f;
            ImGui.ProgressBar(gaugePercent, new Vector2(-1, 0), $"{state.FairyGauge}/100");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.PlayerHpLabel, "Player HP:"));
            ImGui.TableNextColumn();
            var hpColor = state.PlayerHpPercent < 0.5f ? new Vector4(1f, 0.5f, 0.5f, 1f)
                : state.PlayerHpPercent < 0.8f ? new Vector4(1f, 1f, 0.5f, 1f)
                : new Vector4(0.5f, 1f, 0.5f, 1f);
            ImGui.TextColored(hpColor, $"{state.PlayerHpPercent:P0}");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.PartyLabel, "Party:"));
            ImGui.TableNextColumn();
            ImGui.Text($"{state.PartyValidCount}/{state.PartyListCount} {Loc.T(LocalizedStrings.Debug.ValidLabel, "valid")}");
        }, 140f);
    }

    private static void DrawFairySection(AthenaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Fairy, "Fairy"), "SchFairyTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FairyState, "Fairy State:"));
            ImGui.TableNextColumn();
            var fairyColor = state.FairyState switch
            {
                "Eos" => new Vector4(0.5f, 1f, 0.5f, 1f),
                "Seraph" => new Vector4(1f, 0.8f, 0.5f, 1f),
                "Seraphism" => new Vector4(1f, 0.6f, 0.8f, 1f),
                "Dissipated" => new Vector4(0.7f, 0.7f, 0.7f, 1f),
                _ => new Vector4(1f, 0.5f, 0.5f, 1f)
            };
            ImGui.TextColored(fairyColor, state.FairyState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FeyUnion, "Fey Union:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.FeyUnionState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Seraph, "Seraph:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.SeraphState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Dissipation, "Dissipation:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.DissipationState);
        }, 140f);
    }

    private static void DrawHealingSection(AthenaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Healing, "Healing"), "SchHealingTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.SingleHealLabel, "Single Heal:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.SingleHealState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.AoEHealLabel, "AoE Heal:"));
            ImGui.TableNextColumn();
            ImGui.Text(Loc.TFormat(LocalizedStrings.Debug.InjuredFormat, "{0} ({1} injured)", state.AoEHealState, state.AoEInjuredCount));

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Lustrate, "Lustrate:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.LustrateState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Indomitability, "Indomitability:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.IndomitabilityState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Excogitation, "Excogitation:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.ExcogitationState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.SacredSoil, "Sacred Soil:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.SacredSoilState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Shields, "Shields:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.ShieldState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.EmergencyTactics, "Emergency Tactics:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.EmergencyTacticsState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Deployment, "Deployment:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.DeploymentState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Recitation, "Recitation:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.RecitationState);

            if (state.LastHealAmount > 0)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.Text(Loc.T(LocalizedStrings.Debug.LastHeal, "Last Heal:"));
                ImGui.TableNextColumn();
                ImGui.Text(Loc.TFormat(LocalizedStrings.Debug.HpFormat, "{0:N0} HP", state.LastHealAmount));
                if (!string.IsNullOrEmpty(state.LastHealStats))
                {
                    ImGui.TextDisabled(state.LastHealStats);
                }
            }
        }, 140f);
    }

    private static void DrawDpsSection(AthenaDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.DpsSection, "DPS"), "SchDpsTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.PlannedActionLabel, "Planned Action:"));
            ImGui.TableNextColumn();
            var actionColor = state.PlannedAction != "None" ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(actionColor, state.PlannedAction);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.DpsStateLabel, "DPS State:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.DpsState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.DoT, "DoT:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.DotState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.AoEDpsLabel, "AoE DPS:"));
            ImGui.TableNextColumn();
            ImGui.Text(Loc.TFormat(LocalizedStrings.Debug.EnemiesFormat, "{0} ({1} enemies)", state.AoEDpsState, state.AoEDpsEnemyCount));

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ChainStratagem, "Chain Stratagem:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.ChainStratagemState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.EnergyDrain, "Energy Drain:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.EnergyDrainState);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.LucidDreaming, "Lucid Dreaming:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.LucidState);
        }, 140f);

        ImGui.Spacing();
        if (state.RaiseState != "Idle" || state.RaiseTarget != "None")
        {
            ImGui.TextColored(new Vector4(1f, 0.8f, 0.5f, 1f), $"{Loc.T(LocalizedStrings.Debug.RaiseLabel, "Raise:")} {state.RaiseState}");
            if (!string.IsNullOrEmpty(state.RaiseTarget) && state.RaiseTarget != "None")
            {
                ImGui.SameLine();
                ImGui.TextDisabled($"→ {state.RaiseTarget}");
            }
        }

        if (state.EsunaState != "Idle" || state.EsunaTarget != "None")
        {
            ImGui.TextColored(new Vector4(0.5f, 1f, 1f, 1f), $"{Loc.T(LocalizedStrings.Debug.EsunaLabel, "Esuna:")} {state.EsunaState}");
            if (!string.IsNullOrEmpty(state.EsunaTarget) && state.EsunaTarget != "None")
            {
                ImGui.SameLine();
                ImGui.TextDisabled($"→ {state.EsunaTarget}");
            }
        }
    }
}
