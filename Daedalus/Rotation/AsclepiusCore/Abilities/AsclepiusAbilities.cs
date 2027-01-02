using Daedalus.Data;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AsclepiusCore.Abilities;

/// <summary>
/// Sage abilities pushed through the scheduler. Eukrasia is dispatched directly in <c>ShieldHealingHandler</c>,
/// because the scheduler's queue gating cannot fire it right after a GCD cast.
/// </summary>
public static class AsclepiusAbilities
{
    public static readonly AbilityBehavior Egeiro = new()
    {
        Action = RoleActions.Egeiro,
        Toggle = cfg => cfg.Resurrection.EnableRaise,
    };

    public static readonly AbilityBehavior Swiftcast = new()
    {
        Action = RoleActions.Swiftcast,
        Toggle = cfg => cfg.Resurrection.EnableRaise,
    };

    /// <summary>Swiftcast for an emergency GCD heal, not gated on the raise toggle.</summary>
    public static readonly AbilityBehavior SwiftcastHeal = new()
    {
        Action = RoleActions.Swiftcast,
    };

    public static readonly AbilityBehavior Esuna = new()
    {
        Action = RoleActions.Esuna,
        Toggle = cfg => cfg.RoleActions.EnableEsuna,
    };

    public static readonly AbilityBehavior LucidDreaming = new()
    {
        Action = RoleActions.LucidDreaming,
        Toggle = cfg => cfg.HealerShared.EnableLucidDreaming,
    };

    public static readonly AbilityBehavior Druochole = new() { Action = SGEActions.Druochole };
    public static readonly AbilityBehavior Taurochole = new() { Action = SGEActions.Taurochole };
    public static readonly AbilityBehavior Ixochole = new() { Action = SGEActions.Ixochole };
    public static readonly AbilityBehavior Kerachole = new() { Action = SGEActions.Kerachole };
    public static readonly AbilityBehavior PhysisII = new() { Action = SGEActions.PhysisII };
    public static readonly AbilityBehavior Holos = new() { Action = SGEActions.Holos };
    public static readonly AbilityBehavior Haima = new() { Action = SGEActions.Haima };
    public static readonly AbilityBehavior Panhaima = new() { Action = SGEActions.Panhaima };
    public static readonly AbilityBehavior Pepsis = new() { Action = SGEActions.Pepsis };
    public static readonly AbilityBehavior Rhizomata = new() { Action = SGEActions.Rhizomata };
    public static readonly AbilityBehavior Krasis = new() { Action = SGEActions.Krasis };
    public static readonly AbilityBehavior Zoe = new() { Action = SGEActions.Zoe };
    public static readonly AbilityBehavior Pneuma = new() { Action = SGEActions.Pneuma };
    public static readonly AbilityBehavior Prognosis = new() { Action = SGEActions.Prognosis };
    public static readonly AbilityBehavior Diagnosis = new() { Action = SGEActions.Diagnosis };
    public static readonly AbilityBehavior EukrasianPrognosis = new() { Action = SGEActions.EukrasianPrognosis };
    public static readonly AbilityBehavior EukrasianPrognosisII = new() { Action = SGEActions.EukrasianPrognosisII };
    public static readonly AbilityBehavior EukrasianDiagnosis = new() { Action = SGEActions.EukrasianDiagnosis };

    public static readonly AbilityBehavior Kardia = new() { Action = SGEActions.Kardia };
    public static readonly AbilityBehavior Soteria = new() { Action = SGEActions.Soteria };
    public static readonly AbilityBehavior Philosophia = new() { Action = SGEActions.Philosophia };

    public static readonly AbilityBehavior TaurocholeDefensive = new() { Action = SGEActions.Taurochole };
    public static readonly AbilityBehavior PanhaimaDefensive = new() { Action = SGEActions.Panhaima };

    public static readonly AbilityBehavior Dosis = new() { Action = SGEActions.Dosis };
    public static readonly AbilityBehavior DosisII = new() { Action = SGEActions.DosisII };
    public static readonly AbilityBehavior DosisIII = new() { Action = SGEActions.DosisIII };
    public static readonly AbilityBehavior EukrasianDosis = new() { Action = SGEActions.EukrasianDosis };
    public static readonly AbilityBehavior EukrasianDosisII = new() { Action = SGEActions.EukrasianDosisII };
    public static readonly AbilityBehavior EukrasianDosisIII = new() { Action = SGEActions.EukrasianDosisIII };
    private static readonly ChargeHoldPolicy PhlegmaBurstHold = ChargeHoldPolicy.HoldOneForBurst(
        ctx => ctx is IAsclepiusContext sge && AsclepiusPhlegmaHelper.IsBurstWindowActive(sge));

    public static readonly AbilityBehavior Phlegma = new()
    {
        Action = SGEActions.Phlegma,
        Toggle = cfg => cfg.Sage.EnablePhlegma,
        ChargeSource = SGEActions.Phlegma.ActionId,
        ChargeHold = PhlegmaBurstHold,
    };

    public static readonly AbilityBehavior PhlegmaII = new()
    {
        Action = SGEActions.PhlegmaII,
        Toggle = cfg => cfg.Sage.EnablePhlegma,
        ChargeSource = SGEActions.PhlegmaII.ActionId,
        ChargeHold = PhlegmaBurstHold,
    };

    public static readonly AbilityBehavior PhlegmaIII = new()
    {
        Action = SGEActions.PhlegmaIII,
        Toggle = cfg => cfg.Sage.EnablePhlegma,
        ChargeSource = SGEActions.PhlegmaIII.ActionId,
        ChargeHold = PhlegmaBurstHold,
    };
    public static readonly AbilityBehavior Toxikon = new() { Action = SGEActions.Toxikon };
    public static readonly AbilityBehavior ToxikonII = new() { Action = SGEActions.ToxikonII };
    public static readonly AbilityBehavior Psyche = new() { Action = SGEActions.Psyche };
    public static readonly AbilityBehavior Dyskrasia = new() { Action = SGEActions.Dyskrasia };
    public static readonly AbilityBehavior DyskrasiaII = new() { Action = SGEActions.DyskrasiaII };
    public static readonly AbilityBehavior EukrasianDyskrasia = new() { Action = SGEActions.EukrasianDyskrasia };
}
