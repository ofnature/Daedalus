using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Localization;

namespace Daedalus.Windows.Config;

public static class ConfigUIHelpers
{
    private const float SliderWidth = 200f;
    private const float SmallSliderWidth = 150f;

    public static readonly Vector4 AccentBlue = new(0.4f, 0.8f, 1.0f, 1.0f);

    public static readonly Vector4 SearchHighlightColor = new(1.0f, 0.9f, 0.4f, 1.0f);

    /// <summary>Set by ConfigWindow.</summary>
    public static string? CurrentSearchQuery { get; set; }

    /// <summary>Set by ConfigWindow.</summary>
    public static ITextureProvider? TextureProvider { get; set; }

    // Keys are the display names passed to JobHeader.
    private static readonly Dictionary<string, uint> JobNameToId = new(StringComparer.OrdinalIgnoreCase)
    {
        { "White Mage",    JobRegistry.WhiteMage },
        { "Scholar",       JobRegistry.Scholar },
        { "Astrologian",   JobRegistry.Astrologian },
        { "Sage",          JobRegistry.Sage },
        { "Paladin",       JobRegistry.Paladin },
        { "Warrior",       JobRegistry.Warrior },
        { "Dark Knight",   JobRegistry.DarkKnight },
        { "Gunbreaker",    JobRegistry.Gunbreaker },
        { "Dragoon",       JobRegistry.Dragoon },
        { "Ninja",         JobRegistry.Ninja },
        { "Samurai",       JobRegistry.Samurai },
        { "Monk",          JobRegistry.Monk },
        { "Reaper",        JobRegistry.Reaper },
        { "Viper",         JobRegistry.Viper },
        { "Bard",          JobRegistry.Bard },
        { "Machinist",     JobRegistry.Machinist },
        { "Dancer",        JobRegistry.Dancer },
        { "Black Mage",    JobRegistry.BlackMage },
        { "Summoner",      JobRegistry.Summoner },
        { "Red Mage",      JobRegistry.RedMage },
        { "Pictomancer",   JobRegistry.Pictomancer },
    };

    #region Job Header Colors

    public static readonly Vector4 WhiteMageColor = new(1.0f, 1.0f, 0.8f, 1.0f);
    public static readonly Vector4 ScholarColor = new(0.8f, 0.9f, 1.0f, 1.0f);
    public static readonly Vector4 AstrologianColor = new(1.0f, 0.9f, 0.6f, 1.0f);
    public static readonly Vector4 SageColor = new(0.6f, 1.0f, 0.8f, 1.0f);

    public static readonly Vector4 PaladinColor = new(0.9f, 0.9f, 1.0f, 1.0f);
    public static readonly Vector4 WarriorColor = new(1.0f, 0.6f, 0.5f, 1.0f);
    public static readonly Vector4 DarkKnightColor = new(0.7f, 0.5f, 0.8f, 1.0f);
    public static readonly Vector4 GunbreakerColor = new(0.6f, 0.7f, 0.9f, 1.0f);

    public static readonly Vector4 DragoonColor = new(0.4f, 0.5f, 0.9f, 1.0f);
    public static readonly Vector4 NinjaColor = new(0.7f, 0.3f, 0.5f, 1.0f);
    public static readonly Vector4 SamuraiColor = new(0.9f, 0.5f, 0.3f, 1.0f);
    public static readonly Vector4 MonkColor = new(0.8f, 0.7f, 0.3f, 1.0f);
    public static readonly Vector4 ReaperColor = new(0.6f, 0.3f, 0.4f, 1.0f);
    public static readonly Vector4 ViperColor = new(0.4f, 0.7f, 0.4f, 1.0f);

    public static readonly Vector4 BeastmasterColor = new(0.78f, 0.60f, 0.30f, 1.0f);

    public static readonly Vector4 BardColor = new(0.6f, 0.8f, 0.5f, 1.0f);
    public static readonly Vector4 MachinistColor = new(0.5f, 0.8f, 0.9f, 1.0f);
    public static readonly Vector4 DancerColor = new(0.9f, 0.7f, 0.8f, 1.0f);

    public static readonly Vector4 BlackMageColor = new(0.6f, 0.4f, 0.8f, 1.0f);
    public static readonly Vector4 SummonerColor = new(0.3f, 0.7f, 0.5f, 1.0f);
    public static readonly Vector4 RedMageColor = new(0.9f, 0.4f, 0.5f, 1.0f);
    public static readonly Vector4 PictomancerColor = new(0.8f, 0.6f, 0.9f, 1.0f);

    #endregion

    #region Headers

    public static void JobHeader(string jobName, string deityName, Vector4 color)
    {
        if (TextureProvider != null && JobNameToId.TryGetValue(jobName, out var jobId))
        {
            var iconId = JobRegistry.GetJobIconId(jobId);
            if (iconId != 0)
            {
                var wrap = TextureProvider.GetFromGameIcon(new GameIconLookup(iconId)).GetWrapOrEmpty();
                ImGui.Image(wrap.Handle, new Vector2(20, 20));
                ImGui.SameLine();
            }
        }

        var headerText = Loc.TFormat(LocalizedStrings.Helpers.JobHeaderFormat, "{0} ({1}) Settings", deityName, jobName);
        ImGui.TextColored(color, headerText);
        ImGui.Spacing();
    }

    public static bool SectionHeader(string label, bool defaultOpen = true)
    {
        var flags = defaultOpen ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
        return ImGui.CollapsingHeader(label, flags);
    }

    public static bool SectionHeader(string label, string idSuffix, bool defaultOpen = true)
    {
        var flags = defaultOpen ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None;
        return ImGui.CollapsingHeader($"{label}##{idSuffix}", flags);
    }

    public static void SectionLabel(string label)
    {
        ImGui.TextDisabled(label);
    }

    #endregion

    #region Checkboxes

    public static bool ToggleCheckbox(string label, ref bool value, string? description, Action save)
    {
        var changed = ImGui.Checkbox(label, ref value);
        if (changed)
            save();

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return changed;
    }

    public static bool ToggleCheckboxSameLine(string label, ref bool value, Action save)
    {
        ImGui.SameLine();
        var changed = ImGui.Checkbox(label, ref value);
        if (changed)
            save();
        return changed;
    }

    /// <summary>With a non-zero actionId, draws the action icon and a game-data tooltip.</summary>
    public static void Toggle(string label, Func<bool> get, Action<bool> set, string? tooltip, Action save, uint actionId = 0)
    {
        if (actionId != 0)
        {
            var data = GameDataLocalizer.Instance?.GetActionTooltipData(actionId);
            if (data != null && TextureProvider != null && data.IconId != 0)
            {
                var wrap = TextureProvider.GetFromGameIcon(new GameIconLookup(data.IconId)).GetWrapOrEmpty();
                ImGui.Image(wrap.Handle, new Vector2(16, 16));
                ImGui.SameLine(0, 4);
            }

            var val = get();
            var changed = ImGui.Checkbox(label, ref val);
            if (changed)
            {
                set(val);
                save();
            }

            if (data != null && ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.Text($"{data.Name} (ID: {data.ActionId}) [{(data.IsGcd ? Loc.T(LocalizedStrings.Helpers.TooltipGcd, "GCD") : Loc.T(LocalizedStrings.Helpers.TooltipOgcd, "oGCD"))}]");
                ImGui.Text($"{Loc.T(LocalizedStrings.Helpers.TooltipCast, "Cast:")} {data.CastTime:F1}s   {Loc.T(LocalizedStrings.Helpers.TooltipRecast, "Recast:")} {data.RecastTime:F1}s");
                ImGui.Text($"{Loc.T(LocalizedStrings.Helpers.TooltipRange, "Range:")} {data.Range}y   {Loc.T(LocalizedStrings.Helpers.TooltipAoE, "AoE:")} {data.EffectRange}y");
                ImGui.EndTooltip();
            }
        }
        else
        {
            // set() must run before save(): save refreshes the rotation-facing config copy and writes to disk.
            var val = get();
            if (ToggleCheckbox(label, ref val, tooltip, () => { }))
            {
                set(val);
                save();
            }
        }
    }

    public static void BeginDisabledGroup(bool disabled)
    {
        ImGui.BeginDisabled(disabled);
    }

    public static void EndDisabledGroup()
    {
        ImGui.EndDisabled();
    }

    #endregion

    #region Sliders

    /// <summary>value is 0 to 1, shown as 0-100%.</summary>
    public static float ThresholdSlider(string label, float value, float min, float max, string? description, Action save, Action<float>? setter = null)
    {
        var displayValue = value * 100f;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderFloat(label, ref displayValue, min, max, "%.0f%%"))
        {
            var newValue = displayValue / 100f;
            setter?.Invoke(newValue);
            save();
            if (!string.IsNullOrEmpty(description))
                ImGui.TextDisabled(description);
            return newValue;
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return value;
    }

    /// <summary>value is 0 to 1, shown as 0-100%.</summary>
    public static float ThresholdSliderSmall(string label, float value, float min, float max, string? description, Action save, Action<float>? setter = null)
    {
        var displayValue = value * 100f;
        ImGui.SetNextItemWidth(SmallSliderWidth);
        if (ImGui.SliderFloat(label, ref displayValue, min, max, "%.0f%%"))
        {
            var newValue = displayValue / 100f;
            setter?.Invoke(newValue);
            save();
            if (!string.IsNullOrEmpty(description))
                ImGui.TextDisabled(description);
            return newValue;
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return value;
    }

    public static int IntSlider(string label, int value, int min, int max, string? description, Action save, Action<int>? setter = null)
    {
        var localValue = value;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderInt(label, ref localValue, min, max))
        {
            setter?.Invoke(localValue);
            save();
            if (!string.IsNullOrEmpty(description))
                ImGui.TextDisabled(description);
            return localValue;
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return value;
    }

    public static int IntSliderSmall(string label, int value, int min, int max, string? description, Action save, Action<int>? setter = null)
    {
        var localValue = value;
        ImGui.SetNextItemWidth(SmallSliderWidth);
        if (ImGui.SliderInt(label, ref localValue, min, max))
        {
            setter?.Invoke(localValue);
            save();
            if (!string.IsNullOrEmpty(description))
                ImGui.TextDisabled(description);
            return localValue;
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return value;
    }

    public static float FloatSlider(string label, float value, float min, float max, string format, string? description, Action save, Action<float>? setter = null)
    {
        var localValue = value;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderFloat(label, ref localValue, min, max, format))
        {
            setter?.Invoke(localValue);
            save();
            if (!string.IsNullOrEmpty(description))
                ImGui.TextDisabled(description);
            return localValue;
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return value;
    }

    #endregion

    #region Combos

    public static bool EnumCombo<T>(string label, ref T value, string? description, Action save) where T : struct, Enum
    {
        var names = Enum.GetNames<T>();
        var currentIndex = Array.IndexOf(Enum.GetValues<T>(), value);
        ImGui.SetNextItemWidth(SmallSliderWidth);
        var changed = ImGui.Combo(label, ref currentIndex, names, names.Length);
        if (changed)
        {
            value = Enum.GetValues<T>()[currentIndex];
            save();
        }

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return changed;
    }

    public static bool StringCombo(string label, ref int index, string[] options, string? description, Action save)
    {
        ImGui.SetNextItemWidth(SliderWidth);
        var changed = ImGui.Combo(label, ref index, options, options.Length);
        if (changed)
            save();

        if (!string.IsNullOrEmpty(description))
            ImGui.TextDisabled(description);

        return changed;
    }

    #endregion

    #region Layout Helpers

    public static void Spacing()
    {
        ImGui.Spacing();
    }

    public static void Separator()
    {
        ImGui.Separator();
    }

    public static void BeginIndent()
    {
        ImGui.Indent();
    }

    public static void EndIndent()
    {
        ImGui.Unindent();
    }

    public static void WarningText(string text)
    {
        ImGui.TextColored(new Vector4(1f, 0.7f, 0.3f, 1f), text);
    }

    public static void DangerText(string text)
    {
        ImGui.TextColored(new Vector4(1f, 0.5f, 0f, 1f), text);
    }

    public static void InfoTooltip(string tooltipText)
    {
        ImGui.SameLine();
        ImGui.TextDisabled("(?)");
        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.Text(tooltipText);
            ImGui.EndTooltip();
        }
    }

    #endregion

    #region Tree Nodes

    public static bool BeginTreeNode(string label)
    {
        return ImGui.TreeNode(label);
    }

    public static void EndTreeNode()
    {
        ImGui.TreePop();
    }

    #endregion

    #region Search Highlighting

    public static bool IsSearchMatch(string? text)
    {
        if (string.IsNullOrEmpty(CurrentSearchQuery) || string.IsNullOrEmpty(text))
            return false;

        return text.Contains(CurrentSearchQuery, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSearchMatch(string? label, string? description)
    {
        return IsSearchMatch(label) || IsSearchMatch(description);
    }

    /// <summary>When this returns true the caller must call EndSearchHighlight.</summary>
    public static bool BeginSearchHighlight(string? text)
    {
        if (!IsSearchMatch(text))
            return false;

        ImGui.PushStyleColor(ImGuiCol.Text, SearchHighlightColor);
        return true;
    }

    /// <summary>When this returns true the caller must call EndSearchHighlight.</summary>
    public static bool BeginSearchHighlight(string? label, string? description)
    {
        if (!IsSearchMatch(label, description))
            return false;

        ImGui.PushStyleColor(ImGuiCol.Text, SearchHighlightColor);
        return true;
    }

    public static void EndSearchHighlight()
    {
        ImGui.PopStyleColor();
    }

    public static void HighlightedText(string text)
    {
        var highlighted = BeginSearchHighlight(text);
        ImGui.Text(text);
        if (highlighted)
            EndSearchHighlight();
    }

    public static void HighlightedTextDisabled(string text)
    {
        if (IsSearchMatch(text))
        {
            ImGui.TextColored(SearchHighlightColor, text);
        }
        else
        {
            ImGui.TextDisabled(text);
        }
    }

    /// <summary>With a non-zero actionId, draws the action icon and a game-data tooltip.</summary>
    public static bool HighlightedCheckbox(string label, ref bool value, string? description, Action save, uint actionId = 0)
    {
        var highlighted = BeginSearchHighlight(label, description);

        ActionTooltipData? data = null;
        if (actionId != 0)
        {
            data = GameDataLocalizer.Instance?.GetActionTooltipData(actionId);
            if (data != null && TextureProvider != null && data.IconId != 0)
            {
                var wrap = TextureProvider.GetFromGameIcon(new GameIconLookup(data.IconId)).GetWrapOrEmpty();
                ImGui.Image(wrap.Handle, new Vector2(16, 16));
                ImGui.SameLine(0, 4);
            }
        }

        var changed = ImGui.Checkbox(label, ref value);
        if (changed)
            save();

        if (highlighted)
            EndSearchHighlight();

        if (data != null && ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.Text($"{data.Name} (ID: {data.ActionId}) [{(data.IsGcd ? Loc.T(LocalizedStrings.Helpers.TooltipGcd, "GCD") : Loc.T(LocalizedStrings.Helpers.TooltipOgcd, "oGCD"))}]");
            ImGui.Text($"{Loc.T(LocalizedStrings.Helpers.TooltipCast, "Cast:")} {data.CastTime:F1}s   {Loc.T(LocalizedStrings.Helpers.TooltipRecast, "Recast:")} {data.RecastTime:F1}s");
            ImGui.Text($"{Loc.T(LocalizedStrings.Helpers.TooltipRange, "Range:")} {data.Range}y   {Loc.T(LocalizedStrings.Helpers.TooltipAoE, "AoE:")} {data.EffectRange}y");
            ImGui.EndTooltip();
        }

        if (!string.IsNullOrEmpty(description))
            HighlightedTextDisabled(description);

        return changed;
    }

    /// <summary>value is 0 to 1, shown as 0-100%.</summary>
    public static float HighlightedThresholdSlider(string label, float value, float min, float max, string? description, Action save, Action<float>? setter = null)
    {
        var highlighted = BeginSearchHighlight(label, description);

        var displayValue = value * 100f;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderFloat(label, ref displayValue, min, max, "%.0f%%"))
        {
            var newValue = displayValue / 100f;
            setter?.Invoke(newValue);
            save();
            if (highlighted)
                EndSearchHighlight();
            if (!string.IsNullOrEmpty(description))
                HighlightedTextDisabled(description);
            return newValue;
        }

        if (highlighted)
            EndSearchHighlight();

        if (!string.IsNullOrEmpty(description))
            HighlightedTextDisabled(description);

        return value;
    }

    public static int HighlightedIntSlider(string label, int value, int min, int max, string? description, Action save, Action<int>? setter = null)
    {
        var highlighted = BeginSearchHighlight(label, description);

        var localValue = value;
        ImGui.SetNextItemWidth(SliderWidth);
        if (ImGui.SliderInt(label, ref localValue, min, max))
        {
            setter?.Invoke(localValue);
            save();
            if (highlighted)
                EndSearchHighlight();
            if (!string.IsNullOrEmpty(description))
                HighlightedTextDisabled(description);
            return localValue;
        }

        if (highlighted)
            EndSearchHighlight();

        if (!string.IsNullOrEmpty(description))
            HighlightedTextDisabled(description);

        return value;
    }

    #endregion
}
