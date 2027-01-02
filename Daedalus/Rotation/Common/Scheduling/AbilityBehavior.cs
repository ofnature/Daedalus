using System;
using Dalamud.Plugin.Services;
using Daedalus.Models.Action;

namespace Daedalus.Rotation.Common.Scheduling;

/// <summary>Declarative metadata the scheduler reads to decide whether an ability can fire.</summary>
public sealed record AbilityBehavior
{
    public required ActionDefinition Action { get; init; }

    /// <summary>Per-ability config gate; null means always allowed.</summary>
    public Func<Configuration, bool>? Toggle { get; init; }

    /// <summary>Status id the player must have for this ability to fire.</summary>
    public uint? ProcBuff { get; init; }

    /// <summary>Gauge predicate for combo-step gating. Prefer it over <see cref="AdjustedActionProbe"/> when a gauge field exists.</summary>
    public Func<IJobGauges, bool>? ComboStep { get; init; }

    /// <summary>Base id whose <c>GetAdjustedActionId</c> must resolve to <see cref="Action"/>'s id for the step to be valid.</summary>
    public uint? AdjustedActionProbe { get; init; }

    /// <summary>Base id to dispatch through the raw execute path when <c>UseAction</c> rejects the replacement id.</summary>
    public uint? ReplacementBaseId { get; init; }

    /// <summary>Upgrades; the scheduler picks the highest entry whose level is at or below the player's.</summary>
    public (byte Level, ActionDefinition Replacement)[]? LevelReplacements { get; init; }

    /// <summary>Action id to read charges from when it differs from <see cref="Action"/> (MCH Gauss Round to Double Check at 92).</summary>
    public uint? ChargeSource { get; init; }

    /// <summary>Block a cast-time GCD when <c>MechanicCastGate.ShouldBlock</c> predicts a raidwide or buster before it completes. Instants are never blocked.</summary>
    public bool MechanicGate { get; init; }

    public ChargeHoldPolicy? ChargeHold { get; init; }

    /// <summary>
    /// Refuse to dispatch while this action was also the previous GCD. For full-gauge spenders whose
    /// gauge read stays stale for a server tick and would re-push a duplicate the game drops.
    /// Do not set it on actions that can validly fire back to back (Inner Release Fell Cleave, SMN Rites).
    /// </summary>
    public bool BlockImmediateRepeat { get; init; }
}
