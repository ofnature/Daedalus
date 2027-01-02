using Daedalus.Services.Rescue;
using Xunit;

namespace Daedalus.Tests.Services.Rescue;

/// <summary>
/// Every machine derives the same ranks from the same roster, and the next rank covers a failure one
/// backoff step later.
/// </summary>
public sealed class RescueElectionTests
{
    private static readonly string[] Healers = ["Beta@World", "Alpha@World"];

    [Fact]
    public void Rank_IsOrdinalSorted_IdenticalOnEveryMachine()
    {
        Assert.Equal(0, RescueElection.Rank(Healers, "Alpha@World"));
        Assert.Equal(1, RescueElection.Rank(Healers, "Beta@World"));
        Assert.Equal(1, RescueElection.Rank(["Alpha@World", "Beta@World"], "Beta@World"));
    }

    [Fact]
    public void NonHealer_HasNoRank_AndNeverFires()
    {
        Assert.Equal(-1, RescueElection.Rank(Healers, "Tanky@World"));
        Assert.False(RescueElection.MayFire(-1, requestAgeSeconds: 10f, claimSeen: false));
    }

    [Fact]
    public void RankZero_FiresImmediately_RankOneWaitsOneStep()
    {
        Assert.True(RescueElection.MayFire(0, requestAgeSeconds: 0f, claimSeen: false));

        Assert.False(RescueElection.MayFire(1, RescueElection.BackoffStepSeconds - 0.05f, claimSeen: false));
        Assert.True(RescueElection.MayFire(1, RescueElection.BackoffStepSeconds, claimSeen: false));
    }

    [Fact]
    public void ClaimSeen_SuppressesEveryRank()
    {
        Assert.False(RescueElection.MayFire(0, requestAgeSeconds: 5f, claimSeen: true));
        Assert.False(RescueElection.MayFire(1, requestAgeSeconds: 5f, claimSeen: true));
    }

    [Fact]
    public void DuplicateSenderIds_FoldBeforeRanking()
    {
        // A healer can register twice around a zone-in heartbeat.
        Assert.Equal(1, RescueElection.Rank(["Alpha@World", "Alpha@World", "Beta@World"], "Beta@World"));
    }

    [Fact]
    public void BackoffStep_CoversTheSignalToPullBudget()
    {
        // Rank 0's pull takes about 150 to 400 ms end to end, so rank 1 waits for its claim.
        Assert.True(RescueElection.BackoffStepSeconds >= 0.3f);
        Assert.Equal(0f, RescueElection.BackoffSeconds(0));
        Assert.Equal(RescueElection.BackoffStepSeconds * 2, RescueElection.BackoffSeconds(2), 3);
    }
}
