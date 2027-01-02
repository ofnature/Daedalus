namespace Daedalus.Services.Content;

/// <summary>Builds the configuration copy rotations read, with the duty profile overlaid.</summary>
public interface IDutyConfigurationService
{
    /// <summary>Stable reference, updated in place.</summary>
    Configuration RotationConfiguration { get; }

    void Refresh();
}
