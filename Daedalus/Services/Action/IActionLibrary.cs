using System.Collections.Generic;
using Daedalus.Models.Action;

namespace Daedalus.Services.Action;

public interface IActionLibrary
{
    ActionDefinition? GetAction(uint actionId);

    IEnumerable<ActionDefinition> GetJobActions(uint jobId);

    IEnumerable<ActionDefinition> GetHealingActions(uint jobId);

    IEnumerable<ActionDefinition> GetDamageActions(uint jobId);

    IEnumerable<ActionDefinition> GetActionsAtLevel(uint jobId, byte level);

    bool HasAction(uint actionId);
}
