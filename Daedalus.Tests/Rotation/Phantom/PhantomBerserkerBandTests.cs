using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Daedalus.Data;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Deadly Blow gains up to 2,000 potency (200 base) from damage taken under Pent-up Rage, which Rage grants.
public sealed class PhantomBerserkerBandTests
{
    private const uint Rage = 41592;
    private const uint DeadlyBlow = 41594;

    [Theory]
    [InlineData(10f)]
    [InlineData(6f)]
    [InlineData(PhantomBandRules.PentUpRageSpendWindowSeconds + 0.1f)]
    public void HoldsWhilePentUpRageIsStillSoaking(float remaining)
    {
        var hold = PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: true, rageCooldownRemaining: 58f, pentUpRageRemaining: remaining);

        Assert.NotNull(hold);
        Assert.Contains("soaking", hold);
    }

    [Theory]
    [InlineData(PhantomBandRules.PentUpRageSpendWindowSeconds)]
    [InlineData(1f)]
    [InlineData(0.1f)]
    public void FiresAsPentUpRageIsAboutToExpire(float remaining)
        => Assert.Null(PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: true, rageCooldownRemaining: 52f, pentUpRageRemaining: remaining));

    // A Deadly Blow spent now would be on its 30s cooldown for the whole 10s window Rage is about to open.
    [Fact]
    public void HoldsForRageWhenRageIsReady()
    {
        var hold = PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: true, rageCooldownRemaining: 0f, pentUpRageRemaining: 0f);

        Assert.NotNull(hold);
        Assert.Contains("Rage is ready", hold);
    }

    // Deadly Blow's recast is half of Rage's, so every other one has no window to wait for.
    [Fact]
    public void FiresFreelyOffCycleWhileRageIsOnCooldown()
        => Assert.Null(PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: true, rageCooldownRemaining: 35f, pentUpRageRemaining: 0f));

    // An unslotted Rage never goes on cooldown, so waiting for it would hold Deadly Blow forever.
    [Fact]
    public void NeverWaitsForARageThatIsNotSlotted()
        => Assert.Null(PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: false, rageCooldownRemaining: 0f, pentUpRageRemaining: 0f));

    [Fact]
    public void AnActiveWindowIsSoakedEvenIfRageIsNoLongerSlotted()
        => Assert.NotNull(PhantomBandRules.DeadlyBlowHoldReason(rageSlotted: false, rageCooldownRemaining: 0f, pentUpRageRemaining: 8f));

    // Rage's status has LockControl in the game data, so it is a 10s root behind the stand-still gate.
    [Fact]
    public void RageRootsForItsFullTenSeconds()
        => Assert.Equal(10f, PhantomBandRules.RootSeconds(Rage));

    [Fact]
    public void DeadlyBlowDoesNotRoot()
        => Assert.Equal(0f, PhantomBandRules.RootSeconds(DeadlyBlow));

    // Rage is an ability, so no GCD wait is added. 49077 is Occult Jump (2s).
    [Fact]
    public void TheStandForRageIsTheLockAloneAndOccultJumpIsUnchanged()
    {
        Assert.Equal(10f, PhantomBandRules.StillSecondsForCast(gcdRemaining: 1.4f, isGcd: false, castSeconds: PhantomBandRules.RootSeconds(Rage)), 3);
        Assert.Equal(2f, PhantomBandRules.RootSeconds(49077));
    }

    // An enemy cast usually shows before its telegraph is drawn, which the ground check cannot see.
    [Fact]
    public void RageHoldsWhileAnEnemyIsCasting()
    {
        var hold = PhantomBandRules.RageHoldReason(enemyCasting: true, secondsSinceEngineSteered: double.MaxValue);

        Assert.NotNull(hold);
        Assert.Contains("casting", hold);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(3.0)]
    [InlineData(PhantomBandRules.RageCalmSeconds - 0.1)]
    public void RageHoldsUntilTheFightHasBeenCalm(double secondsSinceDodge)
    {
        var hold = PhantomBandRules.RageHoldReason(enemyCasting: false, secondsSinceDodge);

        Assert.NotNull(hold);
        Assert.Contains("calm", hold);
    }

    [Theory]
    [InlineData(PhantomBandRules.RageCalmSeconds)]
    [InlineData(45.0)]
    [InlineData(double.MaxValue)]   // never steered at all this session
    public void RageFiresOnceCalmAndNobodyIsCasting(double secondsSinceDodge)
        => Assert.Null(PhantomBandRules.RageHoldReason(enemyCasting: false, secondsSinceDodge));

    [Fact]
    public void ACastBarOutranksALongCalm()
        => Assert.NotNull(PhantomBandRules.RageHoldReason(enemyCasting: true, secondsSinceEngineSteered: 120));

    // Reads PhantomActionLayer.cs: Deadly Blow may only wait for a Rage that is allowed to fire.
    [Fact]
    public void RageIsGatedForCalmAndDeadlyBlowIsNotStarvedByIt()
    {
        var source = File.ReadAllText(LayerSourcePath());
        var berserker = Regex.Match(source, @"case PhantomJob\.Berserker:(.*?)case PhantomJob\.", RegexOptions.Singleline);
        Assert.True(berserker.Success, "Berserker case not found in PhantomActionLayer");

        var body = berserker.Groups[1].Value;
        Assert.Contains("RageHoldReason", body);
        Assert.Single(Regex.Matches(body, @"TryPush\([^;]*\b41592\b"));
        Assert.Matches(@"if \(rageHold is null\)\s*TryPush\([^;]*\b41592\b", body);
        Assert.Matches(@"rageSlotted:\s*IsOnDutyBar\(41592\)\s*&&\s*rageHold is null", body);
    }

    [Fact]
    public void CatalogMatchesTheGame()
    {
        Assert.Equal(PhantomJob.Berserker, PhantomActions.All.Single(a => a.ActionId == Rage).Job);
        Assert.Equal(PhantomJob.Berserker, PhantomActions.All.Single(a => a.ActionId == DeadlyBlow).Job);
        Assert.Equal(4236u, PhantomActions.StatusIds.PentupRage);
    }

    [Fact]
    public void DeadlyBlowIsOnlyPushedBehindTheHoldRule()
    {
        var source = File.ReadAllText(LayerSourcePath());
        var berserker = Regex.Match(source, @"case PhantomJob\.Berserker:(.*?)case PhantomJob\.", RegexOptions.Singleline);
        Assert.True(berserker.Success, "Berserker case not found in PhantomActionLayer");

        var body = berserker.Groups[1].Value;
        Assert.Contains("DeadlyBlowHoldReason", body);
        Assert.Contains("PentupRage", body);
        Assert.Single(Regex.Matches(body, @"TryPush\([^;]*\b41594\b"));
    }

    private static string LayerSourcePath()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Daedalus", "Rotation", "Phantom", "PhantomActionLayer.cs");
    }
}
