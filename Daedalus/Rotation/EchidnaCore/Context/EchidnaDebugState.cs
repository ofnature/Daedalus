using Daedalus.Data;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.EchidnaCore.Context;

public sealed class EchidnaDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public int SerpentOffering { get; set; }
    public int AnguineTribute { get; set; }
    public int RattlingCoils { get; set; }
    public VPRActions.DreadCombo DreadCombo { get; set; }
    public VPRActions.SerpentCombo SerpentCombo { get; set; }

    public bool IsReawakened { get; set; }
    public bool HasHuntersInstinct { get; set; }
    public bool HasSwiftscaled { get; set; }
    public float HuntersInstinctRemaining { get; set; }
    public float SwiftscaledRemaining { get; set; }

    public bool HasHonedSteel { get; set; }
    public bool HasHonedReavers { get; set; }
    public bool HasReadyToReawaken { get; set; }

    public bool HasFlankstungVenom { get; set; }
    public bool HasHindstungVenom { get; set; }
    public bool HasFlanksbaneVenom { get; set; }
    public bool HasHindsbaneVenom { get; set; }

    public bool HasPoisedForTwinfang { get; set; }
    public bool HasPoisedForTwinblood { get; set; }

    public bool HasNoxiousGnash { get; set; }
    public float NoxiousGnashRemaining { get; set; }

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

    public string GetReawakenState()
    {
        if (!IsReawakened)
            return "Not Reawakened";

        return $"Reawaken: {AnguineTribute} Tribute";
    }

    public string GetGaugeState()
    {
        return $"Offerings: {SerpentOffering}/100 | Coils: {RattlingCoils}/3";
    }

    public string GetBuffState()
    {
        var buffs = new System.Collections.Generic.List<string>();

        if (HasHuntersInstinct)
            buffs.Add($"Hunter({HuntersInstinctRemaining:F0}s)");
        if (HasSwiftscaled)
            buffs.Add($"Swift({SwiftscaledRemaining:F0}s)");
        if (HasReadyToReawaken)
            buffs.Add("ReadyReawaken");

        return buffs.Count > 0 ? string.Join(" | ", buffs) : "No buffs";
    }

    public string GetVenomState()
    {
        if (HasFlankstungVenom) return "Flankstung (use Rear)";
        if (HasHindstungVenom) return "Hindstung (use Flank)";
        if (HasFlanksbaneVenom) return "Flanksbane (use Rear)";
        if (HasHindsbaneVenom) return "Hindsbane (use Flank)";
        return "No venom";
    }
}
