using Daedalus.Rotation.Common.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.Common;

public class MeleeRangeKeepingTests
{
    // On a Crucible board the Crucible setting decides, even for a limited job.
    [Fact]
    public void OnACrucibleBoardTheBeastmasterWalksIn()
        => Assert.True(MeleeRangeKeeping.Allowed(
            autoMovement: true, maintainMaxMelee: false, limitedJob: true, soloPositionLock: true, solo: true,
            onCrucibleBoard: true, crucibleKeepInMelee: true));

    [Fact]
    public void TheCrucibleSettingCanBeTurnedOff()
        => Assert.False(MeleeRangeKeeping.Allowed(true, false, true, false, true, onCrucibleBoard: true, crucibleKeepInMelee: false));

    [Fact]
    public void NoMovementWithAutoMovementOff()
        => Assert.False(MeleeRangeKeeping.Allowed(false, true, true, false, true, onCrucibleBoard: true, crucibleKeepInMelee: true));

    // Off the board a limited job inherits no range-keeping.
    [Fact]
    public void OffTheBoardALimitedJobDoesNotKeepRange()
        => Assert.False(MeleeRangeKeeping.Allowed(true, true, limitedJob: true, false, false, onCrucibleBoard: false, crucibleKeepInMelee: true));

    [Fact]
    public void ARegularJobFollowsMaintainMaxMelee()
    {
        Assert.True(MeleeRangeKeeping.Allowed(true, maintainMaxMelee: true, false, false, false, false, true));
        Assert.False(MeleeRangeKeeping.Allowed(true, maintainMaxMelee: false, false, false, false, false, true));
    }

    [Fact]
    public void SoloPositionLockStillAppliesOffTheBoard()
        => Assert.False(MeleeRangeKeeping.Allowed(true, true, false, soloPositionLock: true, solo: true, false, true));
}
