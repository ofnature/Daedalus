using Daedalus.Services.Party;
using Daedalus.Services.Tank;

namespace Daedalus.Rotation.Common;

public interface ITankRotationContext : IRotationContext
{
    IEnmityService EnmityService { get; }

    ITankCooldownService TankCooldownService { get; }

    /// <summary>Null when party coordination is disabled or unavailable.</summary>
    IPartyCoordinationService? PartyCoordinationService { get; }

    /// <summary>Player has the highest enmity on the target.</summary>
    bool IsMainTank { get; }

    bool HasTankStance { get; }

    /// <summary>0 = no combo, 1 to 3 = combo position.</summary>
    int ComboStep { get; }

    uint LastComboAction { get; }

    /// <summary>Seconds until the combo breaks.</summary>
    float ComboTimeRemaining { get; }
}
