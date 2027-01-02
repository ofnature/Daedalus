using System;

namespace Daedalus.Config;

/// <summary>FFLogs API settings. Users register their own API client at https://www.fflogs.com/api/clients/.</summary>
public sealed class FFlogsConfig
{
    public string ClientId { get; set; } = "";

    public string ClientSecret { get; set; } = "";

    public string CharacterName { get; set; } = "";

    /// <summary>For example "gilgamesh".</summary>
    public string ServerSlug { get; set; } = "";

    /// <summary>NA, EU, JP or OCE.</summary>
    public string Region { get; set; } = "NA";

    /// <summary>FFLogs character id saved after the first successful lookup.</summary>
    public int? CachedCharacterId { get; set; }

    public bool EnableAutoComparison { get; set; } = true;

    public bool ShowInFightSummary { get; set; } = true;

    private int _cacheExpiryMinutes = 60;
    public int CacheExpiryMinutes
    {
        get => _cacheExpiryMinutes;
        set => _cacheExpiryMinutes = Math.Clamp(value, 15, 240);
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);

    public bool HasCharacterBinding => !string.IsNullOrWhiteSpace(CharacterName) && !string.IsNullOrWhiteSpace(ServerSlug);
}
