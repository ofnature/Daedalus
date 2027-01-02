using Daedalus.Timeline.Models;

namespace Daedalus.Timeline.Parser;

public interface ITimelineParser
{
    /// <summary>Null when nothing could be parsed.</summary>
    FightTimeline? Parse(string content, uint zoneId, string contentId, string name);
}
