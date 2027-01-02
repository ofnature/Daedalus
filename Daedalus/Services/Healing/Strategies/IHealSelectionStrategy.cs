using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Services.Healing.Models;

namespace Daedalus.Services.Healing.Strategies;

public interface IHealSelectionStrategy
{
    string StrategyName { get; }

    (ActionDefinition? action, int healAmount, string selectionReason) SelectBestSingleHeal(
        HealSelectionContext context,
        SpellCandidateEvaluator evaluator);

    (ActionDefinition? action, int healAmount, IBattleChara? cureIIITarget, string selectionReason) SelectBestAoEHeal(
        AoEHealSelectionContext context,
        SpellCandidateEvaluator evaluator);
}
