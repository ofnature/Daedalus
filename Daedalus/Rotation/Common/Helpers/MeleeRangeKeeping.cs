namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Whether max-melee range keeping (walking in when the target is out of reach) may run. On a Crucible
/// board the Beastmaster's "keep in melee range" setting replaces the general switches and the limited-job
/// rule, since nothing else brings it into reach there.
/// </summary>
public static class MeleeRangeKeeping
{
    public static bool Allowed(
        bool autoMovement, bool maintainMaxMelee, bool limitedJob, bool soloPositionLock, bool solo,
        bool onCrucibleBoard, bool crucibleKeepInMelee)
    {
        if (!autoMovement)
            return false;

        if (onCrucibleBoard && crucibleKeepInMelee)
            return true;

        return maintainMaxMelee && !limitedJob && !(soloPositionLock && solo);
    }
}
