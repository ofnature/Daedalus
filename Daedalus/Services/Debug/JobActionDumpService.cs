using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Debug;

/// <param name="Level">ClassJobLevel, the unlock level.</param>
/// <param name="Range">Yalms; 0 is self.</param>
/// <param name="EffectRange">AoE radius in yalms; 0 is single target.</param>
/// <param name="Description">ActionTransient tooltip, which holds the potencies.</param>
public readonly record struct JobActionRow(
    uint ActionId,
    string Name,
    int Level,
    float CastSeconds,
    float RecastSeconds,
    int Range,
    int EffectRange,
    string Category,
    bool IsRoleAction,
    bool TargetsArea,
    string Description);

/// <summary>
/// Dumps a ClassJob's actions from the client's own sheets to <c>/xllog</c>, for jobs not yet on XIVAPI. Potencies
/// stay in the tooltip text verbatim.
/// </summary>
public sealed class JobActionDumpService
{
    private readonly IDataManager _dataManager;

    public JobActionDumpService(IDataManager dataManager) => _dataManager = dataManager;

    /// <summary>Non-PvP actions whose ClassJob is <paramref name="jobId"/>, by level then id.</summary>
    public IReadOnlyList<JobActionRow> Collect(uint jobId)
    {
        var sheet = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        if (sheet is null)
            return [];

        var transient = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.ActionTransient>();
        var rows = new List<JobActionRow>();

        foreach (var row in sheet)
        {
            // RowId only: .Value on an invalid RowRef throws, common in a sheet mid-patch.
            if (row.ClassJob.RowId != jobId)
                continue;
            if (row.RowId == 0 || row.IsPvP)
                continue;

            var name = SafeName(row);
            if (string.IsNullOrWhiteSpace(name))
                continue;

            rows.Add(new JobActionRow(
                row.RowId,
                name,
                row.ClassJobLevel,
                row.Cast100ms / 10f,
                row.Recast100ms / 10f,
                row.Range,
                row.EffectRange,
                SafeCategory(row),
                row.IsRoleAction,
                row.TargetArea,
                SafeDescription(transient, row.RowId)));
        }

        return rows
            .OrderBy(r => r.Level)
            .ThenBy(r => r.ActionId)
            .ToList();
    }

    /// <summary>
    /// Actions on the pet hotbar now (<c>RaptureHotbarModule.PetHotbar</c>). Familiar skills belong to no ClassJob,
    /// and each familiar carries different ones.
    /// </summary>
    public unsafe IReadOnlyList<JobActionRow> CollectPetBar()
    {
        var module = FFXIVClientStructs.FFXIV.Client.UI.Misc.RaptureHotbarModule.Instance();
        if (module is null)
            return [];

        var sheet = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        if (sheet is null)
            return [];

        var transient = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.ActionTransient>();
        var rows = new List<JobActionRow>();
        var seen = new HashSet<uint>();

        foreach (ref var slot in module->PetHotbar.Slots)
        {
            var actionId = slot.ApparentActionId != 0 ? slot.ApparentActionId : slot.CommandId;
            if (actionId == 0 || !seen.Add(actionId))
                continue;

            // A stale slot can name a row that does not exist.
            var row = sheet.GetRowOrDefault(actionId);
            if (row is null)
                continue;

            var name = SafeName(row.Value);
            if (string.IsNullOrWhiteSpace(name))
                continue;

            rows.Add(new JobActionRow(
                row.Value.RowId,
                name,
                row.Value.ClassJobLevel,
                row.Value.Cast100ms / 10f,
                row.Value.Recast100ms / 10f,
                row.Value.Range,
                row.Value.EffectRange,
                SafeCategory(row.Value),
                row.Value.IsRoleAction,
                row.Value.TargetArea,
                SafeDescription(transient, row.Value.RowId)));
        }

        return rows;
    }

    /// <summary>Job id for a pet-bar dump; 0 already means job unknown.</summary>
    public const uint PetBarPseudoJobId = uint.MaxValue;

    public static string Format(uint jobId, string jobName, IReadOnlyList<JobActionRow> rows)
    {
        if (rows.Count == 0)
        {
            return jobId == PetBarPseudoJobId
                ? "No actions on the pet hotbar. Summon a familiar first — the bar is empty without "
                  + "one, which is not the same as the familiar having no skills."
                : $"No actions found for ClassJob {jobId} ({jobName}).\n"
                 + "Either the job is not in this client's sheets yet, or its actions are keyed by "
                 + "ClassJobCategory rather than ClassJob — check a known action's row before "
                 + "concluding the data is absent.";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"ClassJob {jobId} ({jobName}) — {rows.Count} action(s), from this client's sheets");
        sb.AppendLine();
        sb.AppendLine("| id | name | lv | cast | recast | range | aoe | category | role | ground |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var r in rows)
        {
            sb.AppendLine($"| {r.ActionId} | {r.Name} | {r.Level} | {r.CastSeconds:0.#}s | "
                        + $"{r.RecastSeconds:0.#}s | {r.Range} | {r.EffectRange} | {r.Category} | "
                        + $"{(r.IsRoleAction ? "yes" : "")} | {(r.TargetsArea ? "yes" : "")} |");
        }

        sb.AppendLine();
        sb.AppendLine("Tooltips (potencies live here — transcribe, do not paraphrase):");
        foreach (var r in rows)
        {
            if (string.IsNullOrWhiteSpace(r.Description))
                continue;
            sb.AppendLine();
            sb.AppendLine($"{r.ActionId} {r.Name}:");
            sb.AppendLine("  " + r.Description.Replace("\n", "\n  "));
        }

        return sb.ToString();
    }

    private static string SafeName(Lumina.Excel.Sheets.Action row)
    {
        try { return row.Name.ToString(); }
        catch { return string.Empty; }
    }

    private static string SafeCategory(Lumina.Excel.Sheets.Action row)
    {
        try { return row.ActionCategory.ValueNullable?.Name.ToString() ?? string.Empty; }
        catch { return string.Empty; }
    }

    private static string SafeDescription(
        Lumina.Excel.ExcelSheet<Lumina.Excel.Sheets.ActionTransient>? transient, uint id)
    {
        if (transient is null)
            return string.Empty;

        try { return transient.GetRowOrDefault(id)?.Description.ToString() ?? string.Empty; }
        catch { return string.Empty; }
    }
}
