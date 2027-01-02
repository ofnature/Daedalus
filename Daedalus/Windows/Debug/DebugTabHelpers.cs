using System;
using Dalamud.Bindings.ImGui;

namespace Daedalus.Windows.Debug;

public static class DebugTabHelpers
{
    /// <summary>Titled 2-column label/value table; drawRows must call TableNextRow / TableNextColumn itself.</summary>
    public static void DrawSection(string title, string tableName, Action drawRows, float labelWidth = 160f)
    {
        ImGui.Text(title);
        ImGui.Separator();
        if (!ImGui.BeginTable(tableName, 2, ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
            return;
        ImGui.TableSetupColumn("Label", ImGuiTableColumnFlags.WidthFixed, labelWidth);
        ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch);
        drawRows();
        ImGui.EndTable();
    }
}
