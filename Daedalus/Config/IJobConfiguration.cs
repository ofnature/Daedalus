namespace Daedalus.Config;

public interface IJobConfiguration
{
    /// <summary>Display name, for example "White Mage".</summary>
    string JobName { get; }

    void ResetToDefaults();
}
