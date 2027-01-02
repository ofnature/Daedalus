using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Daedalus.Data;
using Daedalus.Services.Occult;

namespace Daedalus.Windows.Debug.Tabs;

/// <summary>Duty tab: Occult Crescent phantom-job and Variant dungeon diagnostics.</summary>
public static class OccultTab
{
    private static readonly Vector4 Green = new(0.49f, 0.79f, 0.49f, 1f);
    private static readonly Vector4 Yellow = new(0.88f, 0.78f, 0.42f, 1f);
    private static readonly Vector4 Dim = new(0.54f, 0.54f, 0.58f, 1f);

    private static void DrawChestLedgerBlock(Daedalus.Services.Occult.ChestLedger? ledger)
    {
        if (ledger is null)
            return;

        ImGui.Text("Chest ledger");
        ImGui.Separator();

        var zoneCount = ledger.EntriesForCurrentZone();
        var total = ledger.TotalEntries;
        ImGui.TextColored(total > 0 ? Green : Dim,
            $"{zoneCount} spot(s) recorded here, {total} across all zones ({ledger.TotalOpened} opened)");

        if (ImGui.Button("Export seed##chestledger"))
            _lastSeedExport = ledger.ExportSeed() ?? "nothing to export";

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Writes occult-chests.json to the plugin config folder, for baking into a shipped seed.");

        if (!string.IsNullOrEmpty(_lastSeedExport))
            ImGui.TextColored(Dim, _lastSeedExport);

        ImGui.Spacing();
    }

    private static string? _lastSeedExport;

    public static void Draw(
        PhantomJobService service,
        Daedalus.Services.Occult.ElementalWeaknessLog? weaknessLog = null,
        Daedalus.Services.Occult.ChestLedger? chestLedger = null)
    {
        var snapshot = service.GetSnapshot();

        if (service.IsInVariantDungeon)
        {
            DrawVariantBlock(service, snapshot.TerritoryId);
            return;
        }

        DrawChestLedgerBlock(chestLedger);

        ImGui.Text("Detection");
        ImGui.Separator();

        if (snapshot.InOccultCrescent)
            ImGui.TextColored(Green, $"Territory {snapshot.TerritoryId} — Occult Crescent (layer active)");
        else
            ImGui.TextColored(Dim, $"Territory {snapshot.TerritoryId} — not in Occult Crescent");

        if (snapshot.ActiveJob == PhantomJob.None)
        {
            ImGui.TextColored(Dim, "Active phantom job: none detected");
        }
        else
        {
            ImGui.Text($"Active phantom job: {snapshot.ActiveJob} — Lv.{snapshot.Level}");
            ImGui.SameLine();
            ImGui.TextColored(Dim, $"(status {snapshot.LevelStatusId}, stacks = {snapshot.Level})");
        }

        ImGui.Text($"Phantom layer: {service.LayerLastEvent}");

        if (service.LayerIsMoving)
        {
            ImGui.TextColored(Yellow,
                "  moving — every phantom HARD CAST is refused (forced true while BMR AI / vNav steers)");
        }

        if (service.LayerDualcast)
        {
            ImGui.TextColored(Green,
                "  Dualcast UP — next phantom spell is instant (movement gate bypassed)");
        }

        foreach (var reason in service.LayerBlockedReasons)
            ImGui.TextColored(Yellow, $"  blocked: {reason}");

        foreach (var reason in service.LayerHoldReasons)
            ImGui.TextColored(Dim, $"  holding: {reason}");
        ImGui.TextColored(
            service.RaiseState.StartsWith("raising", StringComparison.OrdinalIgnoreCase) ? Green : Dim,
            $"Phantom raise: {service.RaiseState}");
        ImGui.TextColored(Dim, $"Last fired: {service.LayerLastDispatch}");

        if (!snapshot.InOccultCrescent)
            return;

        if (snapshot.Progression is { } prog)
        {
            if (prog.KnowledgeLevel > 0)
                ImGui.Text($"Knowledge level: {prog.KnowledgeLevel}");
            else
                ImGui.TextColored(Yellow, "Knowledge level: unavailable");
            ImGui.SameLine();
            ImGui.TextColored(Dim, $"({prog.KnowledgeExp:N0} / {prog.KnowledgeExpNeeded:N0} exp)");
            ImGui.TextColored(Dim, $"Silver: {prog.Silver}   Gold: {prog.Gold}");
        }
        else
        {
            ImGui.TextColored(Yellow, "Knowledge level: unavailable (state read failed)");
        }

        ImGui.Spacing();
        ImGui.Text("Duty bar — slotted actions");
        ImGui.Separator();

        if (snapshot.DutySlots.Count == 0)
        {
            ImGui.TextColored(Yellow, "Slot read unavailable (failed closed — no phantom action is considered usable)");
        }
        else
        {
            for (var i = 0; i < snapshot.DutySlots.Count; i++)
            {
                var slot = snapshot.DutySlots[i];
                if (slot.ActionId == 0)
                    ImGui.TextColored(Dim, $"Slot {i + 1}: empty");
                else
                    ImGui.Text($"Slot {i + 1}: {slot.Name} ({slot.ActionId})");
            }
        }

        ImGui.Spacing();
        ImGui.Text("Consumables");
        ImGui.Separator();

        foreach (var item in snapshot.Items)
        {
            if (item.Count == 0)
                ImGui.TextColored(Dim, $"{item.Name} ({item.ItemId}): × 0");
            else
                ImGui.Text($"{item.Name} ({item.ItemId}): × {item.Count}");
        }

        ImGui.TextColored(Dim, "Occult Potion feeds BOTH Chemist restores (Occult Potion + Occult Ether actions).");

        DrawWeaknessBlock(weaknessLog);
    }

    /// <summary>Learned elemental weaknesses (statuses 5322-5325, revealed by Occult Libra etc.).</summary>
    private static void DrawWeaknessBlock(Daedalus.Services.Occult.ElementalWeaknessLog? weaknessLog)
    {
        if (weaknessLog is null)
            return;

        ImGui.Spacing();
        ImGui.Text("Enemies seen — kind & elemental weakness");
        ImGui.Separator();
#if !DEBUG
        ImGui.TextColored(Yellow, "Collection is Debug-only — this is the table gathered previously.");
#endif

        var entries = weaknessLog.Entries;
        if (entries.Count == 0)
        {
            ImGui.TextColored(Dim, "None yet — enemies are recorded on sight; weaknesses fill in when revealed.");
        }
        else
        {
            foreach (var zone in entries.Select(e => e.TerritoryId).Distinct().OrderBy(z => z))
            {
                var inZone = entries.Where(e => e.TerritoryId == zone).ToList();
                var zoneName = Daedalus.Data.PhantomJobData.GetZoneName(zone);

                if (!ImGui.CollapsingHeader($"{zoneName} ({inZone.Count})###occult_zone_{zone}"))
                    continue;

                ImGui.Indent();
                // Forked Tower (48-player raid) enemies are stamped as critical encounters too; split them out.
                var ceMembers = inZone
                    .Where(e => e.BelongsToCriticalEncounter
                                && !Daedalus.Data.OccultEncounters.IsForkedTower(e.CriticalEncounter))
                    .ToList();
                var towerMembers = inZone
                    .Where(e => Daedalus.Data.OccultEncounters.IsForkedTower(e.CriticalEncounter))
                    .ToList();

                DrawEnemyGroup($"Critical Encounters###occult_ce_{zone}", ceMembers, groupByEncounter: true);
                DrawMissingEncounters(zone, inZone);
                if (towerMembers.Count > 0)
                {
                    DrawEnemyGroup($"Forked Tower (raid)###occult_tower_{zone}",
                        towerMembers, groupByEncounter: true);
                }
                else
                {
                    ImGui.TextColored(Dim,
                        "Forked Tower: nothing recorded — it runs in this zone, so Libra in the "
                        + "raid and it lands here like any other encounter.");
                }
                DrawEnemyGroup($"FATEs###occult_fate_{zone}",
                    inZone.Where(e => !e.BelongsToCriticalEncounter && e.SeenInFate).ToList(),
                    groupByEncounter: true, fateNames: true);
                DrawEnemyGroup($"Regular mobs###occult_mobs_{zone}",
                    inZone.Where(e => !e.BelongsToCriticalEncounter && !e.SeenInFate).ToList(), groupByEncounter: false);
                ImGui.Unindent();
            }
        }

        if (!string.IsNullOrEmpty(weaknessLog.FilePath))
            ImGui.TextColored(Dim, weaknessLog.FilePath!);
    }

    private static void DrawEnemyGroup(
        string label, List<Daedalus.Services.Occult.OccultWeaknessEntry> group, bool groupByEncounter,
        bool fateNames = false)
    {
        string counts;
        if (groupByEncounter)
        {
            var encounters = group
                .Select(e => fateNames ? e.Fate : e.CriticalEncounter)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            counts = $" ({encounters} {(fateNames ? "FATEs" : "CEs")}, {group.Count} enemies)";
        }
        else
        {
            counts = $" ({group.Count})";
        }

        var title = label.Contains("###")
            ? label.Insert(label.IndexOf("###", StringComparison.Ordinal), counts)
            : $"{label}{counts}";

        if (!ImGui.CollapsingHeader(title))
            return;

        ImGui.Indent();
        if (group.Count == 0)
        {
            ImGui.TextColored(Dim, "none recorded");
        }
        else
        {
            string EncounterOf(Daedalus.Services.Occult.OccultWeaknessEntry e)
                => fateNames ? e.Fate : e.CriticalEncounter;

            var ordered = groupByEncounter
                ? group.OrderBy(EncounterOf, StringComparer.OrdinalIgnoreCase)
                       .ThenByDescending(e => e.MaxHp).ToList()
                : group.OrderByDescending(e => e.Kind)
                       .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();

            var lastEncounter = string.Empty;
            for (var i = 0; i < ordered.Count; i++)
            {
                var e = ordered[i];

                if (groupByEncounter && !string.Equals(EncounterOf(e), lastEncounter, StringComparison.Ordinal))
                {
                    lastEncounter = EncounterOf(e);
                    ImGui.TextColored(Yellow, string.IsNullOrEmpty(lastEncounter)
                        ? (fateNames ? "(FATE unnamed — seen before names were read)" : "(encounter unnamed)")
                        : lastEncounter);
                }

                var copies = 1;
                while (i + 1 < ordered.Count
                       && RendersSameAs(ordered[i + 1], e)
                       && (!groupByEncounter
                           || string.Equals(EncounterOf(ordered[i + 1]), lastEncounter, StringComparison.Ordinal)))
                {
                    copies++;
                    i++;
                }

                DrawEnemyLine(e, indented: groupByEncounter, copies);
            }
        }

        ImGui.Unindent();
    }

    /// <summary>Whether two entries draw the same line (spawn variants with different NameIds, e.g. Animated Doll 13893/13894).</summary>
    private static bool RendersSameAs(
        Daedalus.Services.Occult.OccultWeaknessEntry a, Daedalus.Services.Occult.OccultWeaknessEntry b)
        => a.MaxHp == b.MaxHp
           && a.Elements == b.Elements
           && a.Kind == b.Kind
           && string.Equals(a.Name, b.Name, StringComparison.Ordinal);

    /// <summary>Critical encounters in the zone's DynamicEvent roster with no recorded enemy.</summary>
    private static void DrawMissingEncounters(
        ushort zone, List<Daedalus.Services.Occult.OccultWeaknessEntry> inZone)
    {
        var roster = Daedalus.Data.OccultEncounters.CriticalEncountersFor(zone);
        if (roster.Count == 0)
            return;

        var seen = inZone
            .Where(e => !string.IsNullOrEmpty(e.CriticalEncounter))
            .Select(e => e.CriticalEncounter)
            .ToHashSet(StringComparer.Ordinal);

        var missing = roster.Where(name => !seen.Contains(name)).ToList();

        if (missing.Count == 0)
        {
            ImGui.TextColored(Green, $"All {roster.Count} critical encounters seen.");
            return;
        }

        if (!ImGui.CollapsingHeader(
                $"Never seen — {missing.Count} of {roster.Count}###occult_ce_missing_{zone}"))
            return;

        ImGui.Indent();
        foreach (var name in missing)
            ImGui.TextColored(Yellow, name);
        ImGui.Unindent();
    }

    private static void DrawEnemyLine(
        Daedalus.Services.Occult.OccultWeaknessEntry e, bool indented, int copies = 1)
    {
        var ice = (e.Elements & Daedalus.Services.Occult.OccultElement.Ice) != 0;
        var kind = e.Kind switch
        {
            Daedalus.Services.Occult.OccultEnemyKind.CriticalEncounterBoss => "CE BOSS",
            Daedalus.Services.Occult.OccultEnemyKind.FateElite => "FATE ELITE",
            Daedalus.Services.Occult.OccultEnemyKind.FieldNotorious => "notorious",
            Daedalus.Services.Occult.OccultEnemyKind.MechanicObject => "untargetable",
            _ => "trash",
        };
        var weakness = e.Elements == Daedalus.Services.Occult.OccultElement.None
            ? "weakness not revealed"
            : $"weak to {e.Elements}";

        var multiple = copies > 1 ? $" ×{copies}" : string.Empty;

        if (indented)
            ImGui.Indent();
        ImGui.TextColored(ice ? Green : Dim, $"{e.Name}{multiple} [{kind}] — {weakness}  ({e.MaxHp:N0} HP)");
        if (indented)
            ImGui.Unindent();
    }

    private static void DrawVariantBlock(PhantomJobService service, ushort territoryId)
    {
        ImGui.Text("Variant Dungeon");
        ImGui.Separator();
        ImGui.TextColored(Green, $"Territory {territoryId} — Variant/Criterion (layer active)");
        ImGui.Text($"Variant layer: {service.VariantLastEvent}");
        ImGui.TextColored(Dim, $"Last fired: {service.VariantLastDispatch}");

        ImGui.Spacing();
        ImGui.Text("Granted actions (Set statuses)");
        ImGui.Separator();

        foreach (var def in Daedalus.Data.VariantActionData.All)
        {
            if (def.Kind == Daedalus.Data.VariantAction.RaiseII && !service.PlayerHasStatus(def.SetStatusId))
                continue; // shares Raise's Set status; only shown when granted

            var selected = service.PlayerHasStatus(def.SetStatusId);
            if (selected)
                ImGui.TextColored(Green, $"{def.Name} — SELECTED (status {def.SetStatusId})");
            else
                ImGui.TextColored(Dim, $"{def.Name} — not selected");
        }

        ImGui.Spacing();
        ImGui.Text("Duty bar — slotted actions");
        ImGui.Separator();

        var slots = service.GetDutySlotIds();
        if (slots.Length == 0)
        {
            ImGui.TextColored(Yellow, "Slot read unavailable (failed closed)");
        }
        else
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == 0)
                    ImGui.TextColored(Dim, $"Slot {i + 1}: empty");
                else
                    ImGui.Text($"Slot {i + 1}: {service.ResolveActionName(slots[i])} ({slots[i]})");
            }
        }
    }
}
