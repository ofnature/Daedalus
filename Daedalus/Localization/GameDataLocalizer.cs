namespace Daedalus.Localization;

using System.Collections.Generic;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

public record ActionTooltipData(
    string Name,
    uint ActionId,
    bool IsGcd,
    float CastTime,
    float RecastTime,
    int Range,
    int EffectRange,
    uint IconId
);

public sealed class GameDataLocalizer
{
    private readonly IDataManager dataManager;
    private readonly Dictionary<uint, string> actionNameCache = new();
    private readonly Dictionary<uint, string> statusNameCache = new();
    private readonly Dictionary<uint, ActionTooltipData> actionTooltipCache = new();

    public static GameDataLocalizer? Instance { get; private set; }

    public IDataManager DataManager => dataManager;

    public GameDataLocalizer(IDataManager dataManager)
    {
        this.dataManager = dataManager;
        Instance = this;
    }

    public string GetActionName(uint actionId)
    {
        if (this.actionNameCache.TryGetValue(actionId, out var cachedName))
            return cachedName;

        var actionSheet = this.dataManager.GetExcelSheet<Action>();
        if (actionSheet == null)
            return string.Empty;

        var action = actionSheet.GetRowOrDefault(actionId);
        if (action == null)
            return string.Empty;

        var name = action.Value.Name.ToString();
        this.actionNameCache[actionId] = name;
        return name;
    }

    public string GetStatusName(uint statusId)
    {
        if (this.statusNameCache.TryGetValue(statusId, out var cachedName))
            return cachedName;

        var statusSheet = this.dataManager.GetExcelSheet<Status>();
        if (statusSheet == null)
            return string.Empty;

        var status = statusSheet.GetRowOrDefault(statusId);
        if (status == null)
            return string.Empty;

        var name = status.Value.Name.ToString();
        this.statusNameCache[statusId] = name;
        return name;
    }

    public ActionTooltipData? GetActionTooltipData(uint actionId)
    {
        if (actionTooltipCache.TryGetValue(actionId, out var cached))
            return cached;

        var actionSheet = dataManager.GetExcelSheet<Action>();
        if (actionSheet == null)
            return null;

        var row = actionSheet.GetRowOrDefault(actionId);
        if (row == null)
            return null;

        var action = row.Value;
        // ActionCategory rows 2 and 3 are Spell and Weaponskill.
        var data = new ActionTooltipData(
            Name: action.Name.ToString(),
            ActionId: actionId,
            IsGcd: action.ActionCategory.RowId is 2 or 3,
            CastTime: action.Cast100ms / 10f,
            RecastTime: action.Recast100ms / 10f,
            Range: (int)action.Range,
            EffectRange: (int)action.EffectRange,
            IconId: (uint)action.Icon
        );
        actionTooltipCache[actionId] = data;
        return data;
    }

    public string GetJobName(uint jobId)
    {
        var jobSheet = this.dataManager.GetExcelSheet<ClassJob>();
        if (jobSheet == null)
            return string.Empty;

        var job = jobSheet.GetRowOrDefault(jobId);
        if (job == null)
            return string.Empty;

        return job.Value.Name.ToString();
    }

    public string GetJobAbbreviation(uint jobId)
    {
        var jobSheet = this.dataManager.GetExcelSheet<ClassJob>();
        if (jobSheet == null)
            return string.Empty;

        var job = jobSheet.GetRowOrDefault(jobId);
        if (job == null)
            return string.Empty;

        return job.Value.Abbreviation.ToString();
    }

    public void ClearCache()
    {
        this.actionNameCache.Clear();
        this.statusNameCache.Clear();
        this.actionTooltipCache.Clear();
    }
}

public static class GameLoc
{
    public static string Action(uint actionId)
    {
        return GameDataLocalizer.Instance?.GetActionName(actionId) ?? string.Empty;
    }

    public static string Status(uint statusId)
    {
        return GameDataLocalizer.Instance?.GetStatusName(statusId) ?? string.Empty;
    }

    public static string Job(uint jobId)
    {
        return GameDataLocalizer.Instance?.GetJobName(jobId) ?? string.Empty;
    }
}
