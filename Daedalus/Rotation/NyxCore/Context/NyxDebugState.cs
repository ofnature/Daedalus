using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.NyxCore.Context;

public sealed class NyxDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string MitigationState { get; set; } = "";
    public string BuffState { get; set; } = "";
    public string EnmityState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    /// <summary>Non-empty when the whole rotation is paused this frame, with the reason.</summary>
    public string PauseReason { get; set; } = "";

    public int ComboStep { get; set; }
    public string LastComboAction { get; set; } = "";
    public float ComboTimeRemaining { get; set; }

    public int BloodGauge { get; set; }
    public int CurrentMp { get; set; }
    public int MaxMp { get; set; }

    public bool HasDarkside { get; set; }
    public float DarksideRemaining { get; set; }

    public bool HasDarkArts { get; set; }

    public bool HasGrit { get; set; }

    public bool HasBloodWeapon { get; set; }
    public float BloodWeaponRemaining { get; set; }
    public bool HasDelirium { get; set; }
    public int DeliriumStacks { get; set; }
    public bool HasScornfulEdge { get; set; }
    public bool HasLivingShadow { get; set; }

    public bool HasActiveMitigation { get; set; }
    public string ActiveMitigations { get; set; } = "";
    public bool HasLivingDead { get; set; }
    public bool HasWalkingDead { get; set; }
    public bool HasTheBlackestNight { get; set; }
    public bool HasShadowWall { get; set; }
    public bool HasDarkMind { get; set; }
    public bool HasOblation { get; set; }

    public bool HasSaltedEarth { get; set; }

    /// <summary>Why Salted Earth did or did not fire this frame.</summary>
    public string SaltedEarthState { get; set; } = "";

    public bool IsMainTank { get; set; }
    public string CurrentTarget { get; set; } = "";

    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }
}
