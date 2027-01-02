namespace Daedalus.Config;

public enum RaiseExecutionMode
{
    /// <summary>Raise ahead of most other actions.</summary>
    RaiseFirst,

    /// <summary>Raise in weave windows without interrupting critical healing.</summary>
    Balanced,

    /// <summary>Raise only while party HP is stable.</summary>
    HealFirst
}

public sealed class ResurrectionConfig
{
    public bool EnableRaise { get; set; } = true;

    public RaiseExecutionMode RaiseMode { get; set; } = RaiseExecutionMode.Balanced;

    /// <summary>Hardcast Raise when Swiftcast is on cooldown (8 s cast).</summary>
    public bool AllowHardcastRaise { get; set; } = false;

    /// <summary>MP fraction, 0 to 1. Raise costs 2400 MP.</summary>
    public float RaiseMpThreshold { get; set; } = 0.25f;

    /// <summary>In instanced alliance duties, also raise players outside your own party; own party comes first.</summary>
    public bool RaiseAllianceMembers { get; set; } = true;
}
