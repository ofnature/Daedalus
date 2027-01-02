using Daedalus.Config.DPS;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Helpers;

namespace Daedalus.Rotation.ProteusCore.Modules;

/// <summary>
/// Role upkeep: Aetheric Mimicry and the self buffs. The GCD dispatcher is not combat-gated, so these
/// also go out between pulls.
/// </summary>
public sealed class BuffModule : IProteusModule
{
    public int Priority => 20;
    public string Name => "Buff";

    public bool TryExecute(IProteusContext context, bool isMoving) => false;
    public void UpdateDebugState(IProteusContext context) { }

    public void CollectCandidates(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (context.HasDiamondback) return; // locked in the shell: nothing is castable
        if (context.HasWaningNocturne) return; // Moon Flute hangover: nothing is castable
        // Phantom Flurry and Chelonian Gate end on any other action.
        if (context.HasPhantomFlurry || context.HasChelonianGate) return;

        TryPushMimicry(context, scheduler, isMoving);

        // Self buffs only in combat or in a duty, except for the Solo role, which opts in to overworld casts.
        if (context.InCombat || PlayerSafetyHelper.IsInInstancedDuty()
            || context.Role == Daedalus.Config.DPS.BluRole.Solo)
        {
            TryPushMightyGuard(context, scheduler, isMoving);
            TryPushBasicInstinct(context, scheduler, isMoving);
            TryPushToadOil(context, scheduler, isMoving);
        }
        else
        {
            context.Debug.BuffState = "Not in combat";
        }
    }

    // A self buff's status lands about 0.2-0.5s after the cast ends, so the next GCD decision would
    // recast it. One dispatch per buff per window; an interrupted cast retries after the window.
    private readonly System.Collections.Generic.Dictionary<uint, System.DateTime> _selfBuffCastUtc = new();
    private const float SelfBuffRelatchSeconds = 5f;

    private bool SelfBuffRecentlyCast(uint actionId)
        => _selfBuffCastUtc.TryGetValue(actionId, out var at)
           && (System.DateTime.UtcNow - at).TotalSeconds < SelfBuffRelatchSeconds;

    private void MarkSelfBuffCast(uint actionId)
        => _selfBuffCastUtc[actionId] = System.DateTime.UtcNow;

    // A mimicry target that does not yield the buff within the grace window is blacklisted for a while.
    private ulong _mimicryTargetId;
    private System.DateTime _mimicryTargetSince;
    private readonly System.Collections.Generic.Dictionary<ulong, System.DateTime> _mimicryBlacklist = new();
    private const float MimicryGraceSeconds = 4f;
    private const float MimicryBlacklistSeconds = 60f;

    private void TryPushMimicry(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        // A manual request bypasses the auto toggle and the configured role. Casting on another role
        // overwrites the buff, which cannot be cancelled.
        var manualRole = BluMimicryCommand.GetPending();
        if (!context.Configuration.BlueMage.EnableMimicry && manualRole == null) return;

        // After a manual removal, hold the auto recast; manual requests still pass.
        if (manualRole == null && BluMimicryCommand.AutoSuppressed)
        {
            context.Debug.MimicryState = "Auto-mimicry paused (removed manually)";
            return;
        }

        // A loadout apply needs mimicry gone (the game refuses set changes while it is up).
        if (context.LoadoutService is { IsApplyPending: true })
        {
            context.Debug.MimicryState = "Holding (loadout apply in progress)";
            return;
        }

        // Without this the cast never lands and the grace window blacklists every ally in turn.
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.AethericMimicry.ActionId))
        {
            context.Debug.MimicryState = "Mimicry not slotted";
            return;
        }

        var desiredRole = manualRole ?? context.Role;
        var desiredStatus = ProteusStatusHelper.MimicryStatusFor(desiredRole);

        if (Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(context.Player, desiredStatus))
        {
            if (manualRole != null) BluMimicryCommand.Clear();
            context.Debug.MimicryState = $"{desiredRole} (active)";
            _mimicryTargetId = 0;
            if (_mimicryBlacklist.Count > 0) _mimicryBlacklist.Clear();
            context.Debug.MimicryBlacklist = "";
            return;
        }

        // Auto casts never happen in an instanced duty; the buff survives zoning, so it is taken
        // before queuing. A manual press may find a source in a mixed party.
        if (manualRole == null && PlayerSafetyHelper.IsInInstancedDuty())
        {
            context.Debug.MimicryState =
                $"MISSING {context.Role} — grab mimicry BEFORE queuing (locked in-duty)";
            return;
        }

        // 1.0s cast.
        if (isMoving) return;

        var now = System.DateTime.UtcNow;

        var expired = new System.Collections.Generic.List<ulong>();
        foreach (var (id, until) in _mimicryBlacklist)
            if (now >= until) expired.Add(id);
        foreach (var id in expired)
            _mimicryBlacklist.Remove(id);

        if (_mimicryTargetId != 0 && (now - _mimicryTargetSince).TotalSeconds > MimicryGraceSeconds)
        {
            _mimicryBlacklist[_mimicryTargetId] = now.AddSeconds(MimicryBlacklistSeconds);
            _mimicryTargetId = 0;
        }
        context.Debug.MimicryBlacklist = _mimicryBlacklist.Count == 0 ? "" : $"{_mimicryBlacklist.Count} blocked target(s)";

        var exclude = _mimicryBlacklist.Count > 0
            ? new System.Collections.Generic.HashSet<ulong>(_mimicryBlacklist.Keys)
            : null;
        var ally = MimicryScanHelper.FindArchetypeAlly(
            context.PartyHelper, context.PartyList, context.ObjectTable, context.Player, desiredRole, exclude);
        if (ally == null)
        {
            context.Debug.MimicryState = _mimicryBlacklist.Count > 0
                ? $"MISSING — no other {desiredRole} in range ({_mimicryBlacklist.Count} blocked)"
                : $"MISSING — no {desiredRole} in range";
            return;
        }

        if (ally.GameObjectId != _mimicryTargetId)
        {
            _mimicryTargetId = ally.GameObjectId;
            _mimicryTargetSince = now;
        }

        var capturedAlly = ally;
        var capturedRole = desiredRole;
        // Manual requests use the toggle-free behavior: the toggle is checked again at dispatch.
        var behavior = manualRole != null
            ? ProteusAbilities.AethericMimicryManual
            : ProteusAbilities.AethericMimicry;
        scheduler.PushGcd(behavior, ally.GameObjectId, priority: 4,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.AethericMimicry.Name;
                context.Debug.MimicryState = $"{capturedRole} (from {capturedAlly.Name?.TextValue ?? "ally"})";
            });
    }

    /// <summary>+100% damage while without a party; the game refuses the cast with party members.</summary>
    private void TryPushBasicInstinct(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.Configuration.BlueMage.EnableBasicInstinct) return;
        if (context.HasBasicInstinctBuff) return;
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.BasicInstinct.ActionId)) return;

        // The game refuses Basic Instinct outside duties, and Mighty Guard waits for it in the Solo role.
        if (!PlayerSafetyHelper.IsInInstancedDuty())
        {
            if (context.Role == Daedalus.Config.DPS.BluRole.Solo)
                context.Debug.BuffState = "Basic Instinct: duty only — overworld runs without it";
            return;
        }

        if (context.PartyList.Length > 0)
        {
            context.Debug.BuffState = "Basic Instinct/Toad Oil: held (party present)";
            return;
        }
        if (isMoving) return; // 2.0s cast
        if (SelfBuffRecentlyCast(Daedalus.Data.BLUActions.BasicInstinct.ActionId)) return; // status latency

        scheduler.PushGcd(ProteusAbilities.BasicInstinct, context.Player.GameObjectId, priority: 5,
            onDispatched: _ =>
            {
                MarkSelfBuffCast(Daedalus.Data.BLUActions.BasicInstinct.ActionId);
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.BasicInstinct.Name;
                context.Debug.BuffState = "Basic Instinct (solo +100%)";
            });
    }

    /// <summary>Toad Oil (+20% evasion, 180s) for the tank role and solo play, in combat or a duty only.</summary>
    private void TryPushToadOil(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.Configuration.BlueMage.EnableToadOil) return;
        if (!context.InCombat && !PlayerSafetyHelper.IsInInstancedDuty()) return;
        if (context.HasToadOil) return;
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.ToadOil.ActionId)) return;
        var solo = context.PartyList.Length == 0;
        if (context.Role != Daedalus.Config.DPS.BluRole.Tank
            && context.Role != Daedalus.Config.DPS.BluRole.Solo
            && !solo) return;
        if (isMoving) return; // 2.0s cast
        if (SelfBuffRecentlyCast(Daedalus.Data.BLUActions.ToadOil.ActionId)) return; // status latency

        scheduler.PushGcd(ProteusAbilities.ToadOil, context.Player.GameObjectId, priority: 6,
            onDispatched: _ =>
            {
                MarkSelfBuffCast(Daedalus.Data.BLUActions.ToadOil.ActionId);
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.ToadOil.Name;
                context.Debug.BuffState = "Toad Oil (evasion)";
            });
    }

    private void TryPushMightyGuard(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.Configuration.BlueMage.EnableMightyGuard) return;
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.MightyGuard.ActionId))
        {
            if (context.Role == BluRole.Tank)
                context.Debug.BuffState = "Mighty Guard not slotted";
            return;
        }
        // Mighty Guard is a toggle (-40% damage dealt): on for Tank, on for Solo once Basic Instinct
        // is up, off otherwise.
        var wantStance = context.Role == BluRole.Tank
                         || (context.Role == BluRole.Solo && context.HasBasicInstinctBuff);
        if (context.HasMightyGuard == wantStance) return;
        if (isMoving) return; // 2.0s cast
        if (SelfBuffRecentlyCast(Daedalus.Data.BLUActions.MightyGuard.ActionId)) return; // status latency

        scheduler.PushGcd(ProteusAbilities.MightyGuard, context.Player.GameObjectId, priority: 3,
            onDispatched: _ =>
            {
                MarkSelfBuffCast(Daedalus.Data.BLUActions.MightyGuard.ActionId);
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.MightyGuard.Name;
                context.Debug.BuffState = wantStance ? "Enabling Mighty Guard" : "Dropping Mighty Guard (role change)";
            });
    }
}
