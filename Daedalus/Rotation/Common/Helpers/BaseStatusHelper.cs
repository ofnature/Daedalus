using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Rotation.Common.Helpers;

public abstract class BaseStatusHelper
{
    #region Core Status Methods

    public static bool HasStatus(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == statusId)
                return true;
        }
        return false;
    }

    public static bool HasStatus(IBattleChara chara, uint statusId, out float remainingTime)
    {
        remainingTime = 0f;

        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == statusId)
            {
                remainingTime = status.RemainingTime;
                return true;
            }
        }
        return false;
    }

    public static float GetStatusRemaining(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return 0f;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == statusId)
                return status.RemainingTime;
        }
        return 0f;
    }

    public static int GetStatusStacks(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return 0;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == statusId)
                return status.Param;
        }
        return 0;
    }

    public static bool HasStatusFromSource(IBattleChara target, uint statusId, uint sourceId)
    {
        if (target.StatusList == null)
            return false;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == statusId && status.SourceId == sourceId)
                return true;
        }
        return false;
    }

    public static float GetStatusRemainingFromSource(IBattleChara target, uint statusId, uint sourceId)
    {
        if (target.StatusList == null)
            return 0f;

        foreach (var status in target.StatusList)
        {
            if (status.StatusId == statusId && status.SourceId == sourceId)
                return status.RemainingTime;
        }
        return 0f;
    }

    /// <summary>True when the status ends within gcdCount GCDs of gcdDuration seconds plus the offset; an absent status (0) counts as ended.</summary>
    public static bool WillStatusEndInGcds(float remainingTime, int gcdCount, float gcdDuration, float offsetSeconds = 0f)
        => remainingTime <= (gcdCount * gcdDuration) + offsetSeconds;

    #endregion

    #region Shared Role Action Status IDs

    public static class SharedStatusIds
    {
        public const uint Swiftcast = 167;
        public const uint LucidDreaming = 1204;
        public const uint Surecast = 160;
        public const uint TrueNorth = 1250;
        public const uint Bloodbath = 84;
        public const uint ArmsLength = 1209;
    }

    #endregion

    #region Shared Role Action Helpers

    public static bool HasSwiftcast(IBattleChara chara) => HasStatus(chara, SharedStatusIds.Swiftcast);

    public static bool HasLucidDreaming(IBattleChara chara) => HasStatus(chara, SharedStatusIds.LucidDreaming);

    #endregion

    #region Debug Formatting Helpers

    protected static string FormatActiveList(System.Collections.Generic.List<string> items) =>
        items.Count > 0 ? string.Join(", ", items) : "None";

    #endregion
}
