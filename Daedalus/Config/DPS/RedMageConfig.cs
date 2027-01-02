using System;

namespace Daedalus.Config.DPS;

public sealed class RedMageConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableProcs { get; set; } = true;

    /// <summary>Riposte, Zwerchhau, Redoublement.</summary>
    public bool EnableMeleeCombo { get; set; } = true;

    /// <summary>Verholy/Verflare, Scorch, Resolution.</summary>
    public bool EnableFinisherCombo { get; set; } = true;

    public bool EnableGrandImpact { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableEmbolden { get; set; } = true;

    public bool EnableManafication { get; set; } = true;

    public bool EnableAcceleration { get; set; } = true;

    public bool EnableAddle { get; set; } = true;

    #endregion

    #region oGCD Toggles

    public bool EnableFleche { get; set; } = true;

    public bool EnableContreSixte { get; set; } = true;

    public bool EnableCorpsACorps { get; set; } = true;

    public bool EnableEngagement { get; set; } = true;

    public bool PreferEngagementOverDisplacement { get; set; } = true;

    /// <summary>Player HP fraction needed to dash in with Corps-a-corps / Engagement (0 = always).</summary>
    private float _meleeDashMinHpPercent = 0.70f;
    public float MeleeDashMinHpPercent
    {
        get => _meleeDashMinHpPercent;
        set => _meleeDashMinHpPercent = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableViceOfThorns { get; set; } = true;

    public bool EnablePrefulgence { get; set; } = true;

    #endregion

    #region Mana Balance Settings

    private int _meleeComboMinMana = 50;
    public int MeleeComboMinMana
    {
        get => _meleeComboMinMana;
        set => _meleeComboMinMana = Math.Clamp(value, 50, 100);
    }

    /// <summary>
    /// Seconds into combat before melee combo entry is allowed, so Riposte does not fire on pull from gauge carried
    /// over from downtime. 0 = no wait.
    /// </summary>
    private float _meleeComboMinCombatSeconds = 4f;
    public float MeleeComboMinCombatSeconds
    {
        get => _meleeComboMinCombatSeconds;
        set => _meleeComboMinCombatSeconds = Math.Clamp(value, 0f, 30f);
    }

    /// <summary>Mana gap above which the lower colour is prioritised.</summary>
    private int _manaImbalanceThreshold = 30;
    public int ManaImbalanceThreshold
    {
        get => _manaImbalanceThreshold;
        set => _manaImbalanceThreshold = Math.Clamp(value, 10, 50);
    }

    public bool StrictManaBalance { get; set; } = true;

    #endregion

    #region Melee Combo Settings

    public bool UseMeleeDuringBurst { get; set; } = true;

    /// <summary>Hold the melee combo for Embolden when it is close.</summary>
    public bool HoldMeleeForEmbolden { get; set; } = true;

    /// <summary>Seconds the melee combo may be held waiting for Embolden.</summary>
    private float _meleeHoldForEmbolden = 5.0f;
    public float MeleeHoldForEmbolden
    {
        get => _meleeHoldForEmbolden;
        set => _meleeHoldForEmbolden = Math.Clamp(value, 0f, 15f);
    }

    public FinisherPreference FinisherPreference { get; set; } = FinisherPreference.BalanceBased;

    #endregion

    #region Burst Window Settings

    /// <summary>Delay melee combo entry when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds Embolden may be held waiting for party buffs.</summary>
    private float _emboldenHoldTime = 3.0f;
    public float EmboldenHoldTime
    {
        get => _emboldenHoldTime;
        set => _emboldenHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseManaficationWithMelee { get; set; } = true;

    /// <summary>Target HP fraction needed to start solo burst (Embolden/Manafication).</summary>
    private float _soloBurstMinTargetHpPercent = 0.15f;
    public float SoloBurstMinTargetHpPercent
    {
        get => _soloBurstMinTargetHpPercent;
        set => _soloBurstMinTargetHpPercent = Math.Clamp(value, 0.05f, 0.50f);
    }

    /// <summary>Enemies near the target needed to start solo burst.</summary>
    private int _soloBurstMinEnemies = 2;
    public int SoloBurstMinEnemies
    {
        get => _soloBurstMinEnemies;
        set => _soloBurstMinEnemies = Math.Clamp(value, 1, 8);
    }

    /// <summary>Embolden and Manafication count as a pair when their cooldowns are within this many seconds.</summary>
    private float _soloBurstPairCooldownSeconds = 5.0f;
    public float SoloBurstPairCooldownSeconds
    {
        get => _soloBurstPairCooldownSeconds;
        set => _soloBurstPairCooldownSeconds = Math.Clamp(value, 1f, 15f);
    }

    /// <summary>
    /// Lower mana wanted before Manafication in solo burst (80|80). Falls back to <see cref="MeleeComboMinMana"/>
    /// when both burst oGCDs are ready.
    /// </summary>
    private int _soloBurstIdealMinMana = 80;
    public int SoloBurstIdealMinMana
    {
        get => _soloBurstIdealMinMana;
        set => _soloBurstIdealMinMana = Math.Clamp(value, 50, 100);
    }

    /// <summary>
    /// Solo burst on a lone target whose estimated time-to-death is at least this many seconds. 0 = no TTK check, so
    /// lone targets never pass the pack gate.
    /// </summary>
    private float _soloBurstMinSingleTargetTtkSeconds = 10f;
    public float SoloBurstMinSingleTargetTtkSeconds
    {
        get => _soloBurstMinSingleTargetTtkSeconds;
        set => _soloBurstMinSingleTargetTtkSeconds = Math.Clamp(value, 0f, 60f);
    }

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Utility Settings

    public bool EnableVerraise { get; set; } = true;

    public bool UseDualcastForVerraise { get; set; } = true;

    #endregion
}

public enum FinisherPreference
{
    /// <summary>The finisher that balances mana.</summary>
    BalanceBased,

    PreferVerholy,

    PreferVerflare
}
