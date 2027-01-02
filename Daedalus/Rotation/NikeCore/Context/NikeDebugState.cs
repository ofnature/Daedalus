using Daedalus.Data;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.NikeCore.Context;

public sealed class NikeDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public int Kenki { get; set; }
    public SAMActions.SenType Sen { get; set; }
    public int SenCount { get; set; }
    public int Meditation { get; set; }

    public bool HasFugetsu { get; set; }
    public float FugetsuRemaining { get; set; }
    public bool HasFuka { get; set; }
    public float FukaRemaining { get; set; }
    public bool HasMeikyoShisui { get; set; }
    public int MeikyoStacks { get; set; }
    public bool HasOgiNamikiriReady { get; set; }
    public bool HasKaeshiNamikiriReady { get; set; }
    public bool HasTsubameGaeshiReady { get; set; }
    public bool HasZanshinReady { get; set; }

    public bool HasHiganbanaOnTarget { get; set; }
    public float HiganbanaRemaining { get; set; }

    public SAMActions.IaijutsuType LastIaijutsu { get; set; }

    public int ComboStep { get; set; }
    public float ComboTimeRemaining { get; set; }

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

    public static string FormatSen(SAMActions.SenType sen)
    {
        return SAMActions.FormatSen(sen);
    }

    public string GetGaugeSummary()
    {
        return $"Sen:{FormatSen(Sen)} Kenki:{Kenki} Med:{Meditation}";
    }
}
