using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>
/// Going back into the Crucible for the next run: Lauda's menu (a list with "Crucible of the Unbroken" when she also
/// has a quest), "Challenge the Crucible of the Unbroken.", the board list, the team, the "※ … Proceed to challenge
/// this board?" warning, Commence.
/// </summary>
public static class CrucibleLoopRules
{
    public const string EntryNpc = "Lauda";

    /// <summary>The Central Shroud, where Lauda stands (near Bentbranch, X:21.9 Y:22.8).</summary>
    public const ushort LaudaTerritoryId = 148;

    /// <summary>No walking: the loop starts where the last run left the player.</summary>
    public const float TalkRange = 6.5f;

    /// <summary>Her list option for the Crucible, when she shows a list first.</summary>
    public const string MenuOption = "Crucible of the Unbroken";

    /// <summary>The first line of her Crucible menu.</summary>
    public const string ChallengeOption = "Challenge the Crucible of the Unbroken.";

    /// <summary>Give up if no entry screen moves on for this long.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Degrees on the board layout (AgentXBMStageDetailList.SelectedRank): 0 Standard, 1-3. Stepping does not wrap, and
    /// the choice survives backing out.
    /// </summary>
    public const int DegreeCount = 4;

    /// <summary>The layout's callback that steps the degree up one (▶).</summary>
    public const int DegreeStepEvent = 5;

    /// <summary>
    /// The ◀ callback. Inferred, never seen pressed: every known callback is the button's event param minus one, and ◀
    /// is event 5.
    /// </summary>
    public const int DegreeStepDownEvent = 4;

    /// <summary>The setting that leaves the game's degree alone.</summary>
    public const int DegreeAsSet = -1;

    /// <summary>A rank never read counts as below 25.</summary>
    public static IReadOnlyList<int> BelowMaxRank(IEnumerable<int> captured, Func<int, int?> knownRank)
        => captured.Where(no => (knownRank(no) ?? 0) < CrucibleLevelPlan.MaxRank).ToList();

    /// <summary>The stop message once every captured beast is rank 25, else null. No beasts read is not done.</summary>
    public static string? LevelingFinished(IReadOnlyCollection<int> captured, Func<int, int?> knownRank)
        => captured.Count > 0 && BelowMaxRank(captured, knownRank).Count == 0
            ? "Loop finished: every beast is rank 25."
            : null;

    /// <summary>-1 = as set in game, 0 Standard, 1-3. Third Degree runs always go in on Third Degree.</summary>
    public static int EnteredDegree(CrucibleTeamGoal goal, int picked) => goal == CrucibleTeamGoal.ThirdDegree ? 3 : picked;

    /// <summary>Legendary and Third Degree are one attempt each, never looped.</summary>
    public static bool IsOneShot(CrucibleTeamGoal goal) => goal is CrucibleTeamGoal.Legendary or CrucibleTeamGoal.ThirdDegree;

    public static int RunsLeft(CrucibleTeamGoal goal, int runs) => IsOneShot(goal) ? Math.Min(runs, 1) : runs;

    /// <summary>High enough that the count never runs out before every beast is rank 25.</summary>
    public const int UntilMaxRankRuns = 999;

    /// <summary>
    /// The runs Start run sets when none are left: Level with "until all rank 25" loops on, else one run.
    /// </summary>
    public static int RunsForStart(CrucibleTeamGoal goal, bool untilMaxRank)
        => goal == CrucibleTeamGoal.Level && untilMaxRank ? UntilMaxRankRuns : 1;

    /// <summary>The degree a result screen's mode text names; 0 for anything else.</summary>
    public static int DegreeOfMode(string mode) => mode.Trim() switch
    {
        "First Degree" => 1,
        "Second Degree" => 2,
        "Third Degree" => 3,
        _ => 0,
    };

    public static string DegreeName(int degree) => degree switch
    {
        0 => "Standard",
        1 => "First Degree",
        2 => "Second Degree",
        3 => "Third Degree",
        _ => "as set in game",
    };

    public enum DegreeAction { Ready, StepUp, StepDown, GiveUp }

    /// <summary>
    /// Ready when the degree is the wanted one (or the setting leaves it alone), else one step toward it. Gives up after
    /// <see cref="DegreeCount"/> steps (a locked degree, or a step that does nothing).
    /// </summary>
    public static DegreeAction NextDegreeAction(int current, int wanted, int stepsTaken)
    {
        if (wanted is < 0 or >= DegreeCount || current == wanted)
            return DegreeAction.Ready;
        if (stepsTaken >= DegreeCount)
            return DegreeAction.GiveUp;
        return current < wanted ? DegreeAction.StepUp : DegreeAction.StepDown;
    }

    /// <summary>Which line of Lauda's first list is the Crucible; -1 when it is not offered.</summary>
    public static int MenuPick(IReadOnlyList<string> options)
    {
        for (var i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i], MenuOption, StringComparison.Ordinal))
                return i;
        }

        return -1;
    }

    /// <summary>
    /// The warnings before a board ("※Your current team is smaller than the maximum allowance.", "※One or more of
    /// your familiars has a lower beast rank than is recommended."), both ending in "Proceed to challenge this board?".
    /// </summary>
    public static bool IsEntryWarning(string prompt) =>
        prompt.StartsWith('※') && prompt.Contains("Proceed to challenge this board?", StringComparison.Ordinal);

    /// <summary>Well Fed status id.</summary>
    public const uint WellFedStatusId = 48;

    /// <summary>
    /// Eat before a run when Well Fed has less than this left. A meal gives 30 minutes and a Third Degree board runs
    /// about 20.
    /// </summary>
    public const float FoodRefreshBelowSeconds = 25 * 60;

    /// <summary>Tries before a run; past them the run goes in without.</summary>
    public const int FoodTriesPerRun = 2;

    /// <summary>Lauda within this far means the Crucible's lobby, where food is eaten.</summary>
    public const float LobbyRange = 40f;

    /// <summary>
    /// Food is eaten in the lobby with none of Lauda's screens open, whoever starts the run, so a run begun with Start
    /// run from the board layout eats too.
    /// </summary>
    public static bool EatsInLobbyNow(bool enabled, bool entering, bool entryScreenOpen, float? yalmsToLauda)
        => enabled && !entering && !entryScreenOpen && yalmsToLauda is { } yalms && yalms <= LobbyRange;

    /// <summary>The first try eats the HQ meal when one is held; the second the NQ, unless only HQ is held.</summary>
    public static bool EatsHq(int hqHeld, int nqHeld, int tryNumber)
        => hqHeld > 0 && (tryNumber <= 1 || nqHeld <= 0);

    public enum FoodStep
    {
        None,
        EatHq,
        EatNq,

        /// <summary>The chosen meal is not in the bags: go in without it.</summary>
        NoneHeld,
    }

    /// <summary>The chosen meal (HQ first) when Well Fed is missing or running low.</summary>
    public static FoodStep NextFood(uint foodItemId, float wellFedSecondsLeft, int hqHeld, int nqHeld, int triesThisRun)
    {
        if (foodItemId == 0 || wellFedSecondsLeft >= FoodRefreshBelowSeconds || triesThisRun >= FoodTriesPerRun)
            return FoodStep.None;
        if (hqHeld > 0)
            return FoodStep.EatHq;
        return nqHeld > 0 ? FoodStep.EatNq : FoodStep.NoneHeld;
    }
}
