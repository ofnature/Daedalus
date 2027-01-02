using System.Collections.Generic;

namespace Daedalus.Services.Healing;

/// <summary>Tracks another healer in the party and its healing, to avoid double-healing.</summary>
public interface ICoHealerDetectionService
{
    bool HasCoHealer { get; }

    uint? CoHealerEntityId { get; }

    /// <summary>ClassJob row id (28 SCH, 33 AST, 40 SGE).</summary>
    uint CoHealerJobId { get; }

    /// <summary>Healed within the configured active window.</summary>
    bool IsCoHealerActive { get; }

    /// <summary>Rolling average.</summary>
    float CoHealerHps { get; }

    /// <summary>Target entity id to estimated incoming heal amount.</summary>
    IReadOnlyDictionary<uint, int> CoHealerPendingHeals { get; }

    /// <summary>float.MaxValue when no heal has been seen.</summary>
    float SecondsSinceLastHeal { get; }

    /// <summary>Call once per frame.</summary>
    void Update(uint localPlayerEntityId);

    /// <summary>Call on zone change.</summary>
    void Clear();
}
