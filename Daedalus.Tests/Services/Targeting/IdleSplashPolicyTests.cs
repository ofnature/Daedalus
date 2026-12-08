using System.IO;
using System.Numerics;
using Daedalus.Config;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// Area attacks stay off mobs that are in no fight at all.
/// <para>
/// Field 2026-11-28, Eureka Pagos, where mobs stand close together: Lord of Crowns, Gravity, Outburst, Ruin IV,
/// Pom Muse and Mog of the Ages were each the first thing to touch a mob that then joined the fight, and the
/// mob went for the healer or caster who had cast it.
/// </para>
/// </summary>
public sealed class IdleSplashPolicyTests
{
    private const float Radius = 5f;

    private static AoEAnchorPolicy.Candidate Ours(ulong id, float x)
        => new(id, new Vector3(x, 0f, 0f), InOurFight: true);

    private static AoEAnchorPolicy.Bystander Idle(float x, float hitbox = 0f)
        => new(new Vector3(x, 0f, 0f), hitbox);

    // ── what counts as idle ──────────────────────────────────────────────────────────────────

    [Fact]
    public void AMobWithNoFlagAndNoTargetIsIdle()
        => Assert.True(IdleSplashPolicy.IsIdle(ownCombatFlag: false, hasTarget: false, isHardTarget: false, isTrainingDummy: false));

    /// <summary>
    /// A mob a stranger is fighting is already in a fight: clipping it pulls nothing, and FATEs and critical
    /// encounters are made of exactly these.
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AMobInAnyFightIsNotIdle(bool ownCombatFlag, bool hasTarget)
        => Assert.False(IdleSplashPolicy.IsIdle(ownCombatFlag, hasTarget, isHardTarget: false, isTrainingDummy: false));

    /// <summary>The player's own hard target is deliberate, pulled or not.</summary>
    [Fact]
    public void TheHardTargetIsNeverIdle()
        => Assert.False(IdleSplashPolicy.IsIdle(false, false, isHardTarget: true, isTrainingDummy: false));

    /// <summary>Three dummies in a row: only the one being hit is in combat, and the area rotation must still run.</summary>
    [Fact]
    public void AStrikingDummyIsNeverIdle()
        => Assert.False(IdleSplashPolicy.IsIdle(false, false, isHardTarget: false, isTrainingDummy: true));

    // ── what a held area attack is worth ─────────────────────────────────────────────────────

    /// <summary>Capped at one: every "three or more" check falls to the single-target line.</summary>
    [Theory]
    [InlineData(5, 1)]
    [InlineData(2, 1)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void AnAreaAttackThatWouldClipAnIdleMobIsWorthOneTarget(int hits, int credited)
        => Assert.Equal(credited, IdleSplashPolicy.Credit(hits, wouldClipIdle: true));

    [Fact]
    public void WithNothingToClipTheCountIsUntouched()
        => Assert.Equal(5, IdleSplashPolicy.Credit(5, wouldClipIdle: false));

    // ── where a targeted circle may be aimed ─────────────────────────────────────────────────

    /// <summary>THE case: the best cluster has an idle mob standing in it, a smaller one does not.</summary>
    [Fact]
    public void TheCircleGoesWhereNoIdleMobStands()
    {
        var (id, hits) = AoEAnchorPolicy.BestCircle(
            [Ours(1, 0f), Ours(2, 1f), Ours(3, 2f), Ours(4, 30f), Ours(5, 31f)], Radius, [Idle(3f)]);

        Assert.Equal(4UL, id);
        Assert.Equal(2, hits);
    }

    /// <summary>Nowhere clear: no circle at all, and the caller falls back to single target.</summary>
    [Fact]
    public void WithAnIdleMobInEveryCircleThereIsNoAim()
    {
        var (id, hits) = AoEAnchorPolicy.BestCircle([Ours(1, 0f), Ours(2, 1f)], Radius, [Idle(4f)]);

        Assert.Equal(0UL, id);
        Assert.Equal(0, hits);
    }

    /// <summary>The splash reaches a big mob's edge before its centre.</summary>
    [Theory]
    [InlineData(7.9f, 3f, true)]   // centre 7.9y away, 3y hitbox: the 5y circle touches it
    [InlineData(8.1f, 3f, false)]
    [InlineData(5.1f, 0f, false)]
    public void ABystandersHitboxCounts(float distance, float hitbox, bool clipped)
        => Assert.Equal(clipped, AoEAnchorPolicy.ClipsBystander(Vector3.Zero, Radius, [Idle(distance, hitbox)]));

    [Fact]
    public void WithTheGuardOffNothingChanges()
    {
        var (id, hits) = AoEAnchorPolicy.BestCircle([Ours(1, 0f), Ours(2, 1f)], Radius);

        Assert.Equal(1UL, id);
        Assert.Equal(2, hits);
    }

    // ── wiring ───────────────────────────────────────────────────────────────────────────────

    /// <summary>On unless turned off: off, a stray hit kept bringing mobs onto healers and casters.</summary>
    [Fact]
    public void ItIsOnByDefault()
        => Assert.True(new TargetingConfig().AvoidSplashOnIdleEnemies);

    /// <summary>All three shared area decisions go through the guard, or a job's area attack slips past it.</summary>
    [Fact]
    public void EveryAreaDecisionAsks()
    {
        var source = File.ReadAllText(Path.Combine(Root(), "Daedalus", "Services", "Targeting", "TargetingService.cs"));

        Assert.Equal(2, Count(source, "return CreditSplash(count, idle);"));
        Assert.Contains("AoEAnchorPolicy.BestCircle(_aoeCandidates, aoeRadius, _aoeBystanders)", source);
        Assert.Contains("if (!_configuration.Targeting.AvoidSplashOnIdleEnemies)", source);
    }

    /// <summary>Lord of Crowns fires on "anything here?", so the capped count alone would let it through.</summary>
    [Fact]
    public void LordOfCrownsAsksForItself()
    {
        var source = File.ReadAllText(Path.Combine(Root(), "Daedalus", "Rotation", "AstraeaCore", "Modules", "DamageModule.cs"));

        Assert.Contains("SplashWouldPullIdleEnemy(ASTActions.LordOfCrowns.Radius, player)", source);
    }

    [Fact]
    public void TheHeldLineNamesTheMobById()
        => Assert.Equal(
            "Area attack held: it would hit Pagos Puk [40001234], which is in no fight",
            IdleSplashPolicy.Describe("Pagos Puk", 0x40001234));

    private static int Count(string haystack, string needle)
    {
        var n = 0;
        for (var i = haystack.IndexOf(needle, System.StringComparison.Ordinal); i >= 0;
             i = haystack.IndexOf(needle, i + needle.Length, System.StringComparison.Ordinal))
            n++;
        return n;
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        return dir!.FullName;
    }
}
