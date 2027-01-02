using System;
using Daedalus;
using Daedalus.Config;

namespace Daedalus.Services.Content;

/// <summary>Never mutates the saved configuration.</summary>
public sealed class DutyConfigurationService : IDutyConfigurationService
{
    private readonly Configuration _savedConfiguration;
    private readonly IDutyContentService _dutyContentService;

    public DutyConfigurationService(Configuration savedConfiguration, IDutyContentService dutyContentService)
    {
        _savedConfiguration = savedConfiguration;
        _dutyContentService = dutyContentService;
        RotationConfiguration = ConfigurationCopier.CreateRotationCopy(savedConfiguration);
        Refresh();
    }

    public Configuration RotationConfiguration { get; }

    /// <summary>
    /// Party target mode overlay from <c>PartyTargetingCoordinator</c>, null when no mode is active or this toon is
    /// exempt. Applied last; the bus calls <see cref="Refresh"/> when the mode changes.
    /// </summary>
    public Func<Action<TargetingConfig>?>? PartyModeOverlayProvider { get; set; }

    public void Refresh()
    {
        ConfigurationCopier.CopyOnto(RotationConfiguration, _savedConfiguration);

        if (_savedConfiguration.EnableAutoDutyConfig)
        {
            var profile = _dutyContentService.EffectiveProfile;
            if (profile != EffectiveDutyProfile.None)
                ConfigurationPresets.ApplyDutyProfile(RotationConfiguration, profile);
        }

        // Per-fight targeting override, after the duty profile so it wins.
        var raidStrategy = _savedConfiguration.Raid.GetActiveTargeting(_dutyContentService.CurrentTerritoryType);
        raidStrategy?.ApplyOnto(RotationConfiguration.Targeting);

        PartyModeOverlayProvider?.Invoke()?.Invoke(RotationConfiguration.Targeting);
    }
}
