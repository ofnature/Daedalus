using System.Collections.Generic;

namespace Daedalus.Config.DPS;

/// <summary>
/// Beastmaster (Artemis) settings. Limited job, Lv50 cap, no role actions: no burst, party or mitigation
/// settings (see <see cref="Daedalus.Rotation.Common.Helpers.LimitedJobContentPolicy"/>).
/// </summary>
public sealed class BeastmasterConfig
{
    /// <summary>
    /// The four instinctual skills (Avalanche / Mistral / Spinning / Gale Axe). They spend the whole TP gauge and
    /// have their own 5s recast, independent of the GCD.
    /// </summary>
    public bool EnableInstinctualSkills { get; set; } = true;

    /// <summary>Prefer the affinity that completes an intentional combo (Sunstrider / Moonstalker) over whichever skill is ready.</summary>
    public bool PreferIntentionalCombos { get; set; } = true;

    /// <summary>Order the familiar's instinctual skill with Trick when it is ready.</summary>
    public bool EnableTrick { get; set; } = true;

    /// <summary>
    /// Parting Blow: 1,000 potency in 8y, but the familiar retreats afterwards, ending Trick until the next summon.
    /// Ignored on a Crucible board, where ArtemisCooldownRules.AllowsPartingBlow decides.
    /// </summary>
    public bool EnablePartingBlow { get; set; }

    /// <summary>
    /// Tempered Release once per summon; the familiar stays out afterwards. Wespe's Final Sting is the exception
    /// and follows <see cref="EnablePartingBlow"/>.
    /// </summary>
    public bool EnableTemperedRelease { get; set; } = true;

    /// <summary>Rally when the axes are out of TP, Rallying Cheer when Trick is out of Familiar TP.</summary>
    public bool EnableRally { get; set; } = true;

    /// <summary>Shield Charge as damage in melee, only while a charge stays banked for closing a gap.</summary>
    public bool EnableShieldCharge { get; set; } = true;

    /// <summary>
    /// Shield Charge to close on a target 5-20y away, when the dash is safe (no dodge running, safe ground and
    /// landing, your own target, not moving away from it).
    /// </summary>
    public bool EnableShieldChargeGapClose { get; set; } = true;

    /// <summary>
    /// Borrow the familiar's Kinship once Tempered Release is spent, and press the action Beast Mode becomes
    /// (<c>ArtemisCooldownRules.DecideBeastMode</c> picks which).
    /// </summary>
    public bool EnableBorrow { get; set; } = true;

    /// <summary>
    /// Blow a Battlehorn whenever no familiar is out (after a death, zone change or Parting Blow): the beast that was
    /// out if its horn is ready, otherwise the next horn. Without a familiar there is no Trick, combo or Tempered Release.
    /// </summary>
    public bool KeepFamiliarOut { get; set; } = true;

    #region Crucible

    /// <summary>
    /// Crucible: whenever ready and the familiar has 25% HP or more, Snarl hands it the enemy (it takes all your
    /// damage for 45s).
    /// </summary>
    public bool EnableSnarl { get; set; } = true;

    /// <summary>
    /// Crucible: when the enemy is on a familiar under 25% HP, take it back with Challenge, only while you are above
    /// 70%. Your death ends the run.
    /// </summary>
    public bool EnableChallenge { get; set; } = true;

    /// <summary>
    /// On the Crucible horn screen before each battle, put the three members that hit the battle's weakness on the
    /// Battlehorns (the game does not keep them between battles). Never starts the battle.
    /// </summary>
    public bool AutoCrucibleHorns { get; set; } = true;

    /// <summary>
    /// On a Crucible board, keep max melee range on the enemy whatever the general max-melee switch says; the board
    /// is solo and the axe can otherwise sit out of reach all fight.
    /// </summary>
    public bool CrucibleKeepInMelee { get; set; } = true;

    /// <summary>Record every board run with the goal on Legendary (starts on the board, stops on leaving it).</summary>
    public bool CrucibleAutoRecordLegendary { get; set; } = true;

    /// <summary>
    /// On a board, when the familiar drops under 20% HP: its Tempered Release if still owed, then Parting Blow, so it
    /// retreats instead of being knocked out and keeps its last HP for the run.
    /// </summary>
    public bool CruciblePartingBlowWhenFalling { get; set; } = true;

    /// <summary>Open the Crucible window on entering a board. It closes again on leaving.</summary>
    public bool CrucibleWindowAutoOpen { get; set; } = true;

    /// <summary>Open the Crucible team picker while the board layout or horn screen is up.</summary>
    public bool CrucibleTeamPickerAutoOpen { get; set; } = true;

    /// <summary>
    /// Horn picks per battle, keyed <c>"board:battle"</c> (<c>CrucibleHornPlan.PickKey</c>): Bestiary numbers in horn
    /// order, 0 = Auto. A battle with no entry is all Auto.
    /// </summary>
    public Dictionary<string, int[]> CrucibleHornPicks { get; set; } = [];

    /// <summary>What runs are for: clearing (weakness roster and horns) or levelling (core carries, lowest ranks ride).</summary>
    public Daedalus.Data.CrucibleTeamGoal CrucibleGoal { get; set; } = Daedalus.Data.CrucibleTeamGoal.Clear;

    /// <summary>
    /// Forks that sit the other way round from the game data's left/right, as "board:move". Must default empty: a
    /// list default with items would be appended to on load.
    /// </summary>
    public List<string> CrucibleLearnedForkSides { get; set; } = [];

    /// <summary>The three beasts that carry (Bestiary numbers, 0 = the highest rank not already chosen).</summary>
    public int[] CrucibleCoreTeam { get; set; } = [0, 0, 0];

    /// <summary>Bestiary number to rank, as last seen on Team Composition or the horn screen.</summary>
    public Dictionary<int, int> CrucibleRanks { get; set; } = [];

    /// <summary>Bestiary number to EXP toward the next rank, as the Master's Bestiary last showed it; a drop is a rank-up.</summary>
    public Dictionary<int, int> CrucibleExp { get; set; } = [];

    /// <summary>
    /// Step through the board's screens: start each battle once the horns are set, take the spoils' tokens and the
    /// first treasure, leave shops, rest the most hurt beast at campsites, close the result.
    /// </summary>
    public bool CrucibleAutoPilot { get; set; }

    /// <summary>Autopilot: also take beast gear from the spoils (costs Nameday Attire).</summary>
    public bool CrucibleLootTakeItems { get; set; }

    /// <summary>
    /// Autopilot: also take Crucible items (potions, crucible ash, reraisers, tomes; never beast feed) from the
    /// spoils, up to the ten the game holds. Holding costs nothing, using costs Economic Ethos, ending with ten pays
    /// Habitual Hoarder (1,000 on Board 2 and up). Clear and Level goals only; Legendary leaves them.
    /// </summary>
    public bool CrucibleLootTakePotions { get; set; } = true;

    /// <summary>
    /// Autopilot, Clear and Level goals: drink the strongest beast potion or crucible ash held at 40% HP or less,
    /// through the board HUD's item menu. Costs Economic Ethos (750).
    /// </summary>
    public bool CrucibleUsePotions { get; set; } = true;

    /// <summary>
    /// Runs still to start. With the autopilot on, after a run Daedalus talks to Lauda (you must stand next to her),
    /// opens the same board, sets the goal's team and goes in again; each board entered takes one off.
    /// </summary>
    public int CrucibleLoopRuns { get; set; }

    /// <summary>
    /// Level goal: loop until every captured beast is rank 25 (ranks read off the team and Bestiary screens). Turning
    /// it on fills the run count; a lower run count still stops it first.
    /// </summary>
    public bool CrucibleLoopUntilMaxRank { get; set; }

    /// <summary>
    /// Degree the loop and Start run enter a board on: -1 = as set in game, 0 Standard, 1-3 First to Third Degree. Set
    /// on the board layout before the team.
    /// </summary>
    public int CrucibleDegree { get; set; } = -1;

    /// <summary>
    /// Whose Third Degree clear the degree teams, route and Borrows follow: fuurie's (Wespe's sting opens every
    /// fight) or TPLemont's video guide. Copied to <c>CrucibleDegreeTeams.Active</c> every frame.
    /// </summary>
    public Daedalus.Data.CrucibleDegreePlan CrucibleDegreePlan { get; set; } = Daedalus.Data.CrucibleDegreePlan.Fuurie;

    /// <summary>
    /// Meal eaten before each run when Well Fed is missing or under 25 minutes (HQ first); 0 = none.
    /// <see cref="CrucibleFoodName"/> names it for the setting while none are in the bags.
    /// </summary>
    public uint CrucibleFoodItemId { get; set; }

    public string CrucibleFoodName { get; set; } = "";

    /// <summary>With the autopilot on, walk the board space to space (vnavmesh), taking the suggested side at each fork.</summary>
    public bool CrucibleWalkBoard { get; set; } = true;

    #endregion

    #region Battlehorns

    /// <summary>
    /// Out of combat, when the Battlehorns do not match <see cref="BattlehornTeam"/>, open the Master's Bestiary,
    /// assign the team and close it.
    /// </summary>
    public bool AutoSetBattlehorns { get; set; }

    /// <summary>Id of the chosen team in <see cref="Daedalus.Data.BattlehornTeams"/>.</summary>
    public string BattlehornTeam { get; set; } = "single-target";

    /// <summary>The player's own team: Bestiary numbers per horn, 0 = leave alone.</summary>
    public int[] SavedBattlehorns { get; set; } = [0, 0, 0];

    #endregion

    #region Capture

    /// <summary>
    /// Record the Gauge action's scan text into the beast-capture ledger. Debug builds only: the tooling is compiled
    /// out of Release, where this does nothing.
    /// </summary>
    public bool EnableScanLogging { get; set; } = true;

    /// <summary>
    /// Fire Capture at beasts the ledger already knows are capturable (all builds). Independent of
    /// <see cref="EnableScanLogging"/> so collection can run without acting on it.
    /// </summary>
    public bool EnableAutoCapture { get; set; }

    /// <summary>
    /// Seconds before the beast's estimated death to apply Capture (the debuff lasts 120s). Clamped at runtime to the
    /// debuff window minus <see cref="CaptureSafetyMarginSeconds"/>.
    /// </summary>
    public float CaptureLeadSeconds { get; set; } = 20f;

    /// <summary>Seconds kept between the end of the Capture debuff and the expected kill, against a TTK estimate that runs low.</summary>
    public float CaptureSafetyMarginSeconds { get; set; } = 10f;

    #endregion
}
