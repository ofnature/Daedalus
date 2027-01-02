using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Services.Prediction;

namespace Daedalus.Services.Healing.Models;

public sealed record HealSelectionContext
{
    public required IPlayerCharacter Player { get; init; }

    public required IBattleChara Target { get; init; }

    public required int Mind { get; init; }

    public required int Det { get; init; }

    public required int Wd { get; init; }

    /// <summary>After pending heals.</summary>
    public required int MissingHp { get; init; }

    /// <summary>After pending heals.</summary>
    public required float HpPercent { get; init; }

    public required int LilyCount { get; init; }

    public required int BloodLilyCount { get; init; }

    public required bool IsWeaveWindow { get; init; }

    public required bool HasFreecure { get; init; }

    public required bool HasRegen { get; init; }

    /// <summary>0 when absent.</summary>
    public required float RegenRemaining { get; init; }

    public required bool IsInMpConservationMode { get; init; }

    public required LilyGenerationStrategy LilyStrategy { get; init; }

    /// <summary>Seconds.</summary>
    public required float CombatDuration { get; init; }

    public required HealingConfig Config { get; init; }

    /// <summary>Damage per second taken by the target.</summary>
    public float DamageRate { get; init; }

    public HpTrend TargetTrend { get; init; } = HpTrend.Stable;

    /// <summary>Seconds at the current damage rate.</summary>
    public float TimeToDeath { get; init; } = float.MaxValue;

    public int ShieldValue { get; init; }

    /// <summary>0 to 1.</summary>
    public float MitigationPercent { get; init; }

    public bool IsTargetInvulnerable { get; init; }

    /// <summary>Current HP plus shields.</summary>
    public uint EffectiveHp => (uint)(Target.CurrentHp + ShieldValue);

    public SurvivabilityInfo? Survivability { get; init; }
}

public sealed record AoEHealSelectionContext
{
    public required IPlayerCharacter Player { get; init; }

    public required int Mind { get; init; }

    public required int Det { get; init; }

    public required int Wd { get; init; }

    public required int AverageMissingHp { get; init; }

    /// <summary>For self-centred AoE.</summary>
    public required int InjuredCount { get; init; }

    /// <summary>A Medica regen.</summary>
    public required bool AnyHaveRegen { get; init; }

    public required bool IsWeaveWindow { get; init; }

    /// <summary>Within Cure III radius of <see cref="CureIIITarget"/>.</summary>
    public required int CureIIITargetCount { get; init; }

    /// <summary>The party member with the most injured allies nearby.</summary>
    public IBattleChara? CureIIITarget { get; init; }

    public required bool IsInMpConservationMode { get; init; }

    public required int LilyCount { get; init; }

    public required int BloodLilyCount { get; init; }

    public required LilyGenerationStrategy LilyStrategy { get; init; }

    /// <summary>Seconds.</summary>
    public required float CombatDuration { get; init; }

    public required HealingConfig Config { get; init; }

    /// <summary>Party-wide damage per second.</summary>
    public float PartyDamageRate { get; init; }

    /// <summary>Across injured members.</summary>
    public int TotalPartyShieldValue { get; init; }

    /// <summary>Across injured members, 0 to 1.</summary>
    public float AveragePartyMitigation { get; init; }

    public int MitigatedMemberCount { get; init; }
}
