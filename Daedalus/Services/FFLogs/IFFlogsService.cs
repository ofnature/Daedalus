using System.Threading.Tasks;

namespace Daedalus.Services.FFLogs;

public interface IFFlogsService
{
    bool IsConfigured { get; }

    bool IsAuthenticated { get; }

    FFlogsRateLimitInfo? RateLimitInfo { get; }

    string? LastError { get; }

    /// <param name="server">Server slug, such as "gilgamesh".</param>
    /// <param name="region">NA, EU, JP or OCE.</param>
    Task<FFlogsResult<FFlogsCharacter>> GetCharacterAsync(string name, string server, string region);

    Task<FFlogsResult<FFlogsZoneRanking>> GetZoneRankingsAsync(int characterId, int zoneId);

    Task<FFlogsResult<FFlogsParseRecord[]>> GetEncounterParsesAsync(int characterId, int encounterId);

    /// <summary>Percentile 0 to 100, from cached ranking data.</summary>
    float EstimatePercentile(int encounterId, uint jobId, float dps);

    FFlogsParseComparison? GenerateComparison(int encounterId, float localDps, float gcdUptime, float cooldownEfficiency);

    /// <summary>Refreshes cached data for the bound character.</summary>
    Task RefreshCacheAsync();

    void ClearCache();

    Task<bool> TestConnectionAsync();
}
