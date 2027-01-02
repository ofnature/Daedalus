using Daedalus.Services.Cooldown;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.Healer;

public interface IHealerRotation : IRotation
{
    IPartyAnalyzer PartyAnalyzer { get; }

    ICooldownPlanner CooldownPlanner { get; }

    bool CanRaise { get; }

    bool HasInstantCast { get; }

    int CurrentMp { get; }

    int RaiseMpCost { get; }

    /// <summary>WHM Lilies, SCH Aetherflow, AST cards, SGE Addersgall.</summary>
    bool HasHealingResource { get; }

    int HealingResourceCount { get; }

    int MaxHealingResourceCount { get; }
}
