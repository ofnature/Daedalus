namespace Daedalus.Services.Content;

public interface IDutyContentService
{
    DutyContentType CurrentDuty { get; }

    /// <summary>None when auto config is off or in open world.</summary>
    EffectiveDutyProfile EffectiveProfile { get; }

    string DutyLabel { get; }

    /// <summary>TerritoryType row id, 0 in open world.</summary>
    uint CurrentTerritoryType { get; }

    /// <summary>ContentFinderCondition name, empty in open world.</summary>
    string CurrentDutyName { get; }

    void OnTerritoryChanged(ushort territoryType, bool isHighEndZone, int partyMemberCount);
}
