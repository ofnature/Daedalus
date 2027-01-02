using System;
using Daedalus.Config;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;

namespace Daedalus.Services.Tank;

public sealed class TankCooldownService : ITankCooldownService
{
    private readonly TankConfig _config;
    private readonly ITimelineService? _timelineService;

    private float _currentHpPercent;
    private float _currentDamageRate;
    private float _recentDamagePeak;
    private DateTime _lastPeakTime = DateTime.MinValue;

    // Opened by the incoming tank right before Provoking, so it takes the first hits mitigated.
    private DateTime _swapMitigationUntil = DateTime.MinValue;
    private const double SwapMitigationWindowSeconds = 6.0;

    public TankCooldownService(TankConfig config, ITimelineService? timelineService = null)
    {
        _config = config;
        _timelineService = timelineService;
    }

    /// <inheritdoc />
    public void Update(float hpPercent, float incomingDamageRate)
    {
        _currentHpPercent = hpPercent;
        _currentDamageRate = incomingDamageRate;

        // Drop a peak older than 10 s.
        if ((DateTime.UtcNow - _lastPeakTime).TotalSeconds > 10)
        {
            _recentDamagePeak = 0f;
            _lastPeakTime = DateTime.UtcNow;
        }

        if (incomingDamageRate > _recentDamagePeak)
        {
            _recentDamagePeak = incomingDamageRate;
            _lastPeakTime = DateTime.UtcNow;
        }
    }

    /// <inheritdoc />
    public bool ShouldUseMitigation(float hpPercent, float incomingDamageRate, bool hasActiveMitigation)
    {
        if (!_config.EnableMitigation)
            return false;

        // Coordinated swap: mitigate ahead of the aggro flip, even at full HP.
        if (ShouldUseSwapMitigation())
            return true;

        // The fight calls the long cooldowns itself: none is spent on damage already taken
        if (Daedalus.Services.Combat.FightTankbusterHint.CooldownsOnCall)
            return false;

        if (hasActiveMitigation && hpPercent > 0.30f)
            return false;

        if (hpPercent < _config.MitigationThreshold)
            return true;

        if (incomingDamageRate > 500f && hpPercent < 0.85f)
            return true;

        return false;
    }

    /// <inheritdoc />
    public bool ShouldUseMajorCooldown(float hpPercent, float incomingDamageRate)
    {
        if (!_config.EnableMitigation)
            return false;

        // The fight calls the long cooldowns itself: none is spent on damage already taken
        if (Daedalus.Services.Combat.FightTankbusterHint.CooldownsOnCall)
            return false;

        if (incomingDamageRate > 1000f || hpPercent < 0.40f)
            return true;

        if (_config.UseRampartOnCooldown && incomingDamageRate > 200f)
            return true;

        // ShouldHoldCooldowns means the buster is within 8 s at confidence 0.8 or more.
        if (_timelineService is { IsActive: true } &&
            _timelineService.NextTankBuster?.ShouldHoldCooldowns == true)
            return true;

        return false;
    }

    /// <inheritdoc />
    public bool ShouldUseShortCooldown(float hpPercent, int gaugeValue, int minGauge)
    {
        if (!_config.EnableMitigation)
            return false;

        if (gaugeValue < minGauge)
            return false;

        if (hpPercent < _config.MitigationThreshold && gaugeValue >= _config.SheltronMinGauge)
            return true;

        if (gaugeValue >= 100 && hpPercent < 0.90f)
            return true;

        return false;
    }

    /// <inheritdoc />
    public void RequestSwapMitigation()
        => _swapMitigationUntil = DateTime.UtcNow.AddSeconds(SwapMitigationWindowSeconds);

    /// <inheritdoc />
    public bool ShouldUseSwapMitigation()
        => _config.EnableMitigation && DateTime.UtcNow < _swapMitigationUntil;
}
