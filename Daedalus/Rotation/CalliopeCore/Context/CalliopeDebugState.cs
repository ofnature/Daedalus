using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.CalliopeCore.Context;

public sealed class CalliopeDebugState : IEnemyPackDebug
{
    #region Module States

    public string PlanningState { get; set; } = string.Empty;

    public string PlannedAction { get; set; } = string.Empty;

    public string BuffState { get; set; } = string.Empty;

    public string DamageState { get; set; } = string.Empty;

    #endregion

    #region Gauge State

    public int SoulVoice { get; set; }

    /// <summary>Seconds.</summary>
    public float SongTimer { get; set; }

    public int Repertoire { get; set; }

    public string CurrentSong { get; set; } = "None";

    public int CodaCount { get; set; }

    #endregion

    #region Buff State

    /// <summary>Hawk's Eye is the Straight Shot Ready status.</summary>
    public bool HasHawksEye { get; set; }

    public bool HasRagingStrikes { get; set; }

    public float RagingStrikesRemaining { get; set; }

    public bool HasBattleVoice { get; set; }

    public bool HasBarrage { get; set; }

    public bool HasRadiantFinale { get; set; }

    public bool HasBlastArrowReady { get; set; }

    public bool HasResonantArrowReady { get; set; }

    public bool HasRadiantEncoreReady { get; set; }

    #endregion

    #region DoT State

    public bool HasCausticBite { get; set; }

    public float CausticBiteRemaining { get; set; }

    public bool HasStormbite { get; set; }

    public float StormbiteRemaining { get; set; }

    #endregion

    #region Cooldown State

    /// <summary>Shared by Bloodletter and Heartbreak Shot.</summary>
    public int BloodletterCharges { get; set; }

    #endregion

    #region Combat State

    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }

    public string CurrentTarget { get; set; } = "None";

    #endregion
}
