using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;

namespace Daedalus.Services.Healing;

public interface IHealingSpellSelector
{
    SpellSelectionDebug? LastSelection { get; }

    /// <summary>Tiered priority: oGCDs, then Lily heals, then Regen, then GCD heals.</summary>
    (ActionDefinition? action, int healAmount) SelectBestSingleHeal(
        IPlayerCharacter player,
        IBattleChara target,
        bool isWeaveWindow,
        bool hasFreecure = false,
        bool hasRegen = false,
        float regenRemaining = 0f,
        bool isInMpConservationMode = false);

    /// <param name="partyDamageRate">Party-wide damage per second, for damage-aware lily selection.</param>
    (ActionDefinition? action, int healAmount, IBattleChara? cureIIITarget) SelectBestAoEHeal(
        IPlayerCharacter player,
        int averageMissingHp,
        int injuredCount,
        bool anyHaveRegen,
        bool isWeaveWindow,
        int cureIIITargetCount = 0,
        IBattleChara? cureIIITarget = null,
        bool isInMpConservationMode = false,
        float partyDamageRate = 0f);
}
