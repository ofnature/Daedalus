using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Party;

public record PartyHealthMetrics(
    float AverageHpPercent,
    float LowestHpPercent,
    int InjuredCount,
    int CriticalCount
);

public interface IPartyAnalyzer
{
    /// <summary>
    /// Scored on damage intake, missing HP and tank role; null when nobody needs healing.
    /// </summary>
    IBattleChara? FindMostEndangeredMember(int healAmount = 0);

    IBattleChara? FindLowestHpMember(int healAmount = 0);

    IBattleChara? FindTank();

    /// <summary>
    /// Skips members already carrying a raise.
    /// </summary>
    IBattleChara? FindDeadMemberNeedingRaise();

    PartyHealthMetrics GetHealthMetrics();

    int CountMembersNeedingAoEHeal(int healAmount);

    /// <summary>
    /// The member to center a ground AoE heal on, or null when not worth it.
    /// </summary>
    IBattleChara? FindBestAoEHealTarget(float healRadius, int healAmount);
}
