using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.HermesCore.Abilities;

/// <summary>
/// Ninja abilities pushed through the scheduler. Mudras, ninjutsu and Ten Chi Jin bypass it and go
/// through raw ActionManager, because UseAction rejects the replacement ids the ninjutsu chain produces.
/// </summary>
public static class HermesAbilities
{
    public static readonly AbilityBehavior SpinningEdge = new() { Action = NINActions.SpinningEdge };
    public static readonly AbilityBehavior GustSlash = new() { Action = NINActions.GustSlash };
    public static readonly AbilityBehavior AeolianEdge = new() { Action = NINActions.AeolianEdge };
    public static readonly AbilityBehavior ArmorCrush = new() { Action = NINActions.ArmorCrush };

    public static readonly AbilityBehavior ThrowingDagger = new() { Action = NINActions.ThrowingDagger };

    public static readonly AbilityBehavior DeathBlossom = new() { Action = NINActions.DeathBlossom, Toggle = cfg => cfg.Ninja.EnableAoERotation };
    public static readonly AbilityBehavior HakkeMujinsatsu = new() { Action = NINActions.HakkeMujinsatsu, Toggle = cfg => cfg.Ninja.EnableAoERotation };

    public static readonly AbilityBehavior ForkedRaiju = new() { Action = NINActions.ForkedRaiju, Toggle = cfg => cfg.Ninja.EnableRaiju };
    public static readonly AbilityBehavior FleetingRaiju = new() { Action = NINActions.FleetingRaiju, Toggle = cfg => cfg.Ninja.EnableRaiju };
    public static readonly AbilityBehavior PhantomKamaitachi = new() { Action = NINActions.PhantomKamaitachi, Toggle = cfg => cfg.Ninja.EnablePhantomKamaitachi };

    public static readonly AbilityBehavior Bhavacakra = new() { Action = NINActions.Bhavacakra, Toggle = cfg => cfg.Ninja.EnableBhavacakra };
    public static readonly AbilityBehavior HellfrogMedium = new() { Action = NINActions.HellfrogMedium, Toggle = cfg => cfg.Ninja.EnableHellfrogMedium };
    public static readonly AbilityBehavior ZeshoMeppo = new() { Action = NINActions.ZeshoMeppo, Toggle = cfg => cfg.Ninja.EnableBhavacakra };
    public static readonly AbilityBehavior DeathfrogMedium = new() { Action = NINActions.DeathfrogMedium, Toggle = cfg => cfg.Ninja.EnableHellfrogMedium };

    public static readonly AbilityBehavior DreamWithinADream = new() { Action = NINActions.DreamWithinADream, Toggle = cfg => cfg.Ninja.EnableDreamWithinADream };
    public static readonly AbilityBehavior Assassinate = new() { Action = NINActions.Assassinate, Toggle = cfg => cfg.Ninja.EnableDreamWithinADream };

    public static readonly AbilityBehavior KunaisBane = new() { Action = NINActions.KunaisBane, Toggle = cfg => cfg.Ninja.EnableKunaisBane };
    public static readonly AbilityBehavior TrickAttack = new() { Action = NINActions.TrickAttack, Toggle = cfg => cfg.Ninja.EnableKunaisBane };
    public static readonly AbilityBehavior TenriJindo = new() { Action = NINActions.TenriJindo, Toggle = cfg => cfg.Ninja.EnableTenriJindo };
    public static readonly AbilityBehavior Mug = new() { Action = NINActions.Mug, Toggle = cfg => cfg.Ninja.EnableMug };
    public static readonly AbilityBehavior Dokumori = new() { Action = NINActions.Dokumori, Toggle = cfg => cfg.Ninja.EnableMug };
    public static readonly AbilityBehavior Kassatsu = new() { Action = NINActions.Kassatsu, Toggle = cfg => cfg.Ninja.EnableKassatsu };
    public static readonly AbilityBehavior TenChiJin = new() { Action = NINActions.TenChiJin, Toggle = cfg => cfg.Ninja.EnableTenChiJin };
    public static readonly AbilityBehavior Bunshin = new() { Action = NINActions.Bunshin, Toggle = cfg => cfg.Ninja.EnableBunshin };
    public static readonly AbilityBehavior Meisui = new() { Action = NINActions.Meisui, Toggle = cfg => cfg.Ninja.EnableMeisui };

    public static readonly AbilityBehavior TrueNorth = new() { Action = RoleActions.TrueNorth, Toggle = cfg => cfg.MeleeShared.EnableTrueNorth };
    public static readonly AbilityBehavior SecondWind = new() { Action = RoleActions.SecondWind, Toggle = cfg => cfg.MeleeShared.EnableSecondWind };
    public static readonly AbilityBehavior Bloodbath = new() { Action = RoleActions.Bloodbath, Toggle = cfg => cfg.MeleeShared.EnableBloodbath };
    public static readonly AbilityBehavior Feint = new() { Action = RoleActions.Feint, Toggle = cfg => cfg.Ninja.EnableFeint };
}
