using System;

namespace Daedalus.Config;

/// <summary>WHM buff and utility oGCDs.</summary>
public sealed class BuffConfig
{
    public bool EnablePresenceOfMind { get; set; } = true;
    public bool EnableThinAir { get; set; } = true;
    public bool EnableAetherialShift { get; set; } = true;

    // The EnableLucidDreaming master toggle lives in HealerSharedConfig.

    /// <summary>Use Lucid Dreaming when MP is forecast to fall below the threshold within the lookahead.</summary>
    public bool EnablePredictiveLucid { get; set; } = true;

    /// <summary>MP value (not a fraction) for the predictive Lucid trigger.</summary>
    private int _lucidPredictionThreshold = 3000;
    public int LucidPredictionThreshold
    {
        get => _lucidPredictionThreshold;
        set => _lucidPredictionThreshold = Math.Clamp(value, 1000, 5000);
    }

    /// <summary>Seconds ahead the MP forecast looks.</summary>
    private float _lucidPredictionLookahead = 10f;
    public float LucidPredictionLookahead
    {
        get => _lucidPredictionLookahead;
        set => _lucidPredictionLookahead = Math.Clamp(value, 5f, 30f);
    }

    /// <summary>Hold Presence of Mind when someone is dead and Swiftcast is nearly back, to keep it for after the raise.</summary>
    public bool DelayPoMForRaise { get; set; } = true;

    /// <summary>Hold PoM for a raise only if Swiftcast is ready within this many seconds.</summary>
    public float PoMRaiseDelayCooldown { get; set; } = 10f;

    /// <summary>Prefer PoM when Assize is also ready.</summary>
    public bool StackPoMWithAssize { get; set; } = true;

    /// <summary>Use Thin Air more freely when MP runs low.</summary>
    public bool EnableMpConservation { get; set; } = true;

    /// <summary>When someone dies and MP is low, hold Thin Air and favour MP regeneration for the raise.</summary>
    public bool EnableRaisePrepMode { get; set; } = true;

    /// <summary>MP fraction below which raise preparation starts.</summary>
    public float RaisePrepMpThreshold { get; set; } = 0.40f;
}
