using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Localization;
using Daedalus.Rotation.CirceCore.Context;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Windows.Debug;

namespace Daedalus.Windows.Debug.Tabs;

public static class CirceTab
{
    public static void Draw(CirceDebugState? state, Configuration config)
    {
        if (state == null)
        {
            ImGui.TextColored(new Vector4(1f, 0.5f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.RedMageNotActive, "Red Mage rotation not active."));
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.SwitchToRedMage, "Switch to Red Mage to see debug info."));
            return;
        }

        DrawManaSection(state);
        ImGui.Spacing();

        DrawMeleeComboSection(state);
        ImGui.Spacing();

        DrawBuffSection(state);
        ImGui.Spacing();

        DrawCooldownSection(state);
        ImGui.Spacing();

        DrawTargetSection(state);
    }

    private static void DrawManaSection(CirceDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Mana, "Mana"), "RdmManaTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Phase, "Phase:"));
            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(0.8f, 0.8f, 1f, 1f), state.Phase);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.BlackMana, "Black Mana:"));
            ImGui.TableNextColumn();
            var blackPercent = state.BlackMana / 100f;
            ImGui.ProgressBar(blackPercent, new Vector2(-1, 0), $"{state.BlackMana}/100");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.WhiteMana, "White Mana:"));
            ImGui.TableNextColumn();
            var whitePercent = state.WhiteMana / 100f;
            ImGui.ProgressBar(whitePercent, new Vector2(-1, 0), $"{state.WhiteMana}/100");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Imbalance, "Imbalance:"));
            ImGui.TableNextColumn();
            var imbalanceColor = System.Math.Abs(state.ManaImbalance) >= 30 ? new Vector4(1f, 0.5f, 0.5f, 1f)
                : System.Math.Abs(state.ManaImbalance) >= 20 ? new Vector4(1f, 1f, 0.5f, 1f)
                : new Vector4(0.5f, 1f, 0.5f, 1f);
            var imbalanceText = state.ManaImbalance > 0 ? $"+{state.ManaImbalance} Black" : state.ManaImbalance < 0 ? $"+{-state.ManaImbalance} White" : Loc.T(LocalizedStrings.Debug.Balanced, "Balanced");
            ImGui.TextColored(imbalanceColor, imbalanceText);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ManaStacks, "Mana Stacks:"));
            ImGui.TableNextColumn();
            var stackColor = state.ManaStacks >= 3 ? new Vector4(0.5f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(stackColor, $"{state.ManaStacks}/3");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.MeleeReady, "Melee Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.CanStartMeleeCombo);
        }, 140f);
    }

    private static void DrawMeleeComboSection(CirceDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.MeleeCombo, "Melee Combo"), "RdmComboTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.InCombo, "In Combo:"));
            ImGui.TableNextColumn();
            if (state.IsInMeleeCombo)
            {
                ImGui.TextColored(new Vector4(1f, 0.6f, 0.8f, 1f), $"Yes - {state.MeleeComboStep}");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.FinisherReady, "Finisher Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.IsFinisherReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ScorchReady, "Scorch Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.IsScorchReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ResolutionReady, "Resolution Ready:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.IsResolutionReady);
        }, 140f);
    }

    private static void DrawBuffSection(CirceDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Buffs, "Buffs"), "RdmBuffTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Dualcast, "Dualcast:"));
            ImGui.TableNextColumn();
            if (state.HasDualcast)
            {
                ImGui.TextColored(new Vector4(0.5f, 1f, 0.5f, 1f), $"{state.DualcastRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.VerfireReady, "Verfire Ready:"));
            ImGui.TableNextColumn();
            if (state.HasVerfire)
            {
                ImGui.TextColored(new Vector4(1f, 0.5f, 0.2f, 1f), $"{state.VerfireRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.VerstoneReady, "Verstone Ready:"));
            ImGui.TableNextColumn();
            if (state.HasVerstone)
            {
                ImGui.TextColored(new Vector4(0.9f, 0.9f, 0.7f, 1f), $"{state.VerstoneRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Embolden, "Embolden:"));
            ImGui.TableNextColumn();
            if (state.HasEmbolden)
            {
                ImGui.TextColored(new Vector4(1f, 0.6f, 0.2f, 1f), $"{state.EmboldenRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.JobInactiveLabel, "Inactive"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Manafication, "Manafication:"));
            ImGui.TableNextColumn();
            if (state.HasManafication)
            {
                ImGui.TextColored(new Vector4(0.8f, 0.5f, 1f, 1f), $"{state.ManaficationRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.JobInactiveLabel, "Inactive"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Acceleration, "Acceleration:"));
            ImGui.TableNextColumn();
            if (state.HasAcceleration)
            {
                ImGui.TextColored(new Vector4(0.5f, 1f, 0.8f, 1f), $"{state.AccelerationRemaining:F1}s");
            }
            else
            {
                ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.No, "No"));
            }

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.GrandImpact, "Grand Impact:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasGrandImpactReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Prefulgence, "Prefulgence:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasPrefulgenceReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ThornedFlourish, "Thorned Flourish:"));
            ImGui.TableNextColumn();
            DrawProcStatus(state.HasThornedFlourish);
        }, 140f);
    }

    private static void DrawCooldownSection(CirceDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.Cooldowns, "Cooldowns"), "RdmCooldownTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Mp, "MP:"));
            ImGui.TableNextColumn();
            var mpPercent = state.MaxMp > 0 ? (float)state.CurrentMp / state.MaxMp : 0;
            ImGui.ProgressBar(mpPercent, new Vector2(-1, 0), $"{state.CurrentMp:N0}/{state.MaxMp:N0}");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Fleche, "Fleche:"));
            ImGui.TableNextColumn();
            DrawReadyStatus(state.FlecheReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.ContreSixte, "Contre Sixte:"));
            ImGui.TableNextColumn();
            DrawReadyStatus(state.ContreSixteReady);

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.CorpsACorps, "Corps-a-corps:"));
            ImGui.TableNextColumn();
            var corpsColor = state.CorpsACorpsCharges >= 2 ? new Vector4(0.5f, 1f, 0.5f, 1f) : state.CorpsACorpsCharges >= 1 ? new Vector4(1f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(corpsColor, $"{state.CorpsACorpsCharges}/2");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Engagement, "Engagement:"));
            ImGui.TableNextColumn();
            var engageColor = state.EngagementCharges >= 2 ? new Vector4(0.5f, 1f, 0.5f, 1f) : state.EngagementCharges >= 1 ? new Vector4(1f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(engageColor, $"{state.EngagementCharges}/2");

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.Acceleration, "Acceleration:"));
            ImGui.TableNextColumn();
            var accelColor = state.AccelerationCharges >= 2 ? new Vector4(0.5f, 1f, 0.5f, 1f) : state.AccelerationCharges >= 1 ? new Vector4(1f, 1f, 0.5f, 1f) : new Vector4(0.7f, 0.7f, 0.7f, 1f);
            ImGui.TextColored(accelColor, $"{state.AccelerationCharges}/2");
        }, 140f);
    }

    private static void DrawTargetSection(CirceDebugState state)
    {
        DebugTabHelpers.DrawSection(Loc.T(LocalizedStrings.Debug.TargetLabel, "Target"), "RdmTargetTable", () =>
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text(Loc.T(LocalizedStrings.Debug.TargetLabel, "Target:"));
            ImGui.TableNextColumn();
            ImGui.Text(state.CurrentTarget);

            EnemyPackDebugHelper.DrawEnemyPackTableRows(state, JobAoERadiusYalms.Caster);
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

    private static void DrawReadyStatus(bool isReady)
    {
        if (isReady)
        {
            ImGui.TextColored(new Vector4(0.5f, 1f, 0.5f, 1f), Loc.T(LocalizedStrings.Debug.Ready, "Ready"));
        }
        else
        {
            ImGui.TextDisabled(Loc.T(LocalizedStrings.Debug.OnCd, "On CD"));
        }
    }
}
