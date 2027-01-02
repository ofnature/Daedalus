namespace Daedalus.Services.Resource;

/// <summary>MP forecasting from regen and the expenditures recorded through <see cref="RecordMpExpenditure"/>.</summary>
public interface IMpForecastService
{
    int CurrentMp { get; }

    /// <summary>0 to 1.</summary>
    float MpPercent { get; }

    int MaxMp { get; }

    /// <summary>Seconds until MP falls to reserveMp; float.MaxValue when not losing MP.</summary>
    float SecondsUntilOom(int reserveMp = 2400);

    /// <summary>float.MaxValue when not projected to reach the threshold.</summary>
    float GetTimeUntilMpBelowThreshold(int thresholdMp);

    /// <summary>Per second, natural regen plus Lucid Dreaming.</summary>
    float GetMpRegenRate();

    /// <summary>Per second, from recorded expenditures.</summary>
    float GetMpConsumptionRate();

    /// <summary>Regen minus consumption; positive when gaining.</summary>
    float GetNetMpRate();

    bool IsLucidDreamingActive { get; }

    /// <summary>Low MP and falling, with hysteresis.</summary>
    bool IsInConservationMode { get; }

    void RecordMpExpenditure(int mpCost);

    /// <summary>Call once per frame.</summary>
    void Update(int currentMp, int maxMp, bool hasLucidDreaming);

    /// <summary>Counts whole regen ticks only; clamped to 0..MaxMp.</summary>
    int PredictMpAtTime(float secondsFromNow);

    bool CanAffordSpellIn(int mpCost, float castTime);
}
