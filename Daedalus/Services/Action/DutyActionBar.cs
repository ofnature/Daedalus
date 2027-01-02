using System;

namespace Daedalus.Services.Action;

/// <summary>
/// The five slots a duty fills with its own actions, such as Occult Crescent's phantom actions. An action is usable
/// only while the duty has put it there.
/// </summary>
public static class DutyActionBar
{
    public const int SlotCount = 5;

    /// <summary>Fails closed on a read error.</summary>
    public static unsafe bool Contains(uint actionId)
    {
        if (actionId == 0)
            return false;

        try
        {
            for (ushort i = 0; i < SlotCount; i++)
            {
                if (FFXIVClientStructs.FFXIV.Client.Game.DutyActionManager.GetDutyActionId(i) == actionId)
                    return true;
            }
        }
        catch (Exception)
        {
            // Outside a duty with a bar the read throws.
        }

        return false;
    }
}
