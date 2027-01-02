using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Daedalus.Services.Beastmaster;

/// <summary>Reads and clicks the Crucible's game windows.</summary>
internal static unsafe class CrucibleAddons
{
    /// <summary>Null unless the window is on screen.</summary>
    public static AtkUnitBase* Visible(string name)
    {
        var manager = RaptureAtkUnitManager.Instance();
        var unit = manager == null ? null : manager->GetAddonByName(name);
        return unit != null && unit->IsVisible ? unit : null;
    }

    /// <summary>Line breaks become " / "; "" when the value is not a string.</summary>
    public static string Text(AtkUnitBase* unit, int index)
    {
        if (index >= unit->AtkValuesCount)
            return "";
        var value = unit->AtkValues[index];
        return value.String.Value == null
            ? ""
            : Dalamud.Memory.MemoryHelper.ReadSeStringNullTerminated((nint)value.String.Value).TextValue.Replace("\n", " / ");
    }

    /// <summary>Text node by node id; "" when there is none.</summary>
    public static string NodeText(AtkUnitBase* unit, uint nodeId)
    {
        var node = unit->UldManager.SearchNodeById(nodeId);
        var text = node == null ? null : node->GetAsAtkTextNode();
        return text == null ? "" : text->NodeText.ToString().Trim();
    }

    public static bool Bool(AtkUnitBase* unit, int index) =>
        index < unit->AtkValuesCount && unit->AtkValues[index].Type == AtkValueType.Bool && unit->AtkValues[index].Byte != 0;

    /// <summary>0 when the value is not an int or uint.</summary>
    public static long Number(AtkUnitBase* unit, int index)
    {
        if (index >= unit->AtkValuesCount)
            return 0;
        var value = unit->AtkValues[index];
        return value.Type switch
        {
            AtkValueType.UInt => value.UInt,
            AtkValueType.Int => value.Int,
            _ => 0,
        };
    }

    /// <summary>
    /// Callback with mixed value types: int, uint, or null for an empty value. The Crucible item
    /// menu answers "Use" with [i0, i0, u0, -, -].
    /// </summary>
    public static void FireMixed(AtkUnitBase* unit, params object?[] parts)
    {
        var values = stackalloc AtkValue[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            values[i] = default;
            switch (parts[i])
            {
                case int n:
                    values[i].Type = AtkValueType.Int;
                    values[i].Int = n;
                    break;
                case uint u:
                    values[i].Type = AtkValueType.UInt;
                    values[i].UInt = u;
                    break;
                default:
                    values[i].Type = AtkValueType.Undefined;
                    break;
            }
        }

        unit->FireCallback((uint)parts.Length, values, true);
    }

    /// <summary>Sends the window the same click the player's would, with integer arguments.</summary>
    public static void Fire(AtkUnitBase* unit, params int[] ints)
    {
        var values = stackalloc AtkValue[ints.Length];
        for (var i = 0; i < ints.Length; i++)
        {
            values[i] = default;
            values[i].Type = AtkValueType.Int;
            values[i].Int = ints[i];
        }

        unit->FireCallback((uint)ints.Length, values, true);
    }
}
