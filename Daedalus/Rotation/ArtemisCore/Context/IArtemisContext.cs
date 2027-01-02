using Daedalus.Rotation.ArtemisCore.Helpers;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.ArtemisCore.Context;

public interface IArtemisContext : IMeleeDpsRotationContext
{
    ArtemisInstinctTracker Instinct { get; }

    bool HasFamiliar { get; }

    /// <summary>The beast that is out (by name, else by the last Battlehorn pressed); null when none or unknown.</summary>
    Daedalus.Data.BstFamiliar? FamiliarBeast { get; }

    /// <summary>No other Battlehorn is ready to replace the familiar that is out.</summary>
    bool NoReplacementHorn => false;

    /// <summary>A Wespe sits in a ready Battlehorn other than the one out, so its Final Sting is still to come.</summary>
    bool WespeWaiting => false;

    /// <summary>A Wespe sits in a horn other than the one out, ready or not.</summary>
    bool WespeInRoster => false;

    /// <summary>The job gauge this frame; null when it could not be read, and callers fall back to inference.</summary>
    ArtemisGauge? Gauge { get; }

    ArtemisTrickPairing TrickPairing { get; }

    ArtemisDebugState Debug { get; }
}
