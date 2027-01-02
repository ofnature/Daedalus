using System;
using Daedalus.Data;
using static Daedalus.Services.Beastmaster.CrucibleAddons;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Reads beast ranks and EXP from the Master's Bestiary detail panel whenever it shows a beast, and on request clicks
/// through both Bestiary pages. The rank is synced to the board like the team screens, but the EXP is true.
/// </summary>
public sealed unsafe class CrucibleBestiaryScanner
{
    private static readonly TimeSpan StepEvery = TimeSpan.FromMilliseconds(350);
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(10);

    private readonly Action<string> _log;
    private readonly Action<int, int, int?> _rankRead;
    private (int PetId, int Rank, int? Exp)? _lastRead;
    private bool _scanning;
    private bool _openedBestiary;
    private int _page;
    private int _slot;
    private bool _pageShown;
    private bool _lastClicked;
    private readonly System.Collections.Generic.HashSet<int> _seen = [];
    private DateTime _nextStepUtc;
    private DateTime _startedUtc;

    /// <param name="rankRead">(Bestiary number, rank as shown, EXP or null when none or at rank 25).</param>
    public CrucibleBestiaryScanner(Action<string> log, Action<int, int, int?> rankRead)
    {
        _log = log;
        _rankRead = rankRead;
    }

    public string Status { get; private set; } = "";

    public bool Scanning => _scanning;

    /// <summary>Clicks through every beast, opening the Bestiary from Team Composition if needed.</summary>
    public void StartScan()
    {
        _scanning = true;
        _openedBestiary = false;
        _page = 0;
        _slot = 0;
        _pageShown = false;
        _lastClicked = false;
        _seen.Clear();
        _lastRead = null;
        _startedUtc = DateTime.UtcNow;
        _nextStepUtc = DateTime.UtcNow;
        Status = "Reading ranks…";
    }

    /// <summary>Framework thread, every frame.</summary>
    public void Update()
    {
        try
        {
            ReadPanel();
            if (_scanning)
                Scan();
        }
        catch (Exception ex)
        {
            _scanning = false;
            Status = $"Reading ranks failed: {ex.Message}";
        }
    }

    private void ReadPanel()
    {
        var panel = Visible(CrucibleBestiaryDetail.Window);
        if (panel == null)
            return;

        var read = CrucibleBestiaryDetail.Parse(
            NodeText(panel, CrucibleBestiaryDetail.NumberNode),
            NodeText(panel, CrucibleBestiaryDetail.RankNode),
            NodeText(panel, CrucibleBestiaryDetail.ExpNode));
        if (read is not { } beast || beast == _lastRead)
            return;

        _lastRead = beast;
        if (_scanning)
            _seen.Add(beast.PetId);
        _rankRead(beast.PetId, beast.Rank, beast.Exp);
        _log($"Crucible: Bestiary — {BstFamiliars.ByBestiaryNo((uint)beast.PetId)?.Name ?? $"#{beast.PetId}"} rank {beast.Rank} ({(beast.Exp is { } exp ? $"{exp}/100" : "-/-")} EXP)");
    }

    private void Scan()
    {
        var now = DateTime.UtcNow;
        if (now < _nextStepUtc)
            return;

        // One step after the last click, so its panel is counted.
        if (_lastClicked)
        {
            Finish($"Read the Bestiary: {_seen.Count} beasts.");
            return;
        }

        var notebook = Visible(CrucibleBestiaryDetail.Notebook);
        if (notebook == null)
        {
            // Team Composition's "Master's Bestiary" button, once.
            var party = Visible("XBMPetParty");
            if (!_openedBestiary && party != null)
            {
                _openedBestiary = true;
                Fire(party, 5);
                _nextStepUtc = now + TimeSpan.FromSeconds(1);
                return;
            }

            if (now - _startedUtc > GiveUpAfter)
                Finish("Open Team Composition (or the Master's Bestiary) first.");
            return;
        }

        if (!_pageShown)
        {
            Fire(notebook, 3, _page);
            _pageShown = true;
            _nextStepUtc = now + StepEvery * 2;
            return;
        }

        Fire(notebook, 5, _slot);
        _nextStepUtc = now + StepEvery;
        Status = $"Reading ranks… page {_page + 1}, beast {_slot + 1}";
        if (++_slot < CrucibleBestiaryDetail.PageSize)
            return;

        _slot = 0;
        _pageShown = false;
        if (++_page >= 2)
            _lastClicked = true;
    }

    private void Finish(string status)
    {
        _scanning = false;
        Status = status;
        _log("Crucible: " + status);
    }
}
