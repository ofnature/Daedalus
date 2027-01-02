namespace Daedalus.Config;

/// <summary>
/// Which navmesh plugin carries out Daedalus's own movement; should match Minerva's choice. Ariadne is a vnavmesh
/// fork and both take over movement input: with both loaded and two plugins each driving a different one, a walk
/// reports itself running while the character stands still.
/// </summary>
public enum NavmeshPlugin
{
    /// <summary>Ariadne when it is loaded, otherwise vnavmesh (Minerva's order).</summary>
    Auto = 0,

    /// <summary>Ariadne only (<c>Ariadne.*</c> IPC).</summary>
    Ariadne = 1,

    /// <summary>vnavmesh only (<c>vnavmesh.*</c> IPC).</summary>
    Vnavmesh = 2,
}

public static class NavmeshPluginChoice
{
    public const string AriadneName = "Ariadne";
    public const string VnavmeshName = "vnavmesh";

    /// <summary>
    /// A named plugin is used even when it is not loaded: movement then reports unavailable instead of going
    /// through the other one.
    /// </summary>
    public static string Resolve(NavmeshPlugin choice, bool ariadneLoaded) => choice switch
    {
        NavmeshPlugin.Ariadne => AriadneName,
        NavmeshPlugin.Vnavmesh => VnavmeshName,
        _ => ariadneLoaded ? AriadneName : VnavmeshName,
    };
}
