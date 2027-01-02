using Daedalus.Services.Positional;

namespace Daedalus.Services.Positional.Navigation;

public enum PositionalAnticipationReason
{
    ComboSetup,
    MeikyoSen,
}

/// <summary>Positional requirement predicted about one GCD ahead of the finisher.</summary>
public readonly record struct PositionalAnticipation(
    PositionalType Required,
    uint UpcomingFinisherActionId,
    PositionalAnticipationReason Reason);

public readonly record struct PositionalAnticipationContext(
    uint LastComboAction,
    int PlayerLevel,
    bool HasTrueNorth,
    bool TargetHasPositionalImmunity,
    bool IsAtRear,
    bool IsAtFlank,
    bool HasMeikyoShisui = false,
    bool HasGetsuSen = false,
    bool HasKaSen = false,
    bool HasSetsuSen = false,
    bool SuppressMeikyoAnticipation = false,
    bool HasFugetsu = false,
    float FugetsuRemainingSeconds = 0f,
    bool HasFuka = false,
    float FukaRemainingSeconds = 0f,
    int Kazematoi = 0);

public interface IPositionalAnticipationProvider
{
    PositionalAnticipation? GetAnticipatedPositional(in PositionalAnticipationContext context);
}
