using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using System.Numerics;
using Daedalus.Data;
using Daedalus.Rotation.CirceCore.Context;
using Daedalus.Services;

namespace Daedalus.Rotation.CirceCore.Helpers;

/// <summary>Solo burst order for Red Mage: Manafication, then Embolden, then the melee combo.</summary>
public static class RdmSoloBurstHelper
{
    public static bool IsSoloBurstMode(IBurstWindowService? burstWindowService) =>
        burstWindowService?.UseSoloBurstFallback == true;

    public static bool IsBurstPackViable(ICirceContext context, IBattleChara? target, IPlayerCharacter player)
    {
        if (target is not IBattleNpc battleNpc)
            return false;

        var cfg = context.Configuration.RedMage;
        if (battleNpc.MaxHp > 0)
        {
            var hpPercent = (float)battleNpc.CurrentHp / battleNpc.MaxHp;
            if (hpPercent < cfg.SoloBurstMinTargetHpPercent)
                return false;
        }

        var enemyCount = context.TargetingService.CountEnemiesInRangeOfTarget(5f, battleNpc, player);
        if (enemyCount >= cfg.SoloBurstMinEnemies)
            return true;

        // Lone target: burst if it outlives the window. EstimateTimeToDeath returns MaxValue when the target is not dying yet.
        if (cfg.SoloBurstMinSingleTargetTtkSeconds <= 0f)
            return false;

        var ttk = context.DamageTrendService?.EstimateTimeToDeath(battleNpc.EntityId, battleNpc.CurrentHp)
                  ?? float.MaxValue;
        return ttk >= cfg.SoloBurstMinSingleTargetTtkSeconds;
    }

    private static bool IsManaficationChainCandidate(ICirceContext context) =>
        context.Configuration.RedMage.EnableManafication
        && context.Player.Level >= RDMActions.Manafication.MinLevel;

    private static bool IsEmboldenChainCandidate(ICirceContext context) =>
        context.Configuration.RedMage.EnableEmbolden
        && context.Player.Level >= RDMActions.Embolden.MinLevel;

    /// <summary>Ready now or within the window. False when disabled or under-leveled, so nothing waits on it.</summary>
    public static bool IsManaficationImminent(ICirceContext context, float windowSeconds)
    {
        if (!IsManaficationChainCandidate(context))
            return false;
        if (context.ManaficationReady)
            return true;

        var cd = context.ActionService.GetCooldownRemaining(RDMActions.Manafication.ActionId);
        return cd > 0f && cd <= windowSeconds;
    }

    /// <summary>Ready now or within the window. False when disabled or under-leveled.</summary>
    public static bool IsEmboldenImminent(ICirceContext context, float windowSeconds)
    {
        if (!IsEmboldenChainCandidate(context))
            return false;
        if (context.EmboldenReady)
            return true;

        var cd = context.ActionService.GetCooldownRemaining(RDMActions.Embolden.ActionId);
        return cd > 0f && cd <= windowSeconds;
    }

    public static bool AreBurstCooldownsPaired(ICirceContext context, float windowSeconds) =>
        (context.EmboldenReady || context.ManaficationReady)
        && IsEmboldenImminent(context, windowSeconds)
        && IsManaficationImminent(context, windowSeconds);

    /// <summary>Filler oGCDs leave the weave slot to a pending Embolden: hardcast stretches have about one weave slot per Dualcast.</summary>
    public static bool ShouldHoldFillerOgcdsForEmbolden(ICirceContext context, IBurstWindowService? burstWindowService)
    {
        if (!IsSoloBurstMode(burstWindowService))
            return false;

        return context.HasManafication
               && !context.HasEmbolden
               && context.EmboldenReady;
    }

    public static bool ShouldHoldEmboldenForManafication(ICirceContext context, float windowSeconds)
    {
        if (context.HasManafication)
            return false;

        return IsManaficationImminent(context, windowSeconds);
    }

    public static bool IsSoloBurstManaReadyForPairStart(ICirceContext context)
    {
        var cfg = context.Configuration.RedMage;
        if (context.LowerMana >= cfg.SoloBurstIdealMinMana)
            return true;

        return context.LowerMana >= cfg.MeleeComboMinMana
               && context.EmboldenReady
               && context.ManaficationReady;
    }

    /// <summary>Holds Riposte and Moulinet only for burst buffs about to fire; holding through a live buff pushes the combo out of it.</summary>
    public static bool ShouldHoldMeleeForSoloBurstChain(ICirceContext context, IBurstWindowService? burstWindowService)
    {
        if (!IsSoloBurstMode(burstWindowService))
            return false;

        var window = context.Configuration.RedMage.SoloBurstPairCooldownSeconds;
        var manaficationPending = !context.HasManafication && IsManaficationImminent(context, window);
        var emboldenPending = !context.HasEmbolden && IsEmboldenImminent(context, window);

        if (context.HasManafication || context.HasEmbolden)
            return manaficationPending || emboldenPending;

        return manaficationPending && emboldenPending;
    }

    public static bool IsOutsideMeleeEntryRange(IPlayerCharacter player, IBattleChara? target)
    {
        if (target == null)
            return false;

        var centerDistance = Vector3.Distance(player.Position, target.Position);
        var edgeDistance = centerDistance - player.HitboxRadius - target.HitboxRadius;
        return edgeDistance > 3f;
    }

    public static bool ShouldGapCloseForMeleeEntry(
        ICirceContext context,
        IBurstWindowService? burstWindowService,
        IBattleChara? target)
    {
        if (!IsSoloBurstMode(burstWindowService))
            return false;

        if (ShouldHoldMeleeForSoloBurstChain(context, burstWindowService))
            return false;

        // Manafication gives the enchanted melee GCDs 25y range, so no dash is needed.
        if (context.HasManafication)
            return false;

        if (!context.CanStartMeleeCombo || context.IsInMeleeCombo || context.IsInMoulinetCombo)
            return false;

        if (context.CorpsACorpsCharges <= 0)
            return false;

        var hpPercent = context.Player.MaxHp > 0
            ? (float)context.Player.CurrentHp / context.Player.MaxHp
            : 1f;
        if (hpPercent < context.Configuration.RedMage.MeleeDashMinHpPercent)
            return false;

        return IsOutsideMeleeEntryRange(context.Player, target);
    }
}
