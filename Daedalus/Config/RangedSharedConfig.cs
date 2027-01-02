using System;

namespace Daedalus.Config;

/// <summary>Role actions shared by BRD, MCH and DNC.</summary>
public sealed class RangedSharedConfig
{
    public bool EnableSecondWind { get; set; } = true;

    /// <summary>HP fraction, 0 to 1.</summary>
    private float _secondWindHpThreshold = 0.50f;
    public float SecondWindHpThreshold
    {
        get => _secondWindHpThreshold;
        set => _secondWindHpThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Shield Samba, Troubadour and Tactician do not stack, so the push is skipped while any is on the player.</summary>
    public bool EnablePartyMitigation { get; set; } = true;

    /// <summary>Engaged-enemy count that counts as a pull worth mitigating.</summary>
    private int _partyMitigationMinTargets = 3;
    public int PartyMitigationMinTargets
    {
        get => _partyMitigationMinTargets;
        set => _partyMitigationMinTargets = Math.Clamp(value, 1, 8);
    }

    public bool EnableHeadGraze { get; set; } = true;

    /// <summary>Out of combat and moving only; the game cancels Peloton on engage.</summary>
    public bool EnablePeloton { get; set; } = true;
}
