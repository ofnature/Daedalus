using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.ThanatosCore.Context;

public sealed class ThanatosDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";

    // Split buff-decision reasons so Arcane Circle and Enshroud don't clobber a shared row.
    public string ArcaneCircleState { get; set; } = "";
    public string EnshroudDecision { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public int Soul { get; set; }
    public int Shroud { get; set; }
    public int LemureShroud { get; set; }
    public int VoidShroud { get; set; }
    public float EnshroudTimer { get; set; }

    public bool IsEnshrouded { get; set; }
    public bool HasSoulReaver { get; set; }
    public int SoulReaverStacks { get; set; }
    public bool HasExecutioner { get; set; }
    public int ExecutionerStacks { get; set; }

    public bool HasEnhancedGibbet { get; set; }
    public bool HasEnhancedGallows { get; set; }
    public bool HasEnhancedVoidReaping { get; set; }
    public bool HasEnhancedCrossReaping { get; set; }

    public bool HasPerfectioParata { get; set; }
    public bool HasOblatio { get; set; }
    public bool HasSoulsow { get; set; }

    public bool HasArcaneCircle { get; set; }
    public int ImmortalSacrificeStacks { get; set; }
    public bool HasBloodsownCircle { get; set; }

    public bool HasDeathsDesign { get; set; }
    public float DeathsDesignRemaining { get; set; }

    public bool IsAtRear { get; set; }
    public bool IsAtFlank { get; set; }
    public bool HasTrueNorth { get; set; }
    public bool TargetHasPositionalImmunity { get; set; }

    public string CurrentTarget { get; set; } = "";
    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }

    public int ComboStep { get; set; }

    public string GetEnshroudState()
    {
        if (!IsEnshrouded)
            return "Not Enshrouded";

        return $"Enshroud: L{LemureShroud}/V{VoidShroud} ({EnshroudTimer:F1}s)";
    }

    public string GetGaugeState()
    {
        return $"Soul: {Soul}/100 | Shroud: {Shroud}/100";
    }
}
