using System;

namespace Daedalus.Config.DPS;

public sealed class SummonerConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Ruin III / Tri-disaster.</summary>
    public bool EnableRuin { get; set; } = true;

    /// <summary>Astral Impulse / Astral Flare (Bahamut GCDs).</summary>
    public bool EnableAstralAbilities { get; set; } = true;

    /// <summary>Fountain of Fire / Brand of Purgatory (Phoenix GCDs).</summary>
    public bool EnableFountainAbilities { get; set; } = true;

    public bool EnableRuinIV { get; set; } = true;

    #endregion

    #region Primal Toggles

    public bool EnableIfrit { get; set; } = true;

    public bool EnableTitan { get; set; } = true;

    public bool EnableGaruda { get; set; } = true;

    /// <summary>Gemshine / Precious Brilliance.</summary>
    public bool EnablePrimalAbilities { get; set; } = true;

    #endregion

    #region Demi-Summon Toggles

    public bool EnableBahamut { get; set; } = true;

    public bool EnablePhoenix { get; set; } = true;

    public bool EnableSolarBahamut { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableSearingLight { get; set; } = true;

    public bool EnableEnkindle { get; set; } = true;

    public bool EnableAstralFlow { get; set; } = true;

    public bool EnableMountainBuster { get; set; } = true;

    public bool EnableSearingFlash { get; set; } = true;

    public bool EnableAddle { get; set; } = true;

    #endregion

    #region Aetherflow Settings

    public bool EnableEnergyDrain { get; set; } = true;

    public bool EnableFester { get; set; } = true;

    /// <summary>Aetherflow stacks kept for emergencies.</summary>
    private int _aetherflowReserve = 0;
    public int AetherflowReserve
    {
        get => _aetherflowReserve;
        set => _aetherflowReserve = Math.Clamp(value, 0, 2);
    }

    #endregion

    #region Primal Order Settings

    public PrimalOrder PrimalSummonOrder { get; set; } = PrimalOrder.TitanIfritGaruda;

    /// <summary>Prioritise Ifrit in movement-heavy phases.</summary>
    public bool AdaptOrderForMovement { get; set; } = true;

    #endregion

    #region Burst Window Settings

    /// <summary>Align demi-summons with raid buff windows, spending Energy Drain more freely in burst.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds Searing Light may be held waiting for party buffs.</summary>
    private float _searingLightHoldTime = 3.0f;
    public float SearingLightHoldTime
    {
        get => _searingLightHoldTime;
        set => _searingLightHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseDemiDuringBurst { get; set; } = true;

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion


}

public enum PrimalOrder
{
    /// <summary>Titan, Ifrit, Garuda.</summary>
    TitanIfritGaruda,

    /// <summary>Garuda, Titan, Ifrit (movement-friendly opener).</summary>
    GarudaTitanIfrit,

    /// <summary>Ifrit, Garuda, Titan.</summary>
    IfritGarudaTitan
}
