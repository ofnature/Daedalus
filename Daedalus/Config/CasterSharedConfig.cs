using System;

namespace Daedalus.Config;

/// <summary>Role-action settings shared by the caster DPS jobs (BLM/SMN/RDM/PCT).</summary>
public sealed class CasterSharedConfig
{
    public bool EnableLucidDreaming { get; set; } = true;

    /// <summary>MP fraction (0 to 1) below which Lucid Dreaming fires.</summary>
    private float _lucidDreamingThreshold = 0.70f;
    public float LucidDreamingThreshold
    {
        get => _lucidDreamingThreshold;
        set => _lucidDreamingThreshold = Math.Clamp(value, 0f, 1f);
    }
}
