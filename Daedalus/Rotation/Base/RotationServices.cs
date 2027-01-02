using Dalamud.Plugin.Services;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Rotation.Base;

/// <summary>
/// Static service references set by Plugin on init, available to all rotations without DI.
/// </summary>
public static class RotationServices
{
    public static ICondition? Condition { get; set; }

    public static IVNavService? VNav { get; set; }

    public static IMovementArbiter? MovementArbiter { get; set; }

    public static IBossModSafetyService? BossModSafety { get; set; }

    /// <summary>Sampled every frame by Plugin.</summary>
    public static Daedalus.Services.Combat.ITimeToKillService? TimeToKill { get; set; }

    /// <summary>Duty-action layers, each inert outside its content.</summary>
    public static Daedalus.Rotation.Phantom.PhantomActionLayer? PhantomLayer { get; set; }

    public static Daedalus.Rotation.Phantom.VariantActionLayer? VariantLayer { get; set; }

    public static Daedalus.Rotation.Phantom.BozjaActionLayer? BozjaLayer { get; set; }

    /// <summary>A second BozjaActionLayer over the Eureka Logos list.</summary>
    public static Daedalus.Rotation.Phantom.BozjaActionLayer? LogosLayer { get; set; }

    /// <summary>Quest battles where you play another character; takes the frame from the job's modules.</summary>
    public static Daedalus.Rotation.Roleplay.RoleplayActionLayer? RoleplayLayer { get; set; }

    /// <summary>Deep-dungeon pomander transformations; takes the frame from the job's modules.</summary>
    public static Daedalus.Rotation.Transform.TransformActionLayer? TransformLayer { get; set; }

    /// <summary>While true the job's own movement stands down.</summary>
    public static bool RoleplayActive => RoleplayLayer?.Active == true;

    /// <summary>Broadcasts the anticipated melee positional on RSR's IPC events for plugins that follow RSR.</summary>
    public static Daedalus.Ipc.RsrCompatIpc? RsrCompat { get; set; }

    /// <summary>Null in tests.</summary>
    public static Daedalus.Services.Debug.DebugLogService? DebugLog { get; set; }

    /// <summary>A short hold another plugin can put on every action we would submit. Idle unless held.</summary>
    public static Daedalus.Services.ExternalActionHold ActionHold { get; } = new();
}
