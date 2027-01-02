namespace Daedalus.Services.Pull;

/// <summary>Live state for the boss-pull decision, gathered by <see cref="BossPullService"/>.</summary>
public readonly record struct BossPullSituation(
    bool Enabled,
    ulong PullTargetId,
    bool PullTargetFound,
    bool SelfInCombat,
    bool Mounted,
    ulong CurrentTargetId,
    bool CurrentTargetIsLiveEnemy,
    double SecondsSinceLastSet);

/// <summary>
/// Pulls the boss named by <c>Minerva.Hints.PullTarget</c>: a fight not yet started with no other player in the party,
/// only Trust or Duty Support NPCs who wait for you to open.
/// </summary>
public static class BossPullPolicy
{
    /// <summary>Between target sets, so a target the game refuses is not re-set every frame.</summary>
    public const double RetargetSeconds = 1.0;

    /// <summary>Out of combat, not mounted, and not already on the boss or on another live enemy.</summary>
    public static bool ShouldTarget(in BossPullSituation s)
        => s.Enabled
            && s.PullTargetId != 0
            && s.PullTargetFound
            && !s.SelfInCombat
            && !s.Mounted
            && s.CurrentTargetId != s.PullTargetId
            && !s.CurrentTargetIsLiveEnemy
            && s.SecondsSinceLastSet >= RetargetSeconds;

    /// <summary>Lets the rotation open out of combat on its hard target when that target is the boss to pull.</summary>
    public static bool Opens(bool enabled, ulong pullTargetId, ulong hardTargetId)
        => enabled && pullTargetId != 0 && hardTargetId == pullTargetId;
}
