using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.PersephoneCore.Context;

public sealed class PersephoneDebugState : IEnemyPackDebug
{
    #region Module States

    public string PlanningState { get; set; } = string.Empty;
    public string PlannedAction { get; set; } = string.Empty;
    public string BuffState { get; set; } = string.Empty;
    public string DamageState { get; set; } = string.Empty;

    #endregion

    #region Demi-Summon State

    public bool IsBahamutActive { get; set; }
    public bool IsPhoenixActive { get; set; }
    public bool IsSolarBahamutActive { get; set; }
    public float DemiSummonTimer { get; set; }
    public int DemiSummonGcdsRemaining { get; set; }

    #endregion

    #region Primal Attunement State

    /// <summary>0 none, 1 Ifrit, 2 Titan, 3 Garuda.</summary>
    public int CurrentAttunement { get; set; }

    public int AttunementStacks { get; set; }
    public float AttunementTimer { get; set; }

    public string AttunementName => CurrentAttunement switch
    {
        1 => "Ifrit",
        2 => "Titan",
        3 => "Garuda",
        _ => "None"
    };

    #endregion

    #region Primal Availability

    public bool CanSummonIfrit { get; set; }
    public bool CanSummonTitan { get; set; }
    public bool CanSummonGaruda { get; set; }
    public int PrimalsAvailable { get; set; }

    #endregion

    #region Resource State

    public int CurrentMp { get; set; }
    public int MaxMp { get; set; }
    public int AetherflowStacks { get; set; }

    #endregion

    #region Buff State

    public bool HasFurtherRuin { get; set; }
    public float FurtherRuinRemaining { get; set; }
    public bool HasSearingLight { get; set; }
    public float SearingLightRemaining { get; set; }
    public bool HasIfritsFavor { get; set; }
    public bool HasTitansFavor { get; set; }
    public bool HasGarudasFavor { get; set; }
    public bool HasSwiftcast { get; set; }

    #endregion

    #region Cooldown State

    public bool SearingLightReady { get; set; }
    public bool EnergyDrainReady { get; set; }
    public bool EnkindleReady { get; set; }
    public bool AstralFlowReady { get; set; }
    public int RadiantAegisCharges { get; set; }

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
    public string Phase { get; set; } = "None";

    #endregion

    #region Tracking State

    public bool HasUsedEnkindleThisPhase { get; set; }
    public bool HasUsedAstralFlowThisPhase { get; set; }

    #endregion

}
