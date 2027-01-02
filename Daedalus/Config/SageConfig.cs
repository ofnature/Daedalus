using System;

namespace Daedalus.Config;

public sealed class SageConfig
{
    #region Kardia Settings

    public bool AutoKardia { get; set; } = true;

    public bool KardiaSwapEnabled { get; set; } = true;

    /// <summary>Swaps only while the current Kardia target is above this HP fraction.</summary>
    private float _kardiaSwapThreshold = 0.60f;
    public float KardiaSwapThreshold
    {
        get => _kardiaSwapThreshold;
        set => _kardiaSwapThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableSoteria { get; set; } = true;

    /// <summary>Kardia target HP fraction.</summary>
    private float _soteriaThreshold = 0.65f;
    public float SoteriaThreshold
    {
        get => _soteriaThreshold;
        set => _soteriaThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Addersgall Settings

    /// <summary>Stacks kept for emergency healing.</summary>
    private int _addersgallReserve = 1;
    public int AddersgallReserve
    {
        get => _addersgallReserve;
        set => _addersgallReserve = Math.Clamp(value, 0, 3);
    }

    /// <summary>The Addersgall timer stops at 3 stacks, so a stack is spent just before the next one is due.</summary>
    public bool PreventAddersgallCap { get; set; } = true;

    /// <summary>Seconds before the next stack is due, at 3 stacks.</summary>
    private float _addersgallCapPreventWindow = 3f;
    public float AddersgallCapPreventWindow
    {
        get => _addersgallCapPreventWindow;
        set => _addersgallCapPreventWindow = Math.Clamp(value, 0f, 10f);
    }

    /// <summary>Spends surplus Addersgall on Druochole for its 7% MP refund when MP is low; never touches the reserve.</summary>
    public bool HarvestAddersgallForMp { get; set; } = true;

    /// <summary>MP fraction. Kept below the Lucid Dreaming threshold (0.70) so Lucid is tried first.</summary>
    private float _addersgallMpThreshold = 0.60f;
    public float AddersgallMpThreshold
    {
        get => _addersgallMpThreshold;
        set => _addersgallMpThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableRhizomata { get; set; } = true;

    /// <summary>Free Addersgall slots needed before Rhizomata.</summary>
    private int _rhizomataMinFreeSlots = 2;
    public int RhizomataMinFreeSlots
    {
        get => _rhizomataMinFreeSlots;
        set => _rhizomataMinFreeSlots = Math.Clamp(value, 1, 3);
    }

    #endregion

    #region Healing Toggles

    public bool EnableDiagnosis { get; set; } = true;

    public bool EnableEukrasianDiagnosis { get; set; } = true;

    public bool EnablePrognosis { get; set; } = true;

    public bool EnableEukrasianPrognosis { get; set; } = true;

    public bool EnableDruochole { get; set; } = true;

    public bool EnableTaurochole { get; set; } = true;

    public bool EnableIxochole { get; set; } = true;

    public bool EnableKerachole { get; set; } = true;

    public bool EnablePhysisII { get; set; } = true;

    public bool EnableHolos { get; set; } = true;

    public bool EnablePepsis { get; set; } = true;

    public bool EnablePneuma { get; set; } = true;

    /// <summary>With a co-healer present, Diagnosis and Prognosis are used only on targets below the GCD emergency threshold.</summary>
    public bool RestrictGcdHealsWithCoHealer { get; set; } = true;

    #endregion

    #region Healing Thresholds

    private float _diagnosisThreshold = 0.65f;
    public float DiagnosisThreshold
    {
        get => _diagnosisThreshold;
        set => _diagnosisThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _eukrasianDiagnosisThreshold = 0.75f;
    public float EukrasianDiagnosisThreshold
    {
        get => _eukrasianDiagnosisThreshold;
        set => _eukrasianDiagnosisThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _druocholeThreshold = 0.55f;
    public float DruocholeThreshold
    {
        get => _druocholeThreshold;
        set => _druocholeThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _taurocholeThreshold = 0.55f;
    public float TaurocholeThreshold
    {
        get => _taurocholeThreshold;
        set => _taurocholeThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _keracholeThreshold = 0.80f;
    public float KeracholeThreshold
    {
        get => _keracholeThreshold;
        set => _keracholeThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _ixocholeThreshold = 0.65f;
    public float IxocholeThreshold
    {
        get => _ixocholeThreshold;
        set => _ixocholeThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _physisIIThreshold = 0.80f;
    public float PhysisIIThreshold
    {
        get => _physisIIThreshold;
        set => _physisIIThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _holosThreshold = 0.60f;
    public float HolosThreshold
    {
        get => _holosThreshold;
        set => _holosThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _pneumaThreshold = 0.65f;
    public float PneumaThreshold
    {
        get => _pneumaThreshold;
        set => _pneumaThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _pepsisThreshold = 0.50f;
    public float PepsisThreshold
    {
        get => _pepsisThreshold;
        set => _pepsisThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Party members below <see cref="AoEHealThreshold"/> needed for an AoE heal.</summary>
    private int _aoeHealMinTargets = 3;
    public int AoEHealMinTargets
    {
        get => _aoeHealMinTargets;
        set => _aoeHealMinTargets = Math.Clamp(value, 1, 8);
    }

    public SageAoEHealCountMode AoEHealCountMode { get; set; } = SageAoEHealCountMode.PartyWide;

    private float _aoeHealThreshold = 0.70f;
    public float AoEHealThreshold
    {
        get => _aoeHealThreshold;
        set => _aoeHealThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Shield Settings

    public bool EnableHaima { get; set; } = true;

    public bool EnablePanhaima { get; set; } = true;

    private float _haimaThreshold = 0.80f;
    public float HaimaThreshold
    {
        get => _haimaThreshold;
        set => _haimaThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Average party HP fraction.</summary>
    private float _panhaimaThreshold = 0.85f;
    public float PanhaimaThreshold
    {
        get => _panhaimaThreshold;
        set => _panhaimaThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool AvoidOverwritingShields { get; set; } = true;

    /// <summary>Eukrasian shields fire for an incoming tankbuster or raidwide, or below <see cref="EukrasianShieldHpBackstop"/>, instead of on every HP dip.</summary>
    public bool EukrasianShieldsForMitigation { get; set; } = true;

    /// <summary>HP fraction at which a shield is applied when no tankbuster or raidwide is coming.</summary>
    private float _eukrasianShieldHpBackstop = 0.50f;
    public float EukrasianShieldHpBackstop
    {
        get => _eukrasianShieldHpBackstop;
        set => _eukrasianShieldHpBackstop = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Buff Settings

    public bool EnableZoe { get; set; } = true;

    public ZoeUsageStrategy ZoeStrategy { get; set; } = ZoeUsageStrategy.WithPneuma;

    public bool EnableKrasis { get; set; } = true;

    private float _krasisThreshold = 0.65f;
    public float KrasisThreshold
    {
        get => _krasisThreshold;
        set => _krasisThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnablePhilosophia { get; set; } = true;

    /// <summary>Average party HP fraction.</summary>
    private float _philosophiaThreshold = 0.75f;
    public float PhilosophiaThreshold
    {
        get => _philosophiaThreshold;
        set => _philosophiaThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Damage Settings

    public bool EnableSingleTargetDamage { get; set; } = true;

    public bool EnableAoEDamage { get; set; } = true;

    public bool EnableDot { get; set; } = true;

    /// <summary>Seconds left on the DoT.</summary>
    private float _dotRefreshThreshold = 3f;
    public float DotRefreshThreshold
    {
        get => _dotRefreshThreshold;
        set => _dotRefreshThreshold = Math.Clamp(value, 0f, 10f);
    }

    public bool EnablePhlegma { get; set; } = true;

    public bool EnableToxikon { get; set; } = true;

    public bool EnablePsyche { get; set; } = true;

    private int _aoeDamageMinTargets = 3;
    public int AoEDamageMinTargets
    {
        get => _aoeDamageMinTargets;
        set => _aoeDamageMinTargets = Math.Clamp(value, 1, 10);
    }

    /// <summary>Kept for saved configs and not read: Dyskrasia is self-centred, so the count is always player-centred.</summary>
    public SageAoEDamageCountMode AoEDamageCountMode { get; set; } = SageAoEDamageCountMode.PlayerCentered;

    #endregion
}

public enum SageAoEHealCountMode
{
    PartyWide,

    /// <summary>Members within heal radius of the tank.</summary>
    TankCentered,
}

public enum SageAoEDamageCountMode
{
    PlayerCentered,

    TargetCentered,
}

public enum ZoeUsageStrategy
{
    WithPneuma,

    WithEukrasianPrognosis,

    /// <summary>Use Zoe as soon as healing is needed.</summary>
    OnDemand,

    Manual
}
