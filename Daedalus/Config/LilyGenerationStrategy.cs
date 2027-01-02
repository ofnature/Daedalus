namespace Daedalus.Config;

/// <summary>When WHM prefers lily heals (Solace/Rapture) over MP heals, to feed Afflatus Misery.</summary>
public enum LilyGenerationStrategy
{
    /// <summary>Always prefer lily heals when lilies are available.</summary>
    Aggressive,

    /// <summary>Prefer lily heals while Blood Lilies are below 3, then MP heals to avoid overcapping.</summary>
    Balanced,

    /// <summary>Prefer lily heals only when target HP is below the threshold.</summary>
    Conservative,

    /// <summary>No lily preference; normal tier priority.</summary>
    Disabled
}
