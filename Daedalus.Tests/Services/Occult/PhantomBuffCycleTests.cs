using Daedalus.Data;
using Daedalus.Services.Occult;
using Xunit;

namespace Daedalus.Tests.Services.Occult;

/// <summary>The phantom buff cycle switches your support job up to four times and must always give it back.</summary>
public class PhantomBuffCycleTests
{
    private sealed class FakeWorld : IPhantomBuffWorld
    {
        public PhantomJob ActiveJob { get; set; } = PhantomJob.Cannoneer;
        public Dictionary<PhantomJob, byte> Levels { get; } = new()
        {
            [PhantomJob.Knight] = 5,
            [PhantomJob.Bard] = 5,
            [PhantomJob.Monk] = 5,
            [PhantomJob.Dancer] = 5,
        };

        public IReadOnlyDictionary<PhantomJob, byte> JobLevels => Levels;
        public bool InOccultZone { get; set; } = true;
        public bool InCombat { get; set; }
        public bool NearKnowledgeCrystal { get; set; } = true;

        public bool RefuseSwitch { get; set; }
        public bool RefuseCast { get; set; }
        public bool CastNeverLands { get; set; }
        public PhantomJob? FailSwitchTo { get; set; }

        /// <summary>
        /// Refuses the first N switches to this job, as the game does while you are still locked from the
        /// buff you just cast.
        /// </summary>
        public PhantomJob? RefuseFirstSwitchesTo { get; set; }

        public int RefuseFirstSwitchesCount { get; set; }

        public readonly List<PhantomJob> SwitchLog = new();
        public readonly List<uint> CastLog = new();
        public readonly Dictionary<uint, float> Statuses = new();

        public bool ChangeSupportJob(PhantomJob job)
        {
            SwitchLog.Add(job);
            if (RefuseSwitch || FailSwitchTo == job)
                return false;

            if (RefuseFirstSwitchesTo == job && RefuseFirstSwitchesCount > 0)
            {
                RefuseFirstSwitchesCount--;
                return false;
            }

            ActiveJob = job;
            return true;
        }

        public bool CanCast(uint actionId) => !RefuseCast;

        public bool Cast(uint actionId, string actionName)
        {
            CastLog.Add(actionId);
            if (CastNeverLands)
                return true;

            // Inquiring Mind grants the whole set at once.
            if (actionId == PhantomBuffPolicy.InquiringMindActionId)
            {
                foreach (var b in PhantomBuffs.All)
                {
                    if (Levels.TryGetValue(b.Job, out var lv) && lv >= b.RequiredLevel)
                        Statuses[b.StatusId] = 1800f;
                }

                return true;
            }

            var buff = FindBuff(actionId);
            if (buff is { } single)
                Statuses[single.StatusId] = 1800f;

            return true;
        }

        public float StatusRemaining(uint statusId)
            => Statuses.TryGetValue(statusId, out var v) ? v : 0f;

        private static PhantomBuff? FindBuff(uint actionId)
        {
            foreach (var b in PhantomBuffs.All)
            {
                if (b.ActionId == actionId)
                    return b;
            }

            return null;
        }
    }

    private static PhantomBuffCycleService Cycle(FakeWorld world)
        => new(world) { DeltaSeconds = () => 0.5f };

    private static void RunToCompletion(PhantomBuffCycleService cycle, int maxTicks = 2000)
    {
        for (var i = 0; i < maxTicks && cycle.IsRunning; i++)
            cycle.Tick();
    }

    [Fact]
    public void Returns_to_the_job_you_started_on()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Cannoneer };
        var cycle = Cycle(world);

        Assert.True(cycle.Start(_ => true));
        Assert.Equal(PhantomJob.Cannoneer, cycle.StartingJob);
        RunToCompletion(cycle);

        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
        Assert.Equal(BuffCycleState.Idle, cycle.State);
    }

    [Fact]
    public void Returns_to_the_starting_job_even_when_combat_interrupts()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Oracle };
        var cycle = Cycle(world);
        cycle.Start(_ => true);

        cycle.Tick();
        cycle.Tick();
        world.InCombat = true;

        // Combat aborts the cycle; the restore completes once combat clears.
        cycle.Tick();
        world.InCombat = false;
        RunToCompletion(cycle);

        Assert.Equal(PhantomJob.Oracle, world.ActiveJob);
    }

    [Fact]
    public void Returns_to_the_starting_job_when_a_cast_never_lands()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Thief, CastNeverLands = true };
        var cycle = Cycle(world);
        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(PhantomJob.Thief, world.ActiveJob);
    }

    [Fact]
    public void Does_not_switch_jobs_at_all_when_there_is_nothing_to_collect()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Chemist };
        var cycle = Cycle(world);

        Assert.False(cycle.Start(_ => false));
        Assert.Empty(world.SwitchLog);
        Assert.Equal(PhantomJob.Chemist, world.ActiveJob);
    }

    [Fact]
    public void Skips_locked_and_underlevelled_jobs_and_says_which()
    {
        var world = new FakeWorld();
        world.Levels.Remove(PhantomJob.Dancer);   // never unlocked
        world.Levels[PhantomJob.Monk] = 1;        // Counterstance needs 3

        var cycle = Cycle(world);
        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(2, world.CastLog.Count);
        Assert.Contains("Buffed 2 of 2", cycle.LastOutcome);
        Assert.Contains("Monk Lv1 (needs 3)", cycle.LastOutcome);
        Assert.Contains("Dancer not unlocked", cycle.LastOutcome);
    }

    [Fact]
    public void A_disabled_buff_is_skipped_silently()
    {
        var world = new FakeWorld();
        var cycle = Cycle(world);
        cycle.Start(b => b.Job != PhantomJob.Bard);
        RunToCompletion(cycle);

        Assert.Equal(3, world.CastLog.Count);
        Assert.DoesNotContain("Bard", cycle.LastOutcome);
        Assert.Contains("Buffed 3 of 3", cycle.LastOutcome);
    }

    [Fact]
    public void One_refused_job_does_not_abort_the_rest()
    {
        var world = new FakeWorld { FailSwitchTo = PhantomJob.Monk };
        var cycle = Cycle(world);
        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(3, world.CastLog.Count);
        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
    }

    [Fact]
    public void Refuses_to_start_outside_the_zone_or_in_combat()
    {
        var outside = new FakeWorld { InOccultZone = false };
        Assert.False(Cycle(outside).Start(_ => true));
        Assert.Contains("Occult", Cycle(outside).BlockedReason());

        var fighting = new FakeWorld { InCombat = true };
        Assert.False(Cycle(fighting).Start(_ => true));
        Assert.Equal("In combat", Cycle(fighting).BlockedReason());
    }

    [Fact]
    public void A_running_cycle_cannot_be_started_twice()
    {
        var world = new FakeWorld();
        var cycle = Cycle(world);
        cycle.Start(_ => true);
        cycle.Tick();

        Assert.False(cycle.Start(_ => true));
        Assert.Equal("Already running", cycle.BlockedReason());
    }

    [Fact]
    public void A_fresh_application_is_required_not_merely_the_status_existing()
    {
        // A buff already up must not make a failed cast look successful.
        var world = new FakeWorld { CastNeverLands = true };
        foreach (var b in PhantomBuffs.All)
            world.Statuses[b.StatusId] = 300f;   // present, but old

        var cycle = Cycle(world);
        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Contains("Buffed 0 of 4", cycle.LastOutcome);
    }

    [Fact]
    public void An_automatic_refresh_leaves_buffs_that_are_still_up()
    {
        var world = new FakeWorld();
        foreach (var b in PhantomBuffs.All)
            world.Statuses[b.StatusId] = 1500f;   // all comfortably up

        var cycle = Cycle(world);
        var started = cycle.Start(_ => true, skipFresh: true, freshThresholdSeconds: 600f);

        Assert.False(started);
        Assert.Empty(world.SwitchLog);
    }

    [Fact]
    public void An_automatic_refresh_still_tops_up_the_one_running_out()
    {
        var world = new FakeWorld();
        foreach (var b in PhantomBuffs.All)
            world.Statuses[b.StatusId] = 1500f;
        world.Statuses[PhantomBuffs.All[2].StatusId] = 60f;   // Monk about to drop

        var cycle = Cycle(world);
        Assert.True(cycle.Start(_ => true, skipFresh: true, freshThresholdSeconds: 600f));
        RunToCompletion(cycle);

        Assert.Equal(PhantomBuffs.All[2].ActionId, Assert.Single(world.CastLog));
        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
    }

    /// <summary>
    /// The game refuses the switch while you are locked from the last buff and prints an error per
    /// refusal, so the restore must not retry every frame.
    /// </summary>
    [Fact]
    public void A_refused_restore_is_retried_about_once_a_second_not_every_frame()
    {
        var world = new FakeWorld { FailSwitchTo = PhantomJob.Cannoneer };   // never lets it back
        var cycle = Cycle(world);   // 0.5s per tick
        Assert.True(cycle.Start(_ => true));
        RunToCompletion(cycle, maxTicks: 400);

        var restoreAttempts = world.SwitchLog.FindAll(j => j == PhantomJob.Cannoneer).Count;

        // A 15s step timeout at one attempt a second; unthrottled it would be 30 attempts here.
        Assert.InRange(restoreAttempts, 1, 20);

        Assert.Equal(BuffCycleState.Faulted, cycle.State);
    }

    [Fact]
    public void The_first_restore_attempt_is_not_delayed()
    {
        var world = new FakeWorld();
        var cycle = Cycle(world);
        Assert.True(cycle.Start(_ => true));
        RunToCompletion(cycle);

        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
        Assert.Equal(BuffCycleState.Idle, cycle.State);
    }

    [Fact]
    public void A_restore_that_is_refused_briefly_still_succeeds()
    {
        // A few refusals while the cast lock expires, then it goes through.
        var world = new FakeWorld
        {
            RefuseFirstSwitchesTo = PhantomJob.Cannoneer,
            RefuseFirstSwitchesCount = 3,
        };

        var cycle = Cycle(world);
        Assert.True(cycle.Start(_ => true));
        RunToCompletion(cycle, maxTicks: 400);

        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
        Assert.Equal(BuffCycleState.Idle, cycle.State);
    }

    /// <summary>A Lv15 Freelancer at a Knowledge Crystal gets all four buffs from Inquiring Mind.</summary>
    [Fact]
    public void Level15_freelancer_at_a_crystal_casts_once()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Cannoneer };
        world.Levels[PhantomJob.Freelancer] = 15;
        var cycle = Cycle(world);

        Assert.True(cycle.Start(_ => true));
        RunToCompletion(cycle);

        Assert.Equal(new[] { PhantomBuffPolicy.InquiringMindActionId }, world.CastLog);
        Assert.Contains(PhantomJob.Freelancer, world.SwitchLog);
        Assert.Equal(PhantomJob.Cannoneer, world.ActiveJob);
        foreach (var buff in PhantomBuffs.All)
            Assert.True(world.StatusRemaining(buff.StatusId) > 0f, $"{buff.ActionName} should be up");
    }

    [Fact]
    public void One_cast_is_reported_as_the_whole_set()
    {
        var world = new FakeWorld();
        world.Levels[PhantomJob.Freelancer] = 15;
        var cycle = Cycle(world);

        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.StartsWith("Buffed 4 of 4", cycle.LastOutcome);
    }

    /// <summary>Inquiring Mind grants whatever qualifies and skips the rest by itself.</summary>
    [Fact]
    public void An_underlevelled_job_neither_blocks_nor_multiplies_the_cast()
    {
        var world = new FakeWorld();
        world.Levels[PhantomJob.Freelancer] = 15;
        world.Levels[PhantomJob.Monk] = 2;               // Counterstance needs 3
        var cycle = Cycle(world);

        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Single(world.CastLog);
        Assert.StartsWith("Buffed 3 of 3", cycle.LastOutcome);
        Assert.Contains("Monk Lv2 (needs 3)", cycle.LastOutcome);
    }

    [Fact]
    public void Below_level_15_still_tours_the_jobs()
    {
        var world = new FakeWorld();
        world.Levels[PhantomJob.Freelancer] = 14;
        var cycle = Cycle(world);

        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(4, world.CastLog.Count);
        Assert.DoesNotContain(PhantomBuffPolicy.InquiringMindActionId, world.CastLog);
    }

    [Fact]
    public void Without_freelancer_at_all_it_tours_the_jobs()
    {
        var world = new FakeWorld();
        var cycle = Cycle(world);

        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(4, world.CastLog.Count);
    }

    /// <summary>Away from a crystal Inquiring Mind does nothing, while the individual buffs still land.</summary>
    [Fact]
    public void Away_from_a_crystal_it_tours_the_jobs()
    {
        var world = new FakeWorld { NearKnowledgeCrystal = false };
        world.Levels[PhantomJob.Freelancer] = 15;
        var cycle = Cycle(world);

        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.Equal(4, world.CastLog.Count);
        Assert.DoesNotContain(PhantomBuffPolicy.InquiringMindActionId, world.CastLog);
    }

    [Fact]
    public void Nothing_to_collect_moves_nothing()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Oracle };
        world.Levels[PhantomJob.Freelancer] = 15;
        var cycle = Cycle(world);

        Assert.False(cycle.Start(_ => false));

        Assert.Empty(world.SwitchLog);
        Assert.Empty(world.CastLog);
        Assert.Equal(PhantomJob.Oracle, world.ActiveJob);
    }

    [Fact]
    public void Treasuresight_switches_to_freelancer_casts_and_switches_back()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.PhantomBlackMage };
        world.Levels[PhantomJob.Freelancer] = 10;
        var cycle = Cycle(world);

        Assert.True(cycle.StartTreasuresight());
        RunToCompletion(cycle);

        Assert.Equal([PhantomJob.Freelancer, PhantomJob.PhantomBlackMage], world.SwitchLog);
        Assert.Equal([PhantomBuffPolicy.TreasuresightActionId], world.CastLog);
        Assert.Equal(PhantomJob.PhantomBlackMage, world.ActiveJob);
        Assert.Equal(BuffCycleState.Idle, cycle.State);
        Assert.StartsWith("Occult Treasuresight cast", cycle.LastOutcome);
    }

    /// <summary>Treasuresight leaves no status behind, so there is nothing to wait for.</summary>
    [Fact]
    public void Treasuresight_does_not_wait_for_a_buff()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Oracle, CastNeverLands = true };
        world.Levels[PhantomJob.Freelancer] = 10;
        var cycle = Cycle(world);

        cycle.StartTreasuresight();
        RunToCompletion(cycle, maxTicks: 10);

        Assert.False(cycle.IsRunning);
        Assert.Equal(PhantomJob.Oracle, world.ActiveJob);
    }

    [Fact]
    public void Treasuresight_on_freelancer_already_switches_nothing()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Freelancer };
        world.Levels[PhantomJob.Freelancer] = 12;
        var cycle = Cycle(world);

        cycle.StartTreasuresight();
        RunToCompletion(cycle);

        Assert.Empty(world.SwitchLog);
        Assert.Single(world.CastLog);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(20, true)]
    public void Treasuresight_needs_freelancer_level_ten(byte level, bool unlocked)
    {
        var world = new FakeWorld();
        if (level > 0)
            world.Levels[PhantomJob.Freelancer] = level;
        var cycle = Cycle(world);

        Assert.Equal(unlocked, cycle.TreasuresightUnlocked);
        Assert.Equal(unlocked, cycle.StartTreasuresight());
        if (!unlocked)
            Assert.Empty(world.SwitchLog);
    }

    /// <summary>Not slotted on the Freelancer bar: say so, and still give the job back.</summary>
    [Fact]
    public void Treasuresight_that_cannot_be_cast_says_why_and_restores_the_job()
    {
        var world = new FakeWorld { ActiveJob = PhantomJob.Knight, RefuseCast = true };
        world.Levels[PhantomJob.Freelancer] = 10;
        var cycle = Cycle(world);

        cycle.StartTreasuresight();
        RunToCompletion(cycle);

        Assert.Empty(world.CastLog);
        Assert.Equal(PhantomJob.Knight, world.ActiveJob);
        Assert.Contains("duty bar", cycle.LastOutcome);
    }

    [Fact]
    public void Treasuresight_refuses_in_combat_and_while_a_cycle_is_running()
    {
        var world = new FakeWorld { InCombat = true };
        world.Levels[PhantomJob.Freelancer] = 10;
        var cycle = Cycle(world);
        Assert.False(cycle.StartTreasuresight());

        world.InCombat = false;
        Assert.True(cycle.Start(_ => true));
        Assert.False(cycle.StartTreasuresight());
    }

    /// <summary>A buff tour after an errand reports buffs again, not the errand's line.</summary>
    [Fact]
    public void A_buff_cycle_after_treasuresight_reports_buffs()
    {
        var world = new FakeWorld { NearKnowledgeCrystal = false };
        world.Levels[PhantomJob.Freelancer] = 10;
        var cycle = Cycle(world);

        cycle.StartTreasuresight();
        RunToCompletion(cycle);
        cycle.Start(_ => true);
        RunToCompletion(cycle);

        Assert.DoesNotContain("Treasuresight", cycle.LastOutcome);
        Assert.Equal(5, world.CastLog.Count);
    }
}
