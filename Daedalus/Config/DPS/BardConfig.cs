using System;

namespace Daedalus.Config.DPS;

public sealed class BardConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableRefulgentArrow { get; set; } = true;

    public bool EnableApexArrow { get; set; } = true;

    public bool EnableBlastArrow { get; set; } = true;

    public bool EnableBloodletter { get; set; } = true;

    public bool EnableEmpyrealArrow { get; set; } = true;

    public bool EnableSidewinder { get; set; } = true;

    public bool EnablePitchPerfect { get; set; } = true;

    #endregion

    #region DoT Toggles

    public bool EnableCausticBite { get; set; } = true;

    public bool EnableStormbite { get; set; } = true;

    public bool EnableIronJaws { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableRagingStrikes { get; set; } = true;

    public bool EnableBattleVoice { get; set; } = true;

    public bool EnableRadiantFinale { get; set; } = true;

    public bool EnableBarrage { get; set; } = true;

    public bool EnableSongRotation { get; set; } = true;

    public bool EnableResonantArrow { get; set; } = true;

    public bool EnableRadiantEncore { get; set; } = true;

    #endregion

    #region Song Settings

    public SongRotation SongRotation { get; set; } = SongRotation.WanderersMagesBallad;

    private int _pitchPerfectMinStacks = 3;
    public int PitchPerfectMinStacks
    {
        get => _pitchPerfectMinStacks;
        set => _pitchPerfectMinStacks = Math.Clamp(value, 1, 3);
    }

    /// <summary>Use Pitch Perfect at 2 stacks when the song is about to end.</summary>
    public bool UsePitchPerfectEarly { get; set; } = true;

    /// <summary>Seconds left on the song at which Pitch Perfect goes early.</summary>
    private float _pitchPerfectEarlyThreshold = 3.0f;
    public float PitchPerfectEarlyThreshold
    {
        get => _pitchPerfectEarlyThreshold;
        set => _pitchPerfectEarlyThreshold = Math.Clamp(value, 0f, 10f);
    }

    #endregion

    #region Soul Voice Settings

    private int _apexArrowMinGauge = 80;
    public int ApexArrowMinGauge
    {
        get => _apexArrowMinGauge;
        set => _apexArrowMinGauge = Math.Clamp(value, 20, 100);
    }

    public bool UseApexDuringBurst { get; set; } = true;

    #endregion

    #region DoT Settings

    /// <summary>Seconds left on DoTs at which Iron Jaws refreshes them.</summary>
    private float _dotRefreshThreshold = 6.0f;
    public float DotRefreshThreshold
    {
        get => _dotRefreshThreshold;
        set => _dotRefreshThreshold = Math.Clamp(value, 0f, 15f);
    }

    /// <summary>Target HP fraction below which DoTs are not applied.</summary>
    private float _dotMinTargetHp = 0.10f;
    public float DotMinTargetHp
    {
        get => _dotMinTargetHp;
        set => _dotMinTargetHp = Math.Clamp(value, 0f, 1f);
    }

    public bool SpreadDots { get; set; } = true;

    private int _dotSpreadMaxTargets = 3;
    public int DotSpreadMaxTargets
    {
        get => _dotSpreadMaxTargets;
        set => _dotSpreadMaxTargets = Math.Clamp(value, 1, 8);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Pool Soul Voice for raid buff windows: Apex Arrow at 50+ during burst instead of 80+.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds buffs may be held waiting for party burst.</summary>
    private float _buffHoldTime = 3.0f;
    public float BuffHoldTime
    {
        get => _buffHoldTime;
        set => _buffHoldTime = Math.Clamp(value, 0f, 10f);
    }

    private int _radiantFinaleMinCoda = 3;
    public int RadiantFinaleMinCoda
    {
        get => _radiantFinaleMinCoda;
        set => _radiantFinaleMinCoda = Math.Clamp(value, 1, 3);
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


    #endregion
}

public enum SongRotation
{
    /// <summary>Wanderer's Minuet, Mage's Ballad, Army's Paeon.</summary>
    WanderersMagesBallad,

    /// <summary>Army's Paeon, Wanderer's Minuet, Mage's Ballad.</summary>
    ArmysWanderersMages
}
