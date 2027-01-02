using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Daedalus.Data;
using Daedalus.Services.Occult;

namespace Daedalus.Windows;

/// <summary>Compact Occult Crescent HUD, opened on entering an Occult zone and closed on leaving.</summary>
public sealed class OccultWindow : Window
{
    private static readonly Vector4 Gold = new(0.83f, 0.69f, 0.35f, 1f);
    private static readonly Vector4 Green = new(0.49f, 0.79f, 0.49f, 1f);
    private static readonly Vector4 Dim = new(0.54f, 0.54f, 0.58f, 1f);

    /// <summary>Sealing or about to start: not joinable, not finished.</summary>
    private static readonly Vector4 Warn = new(0.85f, 0.75f, 0.10f, 1f);

    private readonly PhantomJobService _phantomJobs;
    private readonly Daedalus.Services.Occult.PotFateTracker? _potFates;
    private readonly Daedalus.Services.Occult.PhantomBuffCycleService? _buffCycle;
    private readonly Daedalus.Config.PhantomConfig? _phantomConfig;
    private readonly Daedalus.Services.Occult.TreasuresightLog? _treasuresight;

    public OccultWindow(
        PhantomJobService phantomJobs,
        Daedalus.Services.Occult.PotFateTracker? potFates = null,
        Daedalus.Services.Occult.PhantomBuffCycleService? buffCycle = null,
        Daedalus.Config.PhantomConfig? phantomConfig = null,
        Daedalus.Services.Occult.TreasuresightLog? treasuresight = null)
        : base("Occult Crescent##DaedalusOccultHud",
            ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing)
    {
        _potFates = potFates;
        _phantomJobs = phantomJobs;
        _buffCycle = buffCycle;
        _phantomConfig = phantomConfig;
        _treasuresight = treasuresight;
    }

    public override void Draw()
    {
        var snapshot = _phantomJobs.GetSnapshot();
        if (!snapshot.InOccultCrescent)
        {
            ImGui.TextColored(Dim, "Not in Occult Crescent.");
            return;
        }

        if (snapshot.ActiveJob != PhantomJob.None)
            ImGui.TextColored(Green, $"Phantom {PhantomJobData.GetJobDisplayName(snapshot.ActiveJob)}  Lv.{snapshot.Level}");
        else
            ImGui.TextColored(Dim, "No phantom job equipped");

        if (snapshot.Progression is { } prog)
        {
            ImGui.Text($"Knowledge Lv.{prog.KnowledgeLevel}");
            ImGui.SameLine();
            ImGui.TextColored(Dim, $"{prog.KnowledgeExp:N0} / {prog.KnowledgeExpNeeded:N0}");
            ImGui.TextColored(Gold, $"Silver {prog.Silver:N0}");
            ImGui.SameLine();
            ImGui.TextColored(Gold, $"  Gold {prog.Gold:N0}");
        }

        ImGui.Separator();

        foreach (var item in snapshot.Items)
        {
            if (item.Count == 0)
                ImGui.TextColored(Dim, $"{item.Name}: 0");
            else
                ImGui.Text($"{item.Name}: {item.Count:N0}");
        }

        DrawShardEncounters(snapshot);

        DrawCriticalEncounters(snapshot);

        DrawBuffCycle(snapshot);

        DrawPotFates();


        // Zone-scoped, so North Horn obols are never priced against South Horn pieces.
        if (snapshot.Progression is { } p && snapshot.JobLevels.Count > 0)
        {
            var affordable = PhantomJobData.GetAffordableLockedShards(snapshot.JobLevels, p.Silver, p.Gold, snapshot.TerritoryId);
            if (affordable.Count > 0)
            {
                ImGui.Separator();
                foreach (var (job, kind, price) in affordable)
                {
                    var unit = snapshot.TerritoryId == PhantomJobData.NorthHornTerritoryId ? "obols" : "pieces";
                    var currency = kind == PhantomJobData.UnlockKind.SilverShard ? $"silver {unit}" : $"gold {unit}";
                    ImGui.TextColored(Gold, $"★ You can afford Phantom {PhantomJobData.GetJobDisplayName(job)} — {price:N0} {currency}");
                }

                ImGui.TextColored(Dim, snapshot.TerritoryId == PhantomJobData.NorthHornTerritoryId
                    ? "North Horn Currency Exchange"
                    : "Expedition Antiquarian (X:38.1 Y:7.0)");
            }
        }
    }

    /// <summary>Live Critical Encounters dropping a Soul Shard for a job not yet unlocked (their only unlock route).</summary>
    private void DrawShardEncounters(Daedalus.Services.Occult.PhantomStateSnapshot snapshot)
    {
        var unclaimed = PhantomJobData.UnclaimedShardEncountersWithStage(
            snapshot.ActiveCriticalEncounters, snapshot.JobLevels);
        if (unclaimed.Count == 0)
            return;

        ImGui.Separator();
        foreach (var (encounter, job) in unclaimed)
        {
            var jobName = PhantomJobData.GetJobDisplayName(job);

            if (encounter.CanJoin)
            {
                var timer = encounter.TimeLeftLabel;
                var head = encounter.ParticipantsLabel;
                var suffix = string.IsNullOrEmpty(timer) ? string.Empty : $" — {timer} to enter";
                if (!string.IsNullOrEmpty(head))
                    suffix += $" ({head})";

                ImGui.TextColored(Gold, $"★★ {encounter.Name} — JOIN NOW{suffix}");
                ImGui.TextColored(Dim, $"drops the {jobName} shard");
            }
            else
            {
                ImGui.TextColored(Dim,
                    $"☆ {encounter.Name} — {encounter.StageLabel}, can't join ({jobName} shard)");
            }
        }

        ImGui.TextColored(Dim, "you don't have this job yet — CE drop is the only way to unlock it");
    }

    /// <summary>Live Critical Encounters by stage: Register can still be joined, Warmup and Battle are sealed.</summary>
    private void DrawCriticalEncounters(Daedalus.Services.Occult.PhantomStateSnapshot snapshot)
    {
        var encounters = snapshot.ActiveCriticalEncounters;
        if (encounters.Count == 0)
            return;

        ImGui.Separator();
        ImGui.TextColored(Dim, "Critical Encounters");

        foreach (var ce in encounters)
        {
            var color = ce.Stage switch
            {
                Daedalus.Services.Occult.CriticalEncounterStage.Register => Gold,
                Daedalus.Services.Occult.CriticalEncounterStage.Warmup => Warn,
                _ => Dim,
            };

            var line = $"{ce.Name} — {ce.StageLabel}";
            if (ce.TimeLeftLabel.Length > 0)
                line += $" {ce.TimeLeftLabel}";
            if (ce.ParticipantsLabel.Length > 0)
                line += $" ({ce.ParticipantsLabel})";
            if (ce.Stage == Daedalus.Services.Occult.CriticalEncounterStage.Battle && ce.Progress > 0)
                line += $" {ce.Progress}%";

            ImGui.TextColored(color, line);
        }
    }

    /// <summary>Buff cycle button and state; phantom self-buffs last about 30 minutes and survive a job switch.</summary>
    private void DrawBuffCycle(Daedalus.Services.Occult.PhantomStateSnapshot snapshot)
    {
        if (_buffCycle is null || _phantomConfig is null)
            return;

        ImGui.Separator();

        var running = _buffCycle.IsRunning;
        var blocked = _buffCycle.BlockedReason();

        var disabled = blocked.Length > 0;
        if (disabled)
            ImGui.BeginDisabled();

        if (ImGui.Button("Apply phantom buffs"))
        {
            _buffCycle.Start(buff => buff.Job switch
            {
                PhantomJob.Knight => _phantomConfig.BuffCycleKnight,
                PhantomJob.Bard => _phantomConfig.BuffCycleBard,
                PhantomJob.Monk => _phantomConfig.BuffCycleMonk,
                PhantomJob.Dancer => _phantomConfig.BuffCycleDancer,
                _ => false,
            });
        }

        if (disabled)
            ImGui.EndDisabled();

        // Read hover now: IsItemHovered reports the last item, and the status text is drawn next.
        var buttonHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);

        if (blocked.Length > 0)
        {
            ImGui.SameLine();
            ImGui.TextColored(Dim, blocked);
        }
        else if (!running)
        {
            ImGui.SameLine();
            ImGui.TextColored(Dim, _buffCycle.WouldUseInquiringMind
                ? "one cast — Inquiring Mind covers the whole set"
                : "cycles jobs, then switches you back");
        }

        if (buttonHovered)
        {
            var crystalNote = snapshot.InOccultCrescent
                ? "\n\nBeside a Knowledge Crystal these reach every party member in the zone;\n"
                  + "away from one they still land on you alone."
                : string.Empty;
            ImGui.SetTooltip(
                "Switches through the phantom jobs collecting their 30-minute self-buffs,\n"
                + "then returns you to the job you are on now." + crystalNote);
        }

        DrawTreasuresightButton(snapshot, disabled);

        if (running)
        {
            ImGui.TextColored(Gold, _buffCycle.Status);
        }
        else if (_buffCycle.LastOutcome.Length > 0)
        {
            ImGui.TextColored(Dim, _buffCycle.LastOutcome);
        }

        DrawBuffTimers();
    }

    /// <summary>Occult Treasuresight from any job via Freelancer; shares the buff cycle's state machine so the two never overlap.</summary>
    private void DrawTreasuresightButton(Daedalus.Services.Occult.PhantomStateSnapshot snapshot, bool disabled)
    {
        if (_buffCycle is null || !_buffCycle.TreasuresightUnlocked)
            return;

        if (disabled)
            ImGui.BeginDisabled();

        if (ImGui.Button("Treasuresight"))
            _buffCycle.StartTreasuresight();

        if (disabled)
            ImGui.EndDisabled();

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.SetTooltip(
                "Casts Occult Treasuresight, which reports how many treasure coffers are in the zone.\n"
                + "The count shows under this button and in the chat log.\n\n"
                + "Occult Treasuresight has to be on the Freelancer duty bar.");
        }

        if (!_buffCycle.IsRunning)
        {
            ImGui.SameLine();
            ImGui.TextColored(Dim, snapshot.ActiveJob == PhantomJob.Freelancer
                ? "counts the coffers in the zone"
                : "switches to Freelancer, casts, then switches you back");
        }

        // Shown with its age: coffers get opened and respawn.
        if (_treasuresight?.Describe(snapshot.TerritoryId) is { Length: > 0 } coffers)
        {
            ImGui.Text($"Coffers: {coffers}");
            ImGui.SameLine();
            ImGui.TextColored(Dim, Daedalus.Services.Occult.TreasuresightLog.DescribeAge(
                DateTime.UtcNow - _treasuresight.TakenUtc));
        }
    }

    /// <summary>Remaining time per buff enabled for the cycle.</summary>
    private void DrawBuffTimers()
    {
        if (_buffCycle is null || _phantomConfig is null)
            return;

        foreach (var buff in Daedalus.Data.PhantomBuffs.All)
        {
            var enabled = buff.Job switch
            {
                PhantomJob.Knight => _phantomConfig.BuffCycleKnight,
                PhantomJob.Bard => _phantomConfig.BuffCycleBard,
                PhantomJob.Monk => _phantomConfig.BuffCycleMonk,
                PhantomJob.Dancer => _phantomConfig.BuffCycleDancer,
                _ => false,
            };

            if (!enabled)
                continue;

            var remaining = _buffCycle.RemainingFor(buff);
            var label = remaining > 0f
                ? $"{(int)remaining / 60}:{(int)remaining % 60:D2}"
                : "—";
            var color = remaining > 600f ? Green : remaining > 0f ? Warn : Dim;

            ImGui.TextColored(color, "●");
            ImGui.SameLine(0f, 4f);
            ImGui.TextColored(Dim, $"{buff.ActionName}");
            ImGui.SameLine();
            ImGui.TextColored(color, label);
        }
    }

    /// <summary>Magic-pot FATE watch; estimates are marked until a second spawn measures the cycle.</summary>
    private void DrawPotFates()
    {
        if (_potFates is null)
            return;

        ImGui.Separator();

        // The treasure-hunt coffer outranks everything else here.
        if (_phantomJobs.PlayerHasStatus(Daedalus.Services.Occult.PotFateTracker.TreasureHuntStatusId))
        {
            ImGui.TextColored(Gold, "★★ TREASURE HUNT ACTIVE — use the Magical Elixir to follow it");
            ImGui.TextColored(Dim, "coffer pays 1,000 silver + 1,600 gold; the pot dies to AoEs");
            return;
        }

        if (_potFates.ActiveFate is { } live)
        {
            ImGui.TextColored(Gold,
                $"★ POT FATE UP — {Daedalus.Services.Occult.PotFateTracker.NameWithSpot(live)}");
            if (_potFates.CanOpenMap && ImGui.Button("Show on map##potfate"))
                _potFates.OpenMapToActivePot();
            return;
        }

        if (_potFates.PotImminent)
            ImGui.TextColored(Gold, "★ Pot FATE due within a minute — get there");

        if (_potFates.SecondsUntilNextPot() is { } nextPot)
        {
            if (nextPot <= 0)
                ImGui.TextColored(Green, "Next pot FATE: due now");
            else
                ImGui.TextColored(Gold, $"Next pot FATE: ~{(int)(nextPot / 60):00}:{(int)(nextPot % 60):00}");
        }

        foreach (var name in _potFates.PotFateNames)
        {
            // Within a Horn the two pot spots give different coffer tiers.
            var label = Daedalus.Services.Occult.PotFateTracker.NameWithSpot(name);
            var due = _potFates.SecondsUntilExpected(name);
            if (due is null)
            {
                ImGui.TextColored(Dim, $"{label}: not seen yet");
                continue;
            }

            var tag = _potFates.CycleIsMeasured(name) ? "" : " (est)";
            if (due <= 0)
                ImGui.TextColored(Green, $"{label}: due now{tag}");
            else
            {
                var mins = (int)(due.Value / 60);
                var secs = (int)(due.Value % 60);
                ImGui.TextColored(Dim, $"{label}: ~{mins:00}:{secs:00}{tag}");
            }
        }
    }
}
