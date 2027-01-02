using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Daedalus.Data;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using GameObjectStruct = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;
using static Daedalus.Services.Beastmaster.CrucibleAddons;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Goes back into the Crucible for the next run: talk to Lauda, pick the Crucible and "Challenge", open the last board,
/// set the team to the goal's roster, confirm, accept the warning and Commence. Counts a run each time a board is
/// entered. It does not walk: the player must stand next to Lauda, where a finished run leaves them.
/// </summary>
public sealed unsafe class CrucibleLoop
{
    private static readonly TimeSpan StepEvery = TimeSpan.FromMilliseconds(800);
    private static readonly TimeSpan SettleOutside = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan DegreeStepWait = TimeSpan.FromMilliseconds(1200);

    private readonly Action<string> _log;
    private DateTime _nextStepUtc;
    private DateTime _outsideSinceUtc;
    private DateTime _lastProgressUtc;
    private bool _wasOnBoard;
    private bool _boardHighlighted;
    private bool _teamTried;
    private bool _entering;
    private int _degreeSteps;
    private int _foodTries;
    private bool _foodMissingLogged;

    /// <summary>
    /// Roster fixed at the first Load of this entry. Team Composition updates beast ranks while the team changes, so a
    /// recomputed roster could differ from the one just loaded.
    /// </summary>
    private List<int>? _teamWanted;

    public CrucibleLoop(Action<string> log) => _log = log;

    public string Status { get; private set; } = "";

    /// <summary>The last board entered; the loop goes back into it.</summary>
    public CrucibleBoard? LastBoard { get; private set; }

    /// <summary>Starts a run from the board's open layout. Needs runs left of 1 or more.</summary>
    public void Begin(CrucibleBoard board)
    {
        LastBoard = board;
        _entering = true;
        _boardHighlighted = true;
        _teamTried = false;
        _degreeSteps = 0;
        _teamWanted = null;
        _outsideSinceUtc = default;
        _nextStepUtc = default;
        _lastProgressUtc = DateTime.UtcNow;
        Status = $"Starting {board.Name}…";
    }

    /// <summary>Framework thread, every frame.</summary>
    /// <param name="runsLeft">Decremented on each board entered; the loop stops at 0.</param>
    /// <param name="wantedDegree">0 Standard to 3 Third, or -1 to leave the game's choice.</param>
    /// <param name="finished">Asked before each new run: a stop message when the goal is met, else null.</param>
    /// <param name="foodItemId">Meal to eat before each run when Well Fed is low; 0 for none.</param>
    public void Update(
        bool enabled, ref int runsLeft, CrucibleBoard? onBoard, IPlayerCharacter? player, IObjectTable objects, bool inCombat,
        Func<CrucibleBoard, IReadOnlyList<int>> rosterFor, CrucibleRosterLoader? loader, int wantedDegree = CrucibleLoopRules.DegreeAsSet,
        Func<string?>? finished = null, uint foodItemId = 0)
    {
        var now = DateTime.UtcNow;
        if (onBoard != null)
        {
            _foodTries = 0;
            _foodMissingLogged = false;
            if (!_wasOnBoard)
                _log($"Crucible: {onBoard.Name} on {CrucibleLoopRules.DegreeName(SelectedDegree() ?? -1)}.");
            if (!_wasOnBoard && _entering && runsLeft > 0)
            {
                runsLeft--;
                _log($"Crucible: loop entered {onBoard.Name}; {runsLeft} run(s) left after this one.");
            }

            LastBoard = onBoard;
            _wasOnBoard = true;
            _entering = false;
            _outsideSinceUtc = default;
            return;
        }

        if (_wasOnBoard)
        {
            _wasOnBoard = false;
            _outsideSinceUtc = now;
        }

        // Food first, with or without a loop to run, so the run starts Well Fed.
        var settled = _outsideSinceUtc == default || now - _outsideSinceUtc >= SettleOutside;
        if (player != null && !inCombat && settled && TryEat(now, enabled, player, objects, foodItemId))
            return;

        if (!enabled || runsLeft <= 0 || LastBoard is not { } board || player == null || inCombat)
        {
            _entering = false;
            return;
        }

        if (now < _nextStepUtc || !settled)
            return;

        if (_entering && now - _lastProgressUtc > CrucibleLoopRules.StuckAfter)
        {
            Stop(ref runsLeft, "Loop stopped: the entry screens did not move on for 30 s.");
            return;
        }

        try
        {
            Step(now, ref runsLeft, board, player, objects, rosterFor, loader, wantedDegree, finished, foodItemId);
        }
        catch (Exception ex)
        {
            Stop(ref runsLeft, $"Loop failed: {ex.Message}");
        }
    }

    private void Step(
        DateTime now, ref int runsLeft, CrucibleBoard board, IPlayerCharacter player, IObjectTable objects,
        Func<CrucibleBoard, IReadOnlyList<int>> rosterFor, CrucibleRosterLoader? loader, int wantedDegree, Func<string?>? finished,
        uint foodItemId)
    {
        var yesNo = Visible("SelectYesno");
        if (yesNo != null)
        {
            var prompt = Text(yesNo, 0);
            if (_entering && CrucibleLoopRules.IsEntryWarning(prompt))
            {
                Fire(yesNo, 0);
                Progress(now, "Accepting the board warning.");
            }

            return; // anything else is the player's
        }

        var commence = Visible("ContentsFinderConfirm");
        if (commence != null)
        {
            if (_entering)
            {
                Fire(commence, 8);
                Progress(now, "Commencing.");
            }

            return;
        }

        // Board layout: the degree, then the team, then confirm.
        var layout = Visible("XBMStageDetailList");
        if (layout != null && _entering)
        {
            if (SelectedDegree() is { } degree)
            {
                switch (CrucibleLoopRules.NextDegreeAction(degree, wantedDegree, _degreeSteps))
                {
                    case CrucibleLoopRules.DegreeAction.StepUp or CrucibleLoopRules.DegreeAction.StepDown:
                        _degreeSteps++;
                        Fire(layout, degree < wantedDegree ? CrucibleLoopRules.DegreeStepEvent : CrucibleLoopRules.DegreeStepDownEvent);
                        Progress(now, $"Setting {CrucibleLoopRules.DegreeName(wantedDegree)} (on {CrucibleLoopRules.DegreeName(degree)}).");
                        _nextStepUtc = now + DegreeStepWait;
                        return;
                    case CrucibleLoopRules.DegreeAction.GiveUp:
                        Stop(ref runsLeft, $"Loop stopped: could not set {CrucibleLoopRules.DegreeName(wantedDegree)} — still on "
                                           + $"{CrucibleLoopRules.DegreeName(degree)}. Set it with the arrows beside Crucible Mode "
                                           + "(a degree above Standard needs the Second Master's Board and Blazing Trails).");
                        return;
                }
            }

            var wanted = (_teamWanted ?? rosterFor(board)).Where(p => loader?.Refused.Contains(p) != true).ToList();
            var changes = loader == null ? [] : CrucibleLevelPlan.Changes(loader.Team, wanted);
            if (loader is { Loading: true })
                return;

            if (changes.Count > 0 && loader is { CompositionOpen: true })
            {
                if (_teamTried)
                {
                    Stop(ref runsLeft, "Loop stopped: the team could not be set — check Team Composition. "
                                       + $"(wanted {string.Join(",", wanted)}; team {string.Join(",", loader.Team)})");
                    return;
                }

                _teamTried = true;
                _teamWanted = wanted;
                loader.Load(wanted);
                Progress(now, "Setting the team…");
                return;
            }

            Fire(layout, 8);
            Progress(now, "Confirming the team.");
            return;
        }

        var boards = Visible("XBMStageList");
        if (boards != null && _entering)
        {
            if (!_boardHighlighted)
            {
                Fire(boards, 2, board.Index);
                _boardHighlighted = true;
            }
            else
            {
                Fire(boards, 1, board.Index);
            }

            Progress(now, $"Opening {board.Name}.");
            return;
        }

        var menu = Visible("SelectString");
        if (menu != null)
        {
            if (_entering && Text(menu, 7) == CrucibleLoopRules.ChallengeOption)
            {
                Fire(menu, 0);
                Progress(now, "Challenge.");
            }

            return;
        }

        var list = Visible("SelectIconString");
        if (list != null)
        {
            if (!_entering)
                return;

            var count = (int)Number(list, 5);
            var options = Enumerable.Range(0, Math.Clamp(count, 0, 10)).Select(i => Text(list, 7 + (3 * i))).ToList();
            var pick = CrucibleLoopRules.MenuPick(options);
            if (pick < 0)
            {
                Stop(ref runsLeft, $"Loop stopped: Lauda's list has no \"{CrucibleLoopRules.MenuOption}\".");
                return;
            }

            Fire(list, pick);
            Progress(now, "Lauda: the Crucible.");
            return;
        }

        if (_entering)
            return; // the stuck timer covers a dead end

        if (finished?.Invoke() is { } done)
        {
            Stop(ref runsLeft, done);
            return;
        }

        var lauda = FindLauda(objects, player);
        if (lauda == null || Vector3.Distance(lauda.Position, player.Position) > CrucibleLoopRules.TalkRange)
        {
            Status = $"Stand next to {CrucibleLoopRules.EntryNpc} to start the next run.";
            _nextStepUtc = now + TimeSpan.FromSeconds(2);
            return;
        }

        _entering = true;
        _boardHighlighted = false;
        _teamTried = false;
        _degreeSteps = 0;
        _teamWanted = null;
        TargetSystem.Instance()->InteractWithObject((GameObjectStruct*)lauda.Address, false);
        Progress(now, $"Talking to {CrucibleLoopRules.EntryNpc}.");
    }

    /// <summary>Null away from the lobby.</summary>
    private static Dalamud.Game.ClientState.Objects.Types.IGameObject? FindLauda(IObjectTable objects, IPlayerCharacter player)
        => objects
            // Three Laudas stand on that spot; only the targetable one can be talked to.
            .Where(o => o.ObjectKind == ObjectKind.EventNpc && o.IsTargetable && o.Name.TextValue == CrucibleLoopRules.EntryNpc)
            .OrderBy(o => Vector3.Distance(o.Position, player.Position))
            .FirstOrDefault();

    /// <summary>While one of these is open the game takes no item.</summary>
    private static readonly string[] EntryScreens =
        ["Talk", "SelectIconString", "SelectString", "XBMStageList", "XBMStageDetailList", "SelectYesno", "ContentsFinderConfirm"];

    private DateTime _nextFoodUtc;

    /// <summary>True when a meal was just eaten; nothing else is pressed for 3 s.</summary>
    private bool TryEat(DateTime now, bool enabled, IPlayerCharacter player, IObjectTable objects, uint foodItemId)
    {
        if (foodItemId == 0 || now < _nextFoodUtc)
            return false;

        _nextFoodUtc = now + TimeSpan.FromSeconds(1);
        var lauda = FindLauda(objects, player);
        if (lauda == null)
        {
            // Away from the lobby: the next visit gets its tries back.
            _foodTries = 0;
            _foodMissingLogged = false;
            return false;
        }

        var screenOpen = false;
        foreach (var screen in EntryScreens)
            screenOpen |= Visible(screen) != null;
        if (!CrucibleLoopRules.EatsInLobbyNow(enabled, _entering, screenOpen, Vector3.Distance(lauda.Position, player.Position)))
            return false;

        var left = CrucibleFood.WellFedSecondsLeft(player);
        var hq = CrucibleFood.Held(foodItemId, true);
        var nq = CrucibleFood.Held(foodItemId, false);
        switch (CrucibleLoopRules.NextFood(foodItemId, left, hq, nq, _foodTries))
        {
            case CrucibleLoopRules.FoodStep.EatHq or CrucibleLoopRules.FoodStep.EatNq:
                _foodTries++;
                CrucibleFood.Eat(foodItemId, CrucibleLoopRules.EatsHq(hq, nq, _foodTries));
                Status = "Eating before the run.";
                _log($"Crucible: eating before the run (Well Fed {left / 60f:0} min left, try {_foodTries}).");
                _nextFoodUtc = now + TimeSpan.FromSeconds(3);
                if (_nextStepUtc < _nextFoodUtc)
                    _nextStepUtc = _nextFoodUtc;
                return true;
            case CrucibleLoopRules.FoodStep.NoneHeld when !_foodMissingLogged:
                _foodMissingLogged = true;
                _log("Crucible: the chosen food is not in your bags — this run goes in without it.");
                break;
        }

        return false;
    }

    /// <summary>0 Standard to 3 Third; null without the agent.</summary>
    public static int? SelectedDegree()
    {
        var module = AgentModule.Instance();
        var stage = module == null ? null : (AgentXBMStageDetailList*)module->GetAgentByInternalId(AgentId.XBMStageDetailList);
        return stage == null ? null : (int)stage->SelectedRank;
    }

    private void Progress(DateTime now, string status)
    {
        Status = status;
        _lastProgressUtc = now;
        _nextStepUtc = now + StepEvery;
    }

    private void Stop(ref int runsLeft, string status)
    {
        Status = status;
        _log("Crucible: " + status);
        runsLeft = 0;
        _entering = false;
    }
}
