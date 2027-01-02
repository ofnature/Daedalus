using System;

namespace Daedalus.Config;

/// <summary>Learned correction factor for heal estimates, from observed heal amounts.</summary>
public sealed class CalibrationConfig
{
    private double _calibratedFactor = 1.0;
    public double CalibratedFactor
    {
        get => _calibratedFactor;
        set => _calibratedFactor = Math.Clamp(value, 0.5, 2.0);
    }

    private int _calibrationSamples = 0;
    public int CalibrationSamples
    {
        get => _calibrationSamples;
        set => _calibrationSamples = Math.Clamp(value, 0, 1000);
    }

    /// <summary>UTC ticks.</summary>
    public long LastCalibrationTicks { get; set; } = 0;

    public const int MaxCalibrationAgeDays = 7;

    /// <summary>At least 3 samples and no older than <see cref="MaxCalibrationAgeDays"/>.</summary>
    public bool IsValid()
    {
        if (CalibrationSamples < 3)
            return false;

        var age = DateTime.UtcNow.Ticks - LastCalibrationTicks;
        return age < TimeSpan.FromDays(MaxCalibrationAgeDays).Ticks;
    }
}
