using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Services.Healing;

namespace Daedalus.Rotation.Common.Helpers;

public static class CoHealerAwarenessHelper
{
    /// <summary>True when a co-healer's pending heal covers at least coverageThreshold (a fraction) of the target's missing HP.</summary>
    public static bool CoHealerWillCover(
        bool enabled,
        ICoHealerDetectionService? service,
        IBattleChara target,
        float coverageThreshold)
    {
        if (!enabled) return false;
        if (service is null || !service.HasCoHealer) return false;
        if (target is null) return false;

        var pending = service.CoHealerPendingHeals;
        if (!pending.TryGetValue(target.EntityId, out var pendingHeal) || pendingHeal <= 0)
            return false;

        var missingHp = target.MaxHp - target.CurrentHp;
        if (missingHp <= 0) return true;

        var coverage = (float)pendingHeal / missingHp;
        return coverage >= coverageThreshold;
    }

    /// <summary>Whether non-critical GCD heals are left to the main healer. The main healer never defers, so two healers cannot wait on each other.</summary>
    public static bool ShouldDeferGcdHeals(HealerRoleAssignment role, bool restrictEnabled, bool hasCoHealer)
    {
        if (role == HealerRoleAssignment.Main)
            return false;

        return restrictEnabled && hasCoHealer;
    }
}
