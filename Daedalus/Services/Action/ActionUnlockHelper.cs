using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace Daedalus.Services.Action;

/// <summary>
/// Job-quest and unlock-link gating. Action status 565 alone is not enough: level-synced characters can report
/// another status for quest-locked abilities. As RSR's <c>ActionBasicInfo.IsQuestUnlocked</c>.
/// </summary>
public static unsafe class ActionUnlockHelper
{
    /// <summary>True when the action has no unlock link, or the link or quest is completed.</summary>
    public static bool IsActionQuestUnlocked(IDataManager? dataManager, uint actionId)
    {
        if (dataManager is null)
            return true;

        var row = dataManager.GetExcelSheet<LuminaAction>()?.GetRowOrDefault(actionId);
        if (row is null)
            return true;

        return IsUnlockLinkSatisfied(row.Value.UnlockLink.RowId);
    }

    /// <summary>The shared global-GCD recast group (1-indexed). Actions whose primary cooldown group is the
    /// GCD store their own recast in <c>AdditionalCooldownGroup</c>.</summary>
    private const byte GcdCooldownGroup = 58;

    /// <summary>
    /// The action's own 1-indexed recast group (callers pass group - 1 to <c>GetRecastGroupDetail</c>), or 0 when
    /// unknown or only the GCD group. For actions whose by-id recast lookup fails, such as GNB Bloodfest.
    /// </summary>
    public static byte GetCooldownGroup(IDataManager? dataManager, uint actionId)
    {
        if (dataManager is null)
            return 0;

        var row = dataManager.GetExcelSheet<LuminaAction>()?.GetRowOrDefault(actionId);
        if (row is null)
            return 0;

        var group = row.Value.CooldownGroup == GcdCooldownGroup
            ? row.Value.AdditionalCooldownGroup
            : row.Value.CooldownGroup;
        return group == GcdCooldownGroup ? (byte)0 : group;
    }

    /// <summary>Takes an unlock link or a quest id (above 0x10000).</summary>
    public static bool IsUnlockLinkSatisfied(uint unlockLinkOrQuestId)
    {
        if (unlockLinkOrQuestId == 0)
            return true;

        var uiState = UIState.Instance();
        if (uiState is null)
            return true;

        return uiState->IsUnlockLinkUnlockedOrQuestCompleted(unlockLinkOrQuestId);
    }
}
