using System;
using System.Collections.Generic;
using Daedalus.Config;
using Daedalus.Data;

namespace Daedalus.Services.Calculation;

/// <summary>
/// The FFXIV healing formula, with a correction factor learned from observed heals.
/// Based on AkhMorning research: https://www.akhmorning.com/allagan-studies/how-to-be-a-math-wizard/shadowbringers/damage-and-healing/
/// </summary>
public static class HealingCalculator
{
    private static readonly object _calibrationLock = new();

    // jobId -> (factor, samples); job 0 is the shared bucket for callers without job context.
    private static readonly Dictionary<uint, (double Factor, int Samples)> _jobCalibration = new();

    private const int MaxCalibrationSamples = 20;
    private const double DefaultFactor = 1.10;

    /// <param name="predicted">Before correction.</param>
    /// <param name="jobId">0 adds the sample to the shared bucket.</param>
    public static void CalibrateFromActual(int predicted, int actual, uint jobId = 0)
    {
        if (predicted <= 0 || actual <= 0)
            return;

        var observedFactor = (double)actual / predicted;

        if (observedFactor < FFXIVConstants.MinCalibrationFactor || observedFactor > FFXIVConstants.MaxCalibrationFactor)
            return;

        lock (_calibrationLock)
        {
            _jobCalibration.TryGetValue(jobId, out var existing);
            var (factor, samples) = existing;

            double newFactor;
            if (samples == 0)
            {
                newFactor = observedFactor;
            }
            else
            {
                var weight = Math.Min(samples, MaxCalibrationSamples);
                newFactor = (factor * weight + observedFactor) / (weight + 1);
            }

            _jobCalibration[jobId] = (newFactor, Math.Min(samples + 1, MaxCalibrationSamples));
        }
    }

    /// <summary>
    /// Uses the job's bucket with 3 or more samples, else the shared bucket, else <see cref="DefaultFactor"/>.
    /// </summary>
    public static double GetCorrectionFactor(uint jobId = 0)
    {
        lock (_calibrationLock)
        {
            if (jobId != 0 && _jobCalibration.TryGetValue(jobId, out var jobEntry) && jobEntry.Samples >= 3)
                return jobEntry.Factor;

            if (_jobCalibration.TryGetValue(0, out var sharedEntry) && sharedEntry.Samples >= 3)
                return sharedEntry.Factor;

            return DefaultFactor;
        }
    }

    /// <param name="jobId">Null resets all jobs.</param>
    public static void ResetCalibration(uint? jobId = null)
    {
        lock (_calibrationLock)
        {
            if (jobId.HasValue)
                _jobCalibration.Remove(jobId.Value);
            else
                _jobCalibration.Clear();
        }
    }

    /// <summary>Loads into the shared bucket only if the saved data is valid and in range.</summary>
    public static void LoadCalibration(CalibrationConfig config)
    {
        lock (_calibrationLock)
        {
            if (config.IsValid() &&
                config.CalibratedFactor >= FFXIVConstants.MinCalibrationFactor &&
                config.CalibratedFactor <= FFXIVConstants.MaxCalibrationFactor)
            {
                _jobCalibration[0] = (config.CalibratedFactor, config.CalibrationSamples);
            }
        }
    }

    /// <summary>Saves the shared bucket only.</summary>
    public static void SaveCalibration(CalibrationConfig config)
    {
        lock (_calibrationLock)
        {
            _jobCalibration.TryGetValue(0, out var entry);
            config.CalibratedFactor = entry.Factor > 0 ? entry.Factor : DefaultFactor;
            config.CalibrationSamples = entry.Samples;
            config.LastCalibrationTicks = DateTime.UtcNow.Ticks;
        }
    }

    /// <summary>
    /// (MAIN, SUB, DIV) from AkhMorning; levels between decades are exact where published, else interpolated.
    /// </summary>
    private static readonly Dictionary<int, (int Main, int Sub, int Div)> LevelMods = new()
    {
        { 1,   (20,  56,  56)   },
        { 10,  (40,  76,  96)   },
        { 20,  (60,  96,  136)  },
        { 30,  (100, 136, 176)  },
        { 40,  (140, 176, 216)  },
        { 50,  (202, 341, 341)  },

        { 51,  (214, 344, 380)  },
        { 52,  (215, 345, 430)  },
        { 53,  (216, 346, 480)  },
        { 54,  (217, 347, 520)  },
        { 55,  (218, 348, 560)  },
        { 56,  (218, 349, 610)  },
        { 57,  (218, 350, 660)  },
        { 58,  (218, 351, 720)  },
        { 59,  (218, 352, 790)  },

        { 60,  (218, 354, 858)  },

        { 61,  (224, 360, 900)  },
        { 62,  (225, 361, 950)  },
        { 63,  (226, 362, 1000) },
        { 64,  (227, 364, 1030) },
        { 65,  (228, 366, 1050) },
        { 66,  (229, 367, 1100) },
        { 67,  (229, 368, 1140) },
        { 68,  (230, 370, 1180) },
        { 69,  (231, 372, 1250) },

        { 70,  (292, 364, 2170) },

        { 71,  (297, 366, 2143) },
        { 72,  (302, 367, 2116) },
        { 73,  (307, 368, 2089) },
        { 74,  (311, 369, 2062) },
        { 75,  (316, 370, 2035) },
        { 76,  (321, 371, 2008) },
        { 77,  (326, 373, 1981) },
        { 78,  (330, 374, 1954) },
        { 79,  (335, 375, 1927) },

        { 80,  (340, 380, 1900) },

        { 81,  (345, 382, 1900) },
        { 82,  (350, 384, 1900) },
        { 83,  (355, 386, 1900) },
        { 84,  (360, 388, 1900) },
        { 85,  (365, 390, 1900) },
        { 86,  (370, 392, 1900) },
        { 87,  (375, 394, 1900) },
        { 88,  (380, 396, 1900) },
        { 89,  (385, 398, 1900) },

        { 90,  (390, 400, 1900) },

        { 91,  (395, 402, 1988) },
        { 92,  (400, 404, 2076) },
        { 93,  (405, 406, 2164) },
        { 94,  (410, 408, 2252) },
        { 95,  (415, 410, 2340) },
        { 96,  (420, 412, 2428) },
        { 97,  (425, 414, 2516) },
        { 98,  (430, 416, 2604) },
        { 99,  (435, 418, 2692) },

        { 100, (440, 420, 2780) },
    };

    /// <summary>WHM, SCH, AST and SGE all use 115.</summary>
    private const int HealerMindJobMod = 115;

    /// <param name="level">Synced level where applicable.</param>
    /// <param name="jobId">0 uses the shared correction factor bucket.</param>
    /// <returns>The average heal, without crit or variance.</returns>
    public static int CalculateHeal(int potency, int mind, int determination, int weaponDamage, int level, uint jobId = 0)
    {
        if (potency <= 0)
            return 0;

        var (levelMain, _, levelDiv) = GetLevelMod(level);

        // f(HMP) = floor(100 * (MND - MAIN) / 304) + 100
        var fHmp = Math.Floor(100.0 * (mind - levelMain) / 304.0) + 100;

        // f(DET) = floor(140 * (DET - MAIN) / DIV) + 1000; the coefficient is 140 since 6.0.
        var fDet = Math.Floor(140.0 * (determination - levelMain) / levelDiv) + 1000;

        // f(WD) = floor(MAIN * JobMod[MND] / 1000) + WeaponDamage
        var fWd = Math.Floor((double)levelMain * HealerMindJobMod / 1000.0) + weaponDamage;

        // Maim and Mend traits: +10% at 20, +30% at 40.
        var trait = level >= 40 ? 130.0 : (level >= 20 ? 110.0 : 100.0);

        // H1 = floor(Potency * f(HMP) * f(DET) / 100 / 1000)
        // H2 = floor(H1 * f(TNC) / 1000 * f(WD) / 100 * Trait / 100), with f(TNC) = 1000 for non-tanks.
        var h1 = Math.Floor(potency * fHmp * fDet / 100.0 / 1000.0);
        var h2 = Math.Floor(h1 * 1000.0 / 1000.0 * fWd / 100.0 * trait / 100.0);

        var correctionFactor = GetCorrectionFactor(jobId);
        var corrected = (int)Math.Floor(h2 * correctionFactor);

        return corrected;
    }

    /// <summary>Without the correction factor, for calibration.</summary>
    public static int CalculateHealRaw(int potency, int mind, int determination, int weaponDamage, int level)
    {
        if (potency <= 0)
            return 0;

        var (levelMain, _, levelDiv) = GetLevelMod(level);

        var fHmp = Math.Floor(100.0 * (mind - levelMain) / 304.0) + 100;
        var fDet = Math.Floor(140.0 * (determination - levelMain) / levelDiv) + 1000;
        var fWd = Math.Floor((double)levelMain * HealerMindJobMod / 1000.0) + weaponDamage;
        var trait = level >= 40 ? 130.0 : (level >= 20 ? 110.0 : 100.0);

        var h1 = Math.Floor(potency * fHmp * fDet / 100.0 / 1000.0);
        var h2 = Math.Floor(h1 * 1000.0 / 1000.0 * fWd / 100.0 * trait / 100.0);

        return (int)h2;
    }

    /// <summary>The highest table level at or below <paramref name="level"/>; no interpolation.</summary>
    private static (int Main, int Sub, int Div) GetLevelMod(int level)
    {
        var closestLevel = 1;
        foreach (var kvp in LevelMods)
        {
            if (kvp.Key <= level && kvp.Key > closestLevel)
                closestLevel = kvp.Key;
        }

        return LevelMods[closestLevel];
    }
}
