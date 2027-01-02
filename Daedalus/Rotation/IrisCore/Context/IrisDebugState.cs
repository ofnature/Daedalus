using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.IrisCore.Context;

public sealed class IrisDebugState : IEnemyPackDebug
{
    public string PlanningState { get; set; } = "";
    public string PlannedAction { get; set; } = "";

    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";

    public int PaletteGauge { get; set; }
    public bool CanUseSubtractive { get; set; }

    public int WhitePaint { get; set; }
    public bool HasBlackPaint { get; set; }

    public string CreatureMotif { get; set; } = "None";
    public bool HasCreatureCanvas { get; set; }
    public bool HasWeaponCanvas { get; set; }
    public bool HasLandscapeCanvas { get; set; }

    public bool MogReady { get; set; }
    public bool MadeenReady { get; set; }

    public bool IsInHammerCombo { get; set; }
    public int HammerComboStep { get; set; }
    public string HammerComboStepName { get; set; } = "None";

    public int BaseComboStep { get; set; }
    public bool IsInSubtractiveCombo { get; set; }

    public bool HasStarryMuse { get; set; }
    public float StarryMuseRemaining { get; set; }
    public bool HasHyperphantasia { get; set; }
    public int HyperphantasiaStacks { get; set; }
    public bool HasInspiration { get; set; }
    public bool HasSubtractiveSpectrum { get; set; }
    public bool HasRainbowBright { get; set; }
    public bool HasStarstruck { get; set; }
    public bool HasSwiftcast { get; set; }
    public bool HasHammerTime { get; set; }
    public int HammerTimeStacks { get; set; }

    public bool StarryMuseReady { get; set; }
    public bool LivingMuseReady { get; set; }
    public int LivingMuseCharges { get; set; }
    public bool StrikingMuseReady { get; set; }
    public bool SubtractivePaletteReady { get; set; }
    public bool TemperaCoatReady { get; set; }
    public bool TemperaGrassaReady { get; set; }
    public bool SmudgeReady { get; set; }

    public int CurrentMp { get; set; }
    public int MaxMp { get; set; }

    public string CurrentTarget { get; set; } = "None";
    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies { get => AoeRangeEnemies; set => AoeRangeEnemies = value; }

    public string Phase { get; set; } = "Waiting";
}
