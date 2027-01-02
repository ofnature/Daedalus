namespace Daedalus.Services.Content;

/// <summary>High-end duty: savage, extreme, ultimate, criterion or chaotic alliance.</summary>
public interface IHighEndContentService
{
    bool IsHighEndZone { get; }

    void OnTerritoryChanged(ushort territoryType);
}
