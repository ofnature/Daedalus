using System;
using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Reads the Crucible's Team Composition and, on request, sets a wanted roster with the agent's <c>TogglePet</c>,
/// one beast at a time, checking after each that the game took it. Also reports beast ranks as the screen lists them.
/// </summary>
public sealed unsafe class CrucibleRosterLoader
{
    private static readonly TimeSpan StepEvery = TimeSpan.FromMilliseconds(400);

    private readonly Action<string> _log;
    private readonly Action<int, int> _rankSeen;
    private IReadOnlyList<int>? _wanted;
    private (int PetId, bool Add)? _lastToggle;
    private DateTime _nextStepUtc;
    private string _lastRanks = "";

    /// <param name="rankSeen">(Bestiary number, rank).</param>
    public CrucibleRosterLoader(Action<string> log, Action<int, int> rankSeen)
    {
        _log = log;
        _rankSeen = rankSeen;
    }

    public string Status { get; private set; } = "";

    /// <summary>Bestiary numbers as last read; kept after the screen closes.</summary>
    public IReadOnlyList<int> Team { get; private set; } = [];

    /// <summary>XBMContent row <see cref="Team"/> was read for; 0 when none.</summary>
    public int TeamBoard { get; private set; }

    public bool CompositionOpen { get; private set; }

    public bool Loading => _wanted != null;

    private readonly HashSet<int> _refused = new();

    /// <summary>Beasts the game refused to add this session; rosters leave them out.</summary>
    public IReadOnlySet<int> Refused => _refused;

    public void Load(IReadOnlyList<int> wanted)
    {
        _wanted = wanted;
        _lastToggle = null;
        _nextStepUtc = DateTime.UtcNow;
        Status = "Setting the team…";
    }

    /// <summary>XBMContent row the Team Composition or board layout shows, 0 when neither is up.</summary>
    public static int ScreenBoard()
    {
        var module = AgentModule.Instance();
        if (module == null)
            return 0;

        var party = (AgentXBMPetParty*)module->GetAgentByInternalId(AgentId.XBMPetParty);
        if (party != null && ((AgentInterface*)party)->IsAgentActive() && party->ContentId != 0)
            return (int)party->ContentId;

        var stage = (AgentXBMStageDetailList*)module->GetAgentByInternalId(AgentId.XBMStageDetailList);
        if (stage != null && ((AgentInterface*)stage)->IsAgentActive() && stage->ContentId != 0)
            return (int)stage->ContentId;

        return 0;
    }

    /// <summary>Framework thread, every frame.</summary>
    public void Update()
    {
        try
        {
            var module = AgentModule.Instance();
            var agent = module == null ? null : (AgentXBMPetParty*)module->GetAgentByInternalId(AgentId.XBMPetParty);
            if (agent == null || !((AgentInterface*)agent)->IsAgentActive())
            {
                Closed();
                return;
            }

            var team = agent->SelectedPets.AsSpan().ToArray().Select(p => (int)p.PetId).Where(id => id != 0).ToList();
            ReadRanks();
            if (agent->Mode == 2)
            {
                Closed(); // the horn screen: the team is fixed for the run
                return;
            }

            CompositionOpen = true;
            Team = team;
            TeamBoard = (int)agent->ContentId;

            if (_wanted == null || DateTime.UtcNow < _nextStepUtc)
                return;

            if (_lastToggle is { } last)
            {
                if (team.Contains(last.PetId) != last.Add && last.Add)
                {
                    // The game refuses some beasts: leave it out and carry on with the rest.
                    _refused.Add(last.PetId);
                    _wanted = _wanted.Where(p => p != last.PetId).ToList();
                    _log($"Crucible: the game would not add {Name(last.PetId)} (TogglePet({last.PetId}), team at {team.Count}, "
                         + $"mode {agent->Mode}, list source {agent->PetListSource}) — skipping it.");
                }
                else if (team.Contains(last.PetId) != last.Add)
                {
                    Status = $"The game did not take removing {Name(last.PetId)} — finish by hand in Master's Bestiary.";
                    _log($"Crucible: team change stopped — TogglePet({last.PetId}) to remove left the team at {team.Count} "
                         + $"(mode {agent->Mode}, sub {agent->SubMode}, list source {agent->PetListSource}).");
                    _wanted = null;
                    return;
                }

                _lastToggle = null;
            }

            var changes = CrucibleLevelPlan.Changes(team, _wanted);
            if (changes.Count == 0)
            {
                Status = $"Team set: {team.Count} beasts.";
                _log("Crucible: " + Status);
                _wanted = null;
                return;
            }

            var next = changes[0];
            agent->TogglePet((uint)next.PetId);
            _lastToggle = next;
            _nextStepUtc = DateTime.UtcNow + StepEvery;
            Status = $"{(next.Add ? "Adding" : "Removing")} {Name(next.PetId)}…";
        }
        catch (Exception ex)
        {
            _wanted = null;
            Status = $"Team change failed: {ex.Message}";
        }
    }

    private void Closed()
    {
        CompositionOpen = false;
        if (_wanted != null)
        {
            _wanted = null;
            Status = "Stopped: Team Composition was closed.";
        }
    }

    /// <summary>
    /// Reads ranks from the team screen's rank text and icon values; the agent's grow values do not line up with the team.
    /// </summary>
    private void ReadRanks()
    {
        var screen = CrucibleAddons.Visible("XBMPetParty");
        if (screen == null)
            return;

        var count = Math.Clamp((int)CrucibleAddons.Number(screen, CrucibleTeamScreen.CountIndex), 0, 15);
        var seen = new List<(int PetId, int Rank)>(count);
        for (var i = 0; i < count; i++)
        {
            if (CrucibleTeamScreen.Member(
                    CrucibleAddons.Text(screen, CrucibleTeamScreen.RankIndex(i)),
                    CrucibleAddons.Number(screen, CrucibleTeamScreen.IconIndex(i))) is { } member)
                seen.Add(member);
        }

        foreach (var (petId, rank) in seen)
            _rankSeen(petId, rank);

        var line = string.Join(", ", seen.Select(m => $"{Name(m.PetId)} {m.Rank}"));
        if (seen.Count > 0 && line != _lastRanks)
        {
            _lastRanks = line;
            _log($"Crucible: ranks: {line}");
        }
    }

    private static string Name(int petId) => BstFamiliars.ByBestiaryNo((uint)petId)?.Name ?? $"#{petId}";
}
