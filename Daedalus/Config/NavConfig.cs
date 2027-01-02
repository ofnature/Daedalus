using System;

namespace Daedalus.Config;

/// <summary>Global navigation tuning shown in the Nav Control window, shared by all jobs.</summary>
public sealed class NavConfig
{
    private float _vNavFlex = 0.5f;

    /// <summary>
    /// Dead band (yalms) around the max-melee stand distance. vNav is only called when the distance to the
    /// target leaves <c>[standDistance - VNavFlex, standDistance + VNavFlex]</c>, which stops move-in/move-out twitching.
    /// </summary>
    public float VNavFlex
    {
        get => _vNavFlex;
        set => _vNavFlex = Math.Clamp(value, 0.0f, 2.0f);
    }

    /// <summary>
    /// Boundary-camping positional movement (the vNav flank/rear hop arcs and the BMR DesiredPositional=Any
    /// handoff). Experimental, off by default.
    /// </summary>
    public bool EnableBoundaryCamping { get; set; } = false;

    private float _positionalBoundaryBiasDegrees = 10f;

    /// <summary>
    /// Degrees inside the positional arc from the 135° flank/rear boundary where melee stands, so a flank/rear
    /// swap is a short chord hop. 10° absorbs server/client facing desync. 0 = stand at arc centres.
    /// </summary>
    public float PositionalBoundaryBiasDegrees
    {
        get => _positionalBoundaryBiasDegrees;
        set => _positionalBoundaryBiasDegrees = Math.Clamp(value, 0f, 30f);
    }

    /// <summary>
    /// While the boss engine is dodging or danger zones are live or imminent, stop Daedalus's own vNav pathing
    /// until the danger clears plus a short cooldown. Both engines steer by input injection, so without this they
    /// fight. Fail-open when the engine is not loaded. Routed through <see cref="Config.BossHandling"/>, so under
    /// Minerva it yields to Minerva despite the name.
    /// </summary>
    public bool YieldToBmrMovement { get; set; } = true;

    /// <summary>
    /// Which navmesh plugin carries out Daedalus's own movement. Auto prefers Ariadne, as Minerva does, so both
    /// drive the same plugin.
    /// </summary>
    public NavmeshPlugin NavmeshPlugin { get; set; } = NavmeshPlugin.Auto;

    /// <summary>
    /// Hold the boss engine's movement while the player casts and no danger lands before the cast ends, so a toon
    /// inside spell range finishes its casts instead of losing each one to a step. Released at once when danger
    /// approaches. Under BossMod Reborn this pauses its AI movement; under Minerva it calls <c>Minerva.RequestHold</c>.
    /// </summary>
    public bool HoldBmrMovementWhileCasting { get; set; } = true;

    /// <summary>No max-melee positioning while solo (solo duty or no party members).</summary>
    public bool SoloPositionLock { get; set; } = false;

    /// <summary>
    /// Click the object a boss module says the fight needs clicked, once in range (Aulus mal Asina's Empty Vessel,
    /// Aurum Vale's fruit, Naadam's ovoo). Read from <c>Minerva.Hints.InteractTarget</c>, so Minerva only.
    /// </summary>
    public bool InteractForMechanics { get; set; } = true;

    /// <summary>
    /// Sprint when Minerva says the way out of a mechanic is longer than walking covers before it lands
    /// (<c>Minerva.Hints.WantSprint</c>). Minerva only.
    /// </summary>
    public bool SprintForDodges { get; set; } = true;

    /// <summary>
    /// With only Trust or Duty Support NPCs in the party, target the boss Minerva names
    /// (<c>Minerva.Hints.PullTarget</c>) and open on it from where the toon stands. Minerva only.
    /// </summary>
    public bool PullWhenNobodyElseWill { get; set; } = true;

    /// <summary>
    /// Play the kit of the character a quest battle puts you in, as Minerva's boss module decides
    /// (<c>Minerva.Hints.RoleplayActions</c>), with the job rotation stood down. Minerva only.
    /// </summary>
    public bool PlayRoleplayKits { get; set; } = true;

    /// <summary>Draw the max-melee debug rings (enemy hitbox, combined, max-melee plus grace band) around the target.</summary>
    public bool MaxMeleeDebugRings { get; set; } = false;

    /// <summary>Tank: ranged-pull adds to the camp. Only the toggle is stored; no behaviour reads it yet.</summary>
    public bool AddPull { get; set; } = false;

    /// <summary>Tank: boss-anchor or add-puller mode. Only the toggle is stored; no behaviour reads it yet.</summary>
    public bool TankMode { get; set; } = false;

    private float _bmrRangedStandDistance = 15f;

    /// <summary>
    /// When BMR is loaded, feed its AI a role-based stand distance and the next GCD's positional, and put it in
    /// movement-only mode so it positions while Daedalus runs the rotation. The user still enables BMR AI
    /// (<c>/bmrai</c>). For group content, where AutoDuty is not managing BMR.
    /// </summary>
    public bool AutoManageBmrAi { get; set; } = false;

    /// <summary>
    /// Yalms backline jobs stand from the target under auto-managed BMR AI; 15 is inside the 25y cast range and
    /// out of most melee AoE.
    /// </summary>
    public float BmrRangedStandDistance
    {
        get => _bmrRangedStandDistance;
        set => _bmrRangedStandDistance = Math.Clamp(value, 8f, 24f);
    }

    private float _bmrRangedMinDistance = 1f;

    /// <summary>
    /// Yalms backline jobs keep off the target's hitbox under auto-managed BMR AI. Without a floor BMR's band starts
    /// at the hitbox, and a caster pushed under the boss micro-adjusts there instead of casting.
    /// </summary>
    public float BmrRangedMinDistance
    {
        get => _bmrRangedMinDistance;
        set => _bmrRangedMinDistance = Math.Clamp(value, 0f, 3f);
    }
}
