using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.CirceCore.Context;

public sealed class CirceDebugState : IEnemyPackDebug
{
    public string PlanningState { get; set; } = "";
    public string PlannedAction { get; set; } = "";

    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";

    public int BlackMana { get; set; }
    public int WhiteMana { get; set; }
    public int ManaImbalance { get; set; }
    public int ManaStacks { get; set; }
    public bool CanStartMeleeCombo { get; set; }

    public bool HasDualcast { get; set; }
    public float DualcastRemaining { get; set; }

    public bool HasVerfire { get; set; }
    public float VerfireRemaining { get; set; }
    public bool HasVerstone { get; set; }
    public float VerstoneRemaining { get; set; }

    public bool IsInMeleeCombo { get; set; }
    public string MeleeComboStep { get; set; } = "None";
    public bool IsFinisherReady { get; set; }
    public bool IsScorchReady { get; set; }
    public bool IsResolutionReady { get; set; }

    public bool HasEmbolden { get; set; }
    public float EmboldenRemaining { get; set; }
    public bool HasManafication { get; set; }
    public float ManaficationRemaining { get; set; }
    public bool HasAcceleration { get; set; }
    public float AccelerationRemaining { get; set; }
    public bool HasSwiftcast { get; set; }

    public bool HasThornedFlourish { get; set; }
    public bool HasGrandImpactReady { get; set; }
    public bool HasPrefulgenceReady { get; set; }

    public bool FlecheReady { get; set; }
    public bool ContreSixteReady { get; set; }
    public bool EmboldenReady { get; set; }
    public bool ManaficationReady { get; set; }
    public int CorpsACorpsCharges { get; set; }
    public int EngagementCharges { get; set; }
    public int AccelerationCharges { get; set; }

    public int CurrentMp { get; set; }
    public int MaxMp { get; set; }

    public string CurrentTarget { get; set; } = "None";
    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }

    public string Phase { get; set; } = "Waiting";
}
