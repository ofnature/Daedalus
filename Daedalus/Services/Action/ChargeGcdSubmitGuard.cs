using System;

namespace Daedalus.Services.Action;

/// <summary>
/// A charge-based GCD cannot fire twice within one GCD, so a second submit that soon is a duplicate UseAction
/// from a dedupe latch flapping in the queue window.
/// </summary>
internal static class ChargeGcdSubmitGuard
{
    public static bool ShouldBlock(DateTime lastSubmitUtc, float gcdDurationSeconds, DateTime nowUtc)
    {
        if (lastSubmitUtc == DateTime.MinValue)
            return false;

        var floor = Math.Max(gcdDurationSeconds, 2.0f);
        return (nowUtc - lastSubmitUtc).TotalSeconds < floor;
    }
}
