using System;

namespace Daedalus.Config;

/// <summary>Role-action settings shared by the healer jobs (WHM/SCH/AST/SGE).</summary>
public sealed class HealerSharedConfig
{
    public bool EnableLucidDreaming { get; set; } = true;

    /// <summary>MP fraction (0 to 1) below which Lucid Dreaming fires. WHM ignores it and uses the MP forecast in BuffConfig.</summary>
    private float _lucidDreamingThreshold = 0.70f;
    public float LucidDreamingThreshold
    {
        get => _lucidDreamingThreshold;
        set => _lucidDreamingThreshold = Math.Clamp(value, 0f, 1f);
    }
}
