using System;
using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;
using Daedalus.Models.Action;

namespace Daedalus.Services.Action;

public sealed class ActionLibraryService : IActionLibrary
{
    private readonly Dictionary<uint, ActionDefinition> _actionsByIdCache = new(256);
    private readonly Dictionary<uint, List<ActionDefinition>> _actionsByJob = new();

    public ActionLibraryService()
    {
        RegisterWhiteMageActions();
        RegisterScholarActions();
        RegisterAstrologianActions();
        RegisterSageActions();
        RegisterWarriorActions();
        RegisterPaladinActions();
        RegisterDarkKnightActions();
        RegisterGunbreakerActions();
        RegisterMonkActions();
        RegisterDragoonActions();
        RegisterNinjaActions();
        RegisterSamuraiActions();
        RegisterReaperActions();
        RegisterViperActions();
        RegisterBardActions();
        RegisterMachinistActions();
        RegisterDancerActions();
        RegisterBlackMageActions();
        RegisterSummonerActions();
        RegisterRedMageActions();
        RegisterPictomancerActions();
    }

    public ActionDefinition? GetAction(uint actionId)
    {
        return _actionsByIdCache.TryGetValue(actionId, out var action) ? action : null;
    }

    public IEnumerable<ActionDefinition> GetJobActions(uint jobId)
    {
        return _actionsByJob.TryGetValue(jobId, out var actions) ? actions : Enumerable.Empty<ActionDefinition>();
    }

    public IEnumerable<ActionDefinition> GetHealingActions(uint jobId)
    {
        return GetJobActions(jobId).Where(a => a.IsHeal);
    }

    public IEnumerable<ActionDefinition> GetDamageActions(uint jobId)
    {
        return GetJobActions(jobId).Where(a => a.IsDamage);
    }

    public IEnumerable<ActionDefinition> GetActionsAtLevel(uint jobId, byte level)
    {
        return GetJobActions(jobId).Where(a => a.MinLevel <= level);
    }

    public bool HasAction(uint actionId)
    {
        return _actionsByIdCache.ContainsKey(actionId);
    }

    private void RegisterAction(uint jobId, ActionDefinition action)
    {
        _actionsByIdCache[action.ActionId] = action;

        if (!_actionsByJob.TryGetValue(jobId, out var jobActions))
        {
            jobActions = new List<ActionDefinition>(32);
            _actionsByJob[jobId] = jobActions;
        }
        jobActions.Add(action);
    }

    private void RegisterActions(uint jobId, params ActionDefinition[] actions)
    {
        foreach (var action in actions)
        {
            RegisterAction(jobId, action);
        }
    }

    private void RegisterWhiteMageActions()
    {
        const uint whmJobId = JobRegistry.WhiteMage;
        const uint cnjJobId = JobRegistry.Conjurer;

        RegisterActions(whmJobId,
            WHMActions.Cure,
            WHMActions.CureII,
            WHMActions.CureIII,
            WHMActions.Regen,
            WHMActions.Medica,
            WHMActions.MedicaII,
            WHMActions.MedicaIII,
            WHMActions.AfflatusSolace,
            WHMActions.AfflatusRapture);

        RegisterActions(whmJobId,
            WHMActions.Tetragrammaton,
            WHMActions.Benediction,
            WHMActions.Assize,
            WHMActions.Asylum);

        RegisterActions(whmJobId,
            WHMActions.Stone,
            WHMActions.StoneII,
            WHMActions.StoneIII,
            WHMActions.StoneIV,
            WHMActions.Glare,
            WHMActions.GlareIII,
            WHMActions.GlareIV,
            WHMActions.Holy,
            WHMActions.HolyIII,
            WHMActions.AfflatusMisery);

        RegisterActions(whmJobId,
            WHMActions.Aero,
            WHMActions.AeroII,
            WHMActions.Dia);

        RegisterActions(whmJobId,
            WHMActions.DivineBenison,
            WHMActions.Aquaveil,
            WHMActions.Temperance,
            WHMActions.LiturgyOfTheBell,
            WHMActions.PlenaryIndulgence,
            WHMActions.DivineCaress);

        RegisterActions(whmJobId,
            WHMActions.PresenceOfMind,
            WHMActions.ThinAir);

        RegisterActions(whmJobId,
            RoleActions.Esuna,
            RoleActions.Raise,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Surecast,
            RoleActions.Rescue);

        RegisterActions(cnjJobId,
            WHMActions.Cure,
            WHMActions.Stone,
            WHMActions.Aero,
            WHMActions.Medica,
            RoleActions.Raise,
            RoleActions.Esuna);
    }

    private void RegisterScholarActions()
    {
        const uint schJobId = JobRegistry.Scholar;
        const uint acnJobId = JobRegistry.Arcanist;

        RegisterActions(schJobId,
            SCHActions.Physick,
            SCHActions.Adloquium,
            SCHActions.Manifestation,
            SCHActions.Succor,
            SCHActions.Concitation,
            SCHActions.Accession);

        RegisterActions(schJobId,
            SCHActions.Ruin,
            SCHActions.RuinII,
            SCHActions.Broil,
            SCHActions.BroilII,
            SCHActions.BroilIII,
            SCHActions.BroilIV,
            SCHActions.ArtOfWar,
            SCHActions.ArtOfWarII);

        RegisterActions(schJobId,
            SCHActions.Bio,
            SCHActions.BioII,
            SCHActions.Biolysis);

        RegisterActions(schJobId,
            SCHActions.Lustrate,
            SCHActions.Indomitability,
            SCHActions.Excogitation,
            SCHActions.SacredSoil,
            SCHActions.Protraction);

        RegisterActions(schJobId,
            SCHActions.Aetherflow,
            SCHActions.EnergyDrain,
            SCHActions.Recitation,
            SCHActions.EmergencyTactics,
            SCHActions.DeploymentTactics,
            SCHActions.Dissipation,
            SCHActions.ChainStratagem,
            SCHActions.Expedient,
            SCHActions.BanefulImpaction);

        RegisterActions(schJobId,
            SCHActions.SummonEos,
            SCHActions.WhisperingDawn,
            SCHActions.FeyIllumination,
            SCHActions.FeyBlessing,
            SCHActions.Aetherpact,
            SCHActions.FeyUnion,
            SCHActions.DissolveUnion,
            SCHActions.SummonSeraph,
            SCHActions.Consolation,
            SCHActions.Seraphism);

        RegisterActions(schJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Surecast,
            RoleActions.Rescue,
            RoleActions.Esuna,
            RoleActions.Resurrection);

        RegisterActions(acnJobId,
            SCHActions.Physick,
            SCHActions.Ruin,
            SCHActions.Bio,
            SCHActions.Succor,
            RoleActions.Resurrection,
            RoleActions.Esuna);
    }

    private void RegisterAstrologianActions()
    {
        const uint astJobId = JobRegistry.Astrologian;

        RegisterActions(astJobId,
            ASTActions.Benefic,
            ASTActions.BeneficII,
            ASTActions.AspectedBenefic,
            ASTActions.Helios,
            ASTActions.AspectedHelios,
            ASTActions.HeliosConjunction);

        RegisterActions(astJobId,
            ASTActions.Malefic,
            ASTActions.MaleficII,
            ASTActions.MaleficIII,
            ASTActions.MaleficIV,
            ASTActions.FallMalefic,
            ASTActions.Gravity,
            ASTActions.GravityII);

        RegisterActions(astJobId,
            ASTActions.Combust,
            ASTActions.CombustII,
            ASTActions.CombustIII);

        RegisterActions(astJobId,
            ASTActions.EssentialDignity,
            ASTActions.CelestialIntersection,
            ASTActions.CelestialOpposition,
            ASTActions.Exaltation,
            ASTActions.Horoscope,
            ASTActions.HoroscopeEnd,
            ASTActions.Macrocosmos,
            ASTActions.Microcosmos,
            ASTActions.EarthlyStar,
            ASTActions.StellarDetonation);

        RegisterActions(astJobId,
            ASTActions.AstralDraw,
            ASTActions.UmbralDraw,
            ASTActions.PlayI,
            ASTActions.PlayII,
            ASTActions.TheBalance,
            ASTActions.TheSpear,
            ASTActions.TheBole,
            ASTActions.TheArrow,
            ASTActions.TheEwer,
            ASTActions.TheSpire,
            ASTActions.PlayIII,
            ASTActions.MinorArcana,
            ASTActions.LadyOfCrowns,
            ASTActions.LordOfCrowns);

        RegisterActions(astJobId,
            ASTActions.Astrodyne,
            ASTActions.Divination,
            ASTActions.Oracle,
            ASTActions.Lightspeed,
            ASTActions.Synastry,
            ASTActions.NeutralSect,
            ASTActions.CollectiveUnconscious,
            ASTActions.SunSign);

        RegisterActions(astJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Surecast,
            RoleActions.Rescue,
            RoleActions.Esuna,
            RoleActions.Ascend);
    }

    private void RegisterSageActions()
    {
        const uint sgeJobId = JobRegistry.Sage;

        RegisterActions(sgeJobId,
            SGEActions.Diagnosis,
            SGEActions.Prognosis,
            SGEActions.EukrasianDiagnosis,
            SGEActions.EukrasianPrognosis,
            SGEActions.EukrasianPrognosisII,
            SGEActions.Pneuma);

        RegisterActions(sgeJobId,
            SGEActions.Dosis,
            SGEActions.DosisII,
            SGEActions.DosisIII,
            SGEActions.Dyskrasia,
            SGEActions.DyskrasiaII,
            SGEActions.Toxikon,
            SGEActions.ToxikonII,
            SGEActions.Phlegma,
            SGEActions.PhlegmaII,
            SGEActions.PhlegmaIII);

        RegisterActions(sgeJobId,
            SGEActions.EukrasianDosis,
            SGEActions.EukrasianDosisII,
            SGEActions.EukrasianDosisIII,
            SGEActions.EukrasianDyskrasia);

        RegisterActions(sgeJobId,
            SGEActions.Druochole,
            SGEActions.Taurochole,
            SGEActions.Ixochole,
            SGEActions.Kerachole,
            SGEActions.PhysisII,
            SGEActions.Holos,
            SGEActions.Pepsis,
            SGEActions.Rhizomata,
            SGEActions.Haima,
            SGEActions.Panhaima);

        RegisterActions(sgeJobId,
            SGEActions.Kardia,
            SGEActions.Soteria,
            SGEActions.Eukrasia,
            SGEActions.Krasis,
            SGEActions.Zoe,
            SGEActions.Philosophia,
            SGEActions.Psyche,
            SGEActions.Icarus);

        RegisterActions(sgeJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Surecast,
            RoleActions.Rescue,
            RoleActions.Esuna,
            RoleActions.Egeiro);
    }

    private void RegisterWarriorActions()
    {
        const uint warJobId = JobRegistry.Warrior;
        const uint mrdJobId = JobRegistry.Marauder;

        RegisterActions(warJobId,
            WARActions.HeavySwing,
            WARActions.Maim,
            WARActions.StormsPath,
            WARActions.StormsEye,
            WARActions.Overpower,
            WARActions.MythrilTempest);

        RegisterActions(warJobId,
            WARActions.InnerBeast,
            WARActions.FellCleave,
            WARActions.InnerChaos,
            WARActions.SteelCyclone,
            WARActions.Decimate,
            WARActions.ChaoticCyclone,
            WARActions.PrimalRend,
            WARActions.PrimalRuination);

        RegisterActions(warJobId,
            WARActions.Tomahawk,
            WARActions.Upheaval,
            WARActions.Orogeny,
            WARActions.Onslaught,
            WARActions.Berserk,
            WARActions.InnerRelease,
            WARActions.Infuriate);

        RegisterActions(warJobId,
            WARActions.Defiance,
            WARActions.Holmgang,
            WARActions.Vengeance,
            WARActions.Damnation,
            WARActions.RawIntuition,
            WARActions.Bloodwhetting,
            WARActions.ThrillOfBattle,
            WARActions.Equilibrium,
            WARActions.ShakeItOff,
            WARActions.NascentFlash);

        RegisterActions(warJobId,
            RoleActions.Rampart,
            RoleActions.Reprisal,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.ArmsLength,
            RoleActions.LowBlow,
            RoleActions.Interject);

        RegisterActions(mrdJobId,
            WARActions.HeavySwing,
            WARActions.Maim,
            WARActions.Overpower,
            WARActions.Tomahawk,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.Rampart);
    }

    private void RegisterPaladinActions()
    {
        const uint pldJobId = JobRegistry.Paladin;
        const uint glaJobId = JobRegistry.Gladiator;

        RegisterActions(pldJobId,
            PLDActions.FastBlade,
            PLDActions.RiotBlade,
            PLDActions.RoyalAuthority,
            PLDActions.RageOfHalone,
            PLDActions.GoringBlade,
            PLDActions.BladeOfHonor,
            PLDActions.Atonement,
            PLDActions.Supplication,
            PLDActions.Sepulchre,
            PLDActions.TotalEclipse,
            PLDActions.Prominence);

        RegisterActions(pldJobId,
            PLDActions.HolySpirit,
            PLDActions.HolyCircle,
            PLDActions.Confiteor,
            PLDActions.BladeOfFaith,
            PLDActions.BladeOfTruth,
            PLDActions.BladeOfValor);

        RegisterActions(pldJobId,
            PLDActions.CircleOfScorn,
            PLDActions.Expiacion,
            PLDActions.SpiritsWithin,
            PLDActions.Intervene,
            PLDActions.FightOrFlight,
            PLDActions.Requiescat);

        RegisterActions(pldJobId,
            PLDActions.IronWill,
            PLDActions.Sheltron,
            PLDActions.HolySheltron,
            PLDActions.Sentinel,
            PLDActions.Guardian,
            PLDActions.Bulwark,
            PLDActions.HallowedGround,
            PLDActions.DivineVeil,
            PLDActions.PassageOfArms,
            PLDActions.Cover,
            PLDActions.Clemency);

        RegisterActions(pldJobId,
            RoleActions.Rampart,
            RoleActions.Reprisal,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.ArmsLength,
            RoleActions.LowBlow,
            RoleActions.Interject,
            PLDActions.ShieldLob);

        RegisterActions(glaJobId,
            PLDActions.FastBlade,
            PLDActions.RiotBlade,
            PLDActions.TotalEclipse,
            PLDActions.ShieldLob,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.Rampart);
    }

    private void RegisterDarkKnightActions()
    {
        const uint drkJobId = JobRegistry.DarkKnight;

        RegisterActions(drkJobId,
            DRKActions.HardSlash,
            DRKActions.SyphonStrike,
            DRKActions.Souleater,
            DRKActions.Unleash,
            DRKActions.StalwartSoul);

        RegisterActions(drkJobId,
            DRKActions.Bloodspiller,
            DRKActions.Quietus,
            DRKActions.ScarletDelirium,
            DRKActions.Comeuppance,
            DRKActions.Torcleaver,
            DRKActions.Disesteem);

        RegisterActions(drkJobId,
            DRKActions.EdgeOfDarkness,
            DRKActions.EdgeOfShadow,
            DRKActions.FloodOfDarkness,
            DRKActions.FloodOfShadow,
            DRKActions.Shadowbringer,
            DRKActions.CarveAndSpit,
            DRKActions.AbyssalDrain,
            DRKActions.SaltedEarth,
            DRKActions.SaltAndDarkness,
            DRKActions.Plunge,
            DRKActions.Shadowstride);

        RegisterActions(drkJobId,
            DRKActions.BloodWeapon,
            DRKActions.Delirium,
            DRKActions.LivingShadow,
            DRKActions.Grit,
            DRKActions.TheBlackestNight,
            DRKActions.LivingDead,
            DRKActions.ShadowWall,
            DRKActions.ShadowedVigil,
            DRKActions.DarkMind,
            DRKActions.DarkMissionary,
            DRKActions.Oblation,
            DRKActions.Unmend);

        RegisterActions(drkJobId,
            RoleActions.Rampart,
            RoleActions.Reprisal,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.ArmsLength,
            RoleActions.LowBlow,
            RoleActions.Interject);
    }

    private void RegisterGunbreakerActions()
    {
        const uint gnbJobId = JobRegistry.Gunbreaker;

        RegisterActions(gnbJobId,
            GNBActions.KeenEdge,
            GNBActions.BrutalShell,
            GNBActions.SolidBarrel,
            GNBActions.DemonSlice,
            GNBActions.DemonSlaughter);

        RegisterActions(gnbJobId,
            GNBActions.GnashingFang,
            GNBActions.SavageClaw,
            GNBActions.WickedTalon,
            GNBActions.Continuation,
            GNBActions.JugularRip,
            GNBActions.AbdomenTear,
            GNBActions.EyeGouge,
            GNBActions.Hypervelocity);

        RegisterActions(gnbJobId,
            GNBActions.BurstStrike,
            GNBActions.FatedCircle,
            GNBActions.DoubleDown,
            GNBActions.ReignOfBeasts,
            GNBActions.NobleBlood,
            GNBActions.LionHeart);

        RegisterActions(gnbJobId,
            GNBActions.LightningShot,
            GNBActions.RoughDivide,
            GNBActions.Trajectory,
            GNBActions.DangerZone,
            GNBActions.BlastingZone,
            GNBActions.BowShock,
            GNBActions.SonicBreak,
            GNBActions.NoMercy,
            GNBActions.Bloodfest);

        RegisterActions(gnbJobId,
            GNBActions.RoyalGuard,
            GNBActions.Camouflage,
            GNBActions.Nebula,
            GNBActions.GreatNebula,
            GNBActions.HeartOfStone,
            GNBActions.HeartOfCorundum,
            GNBActions.Superbolide,
            GNBActions.Aurora,
            GNBActions.HeartOfLight);

        RegisterActions(gnbJobId,
            RoleActions.Rampart,
            RoleActions.Reprisal,
            RoleActions.Provoke,
            RoleActions.Shirk,
            RoleActions.ArmsLength,
            RoleActions.LowBlow,
            RoleActions.Interject);
    }

    private void RegisterMonkActions()
    {
        const uint mnkJobId = JobRegistry.Monk;
        const uint pglJobId = JobRegistry.Pugilist;

        RegisterActions(mnkJobId,
            MNKActions.Bootshine,
            MNKActions.DragonKick,
            MNKActions.LeapingOpo,
            MNKActions.TrueStrike,
            MNKActions.TwinSnakes,
            MNKActions.RisingRaptor,
            MNKActions.SnapPunch,
            MNKActions.Demolish,
            MNKActions.PouncingCoeurl,
            MNKActions.ArmOfTheDestroyer,
            MNKActions.ShadowOfTheDestroyer,
            MNKActions.FourPointFury,
            MNKActions.Rockbreaker);

        RegisterActions(mnkJobId,
            MNKActions.ElixirField,
            MNKActions.FlintStrike,
            MNKActions.CelestialRevolution,
            MNKActions.RisingPhoenix,
            MNKActions.PhantomRush,
            MNKActions.ElixirBurst,
            MNKActions.WindsReply,
            MNKActions.FiresReply);

        RegisterActions(mnkJobId,
            MNKActions.TheForbiddenChakra,
            MNKActions.Enlightenment,
            MNKActions.HowlingFist,
            MNKActions.SteelPeak,
            MNKActions.RiddleOfFire,
            MNKActions.Brotherhood,
            MNKActions.PerfectBalance,
            MNKActions.RiddleOfWind,
            MNKActions.RiddleOfEarth,
            MNKActions.Thunderclap,
            MNKActions.Mantra,
            MNKActions.Meditation,
            MNKActions.Anatman,
            MNKActions.SixSidedStar,
            MNKActions.FormShift);

        RegisterActions(mnkJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);

        RegisterActions(pglJobId,
            MNKActions.Bootshine,
            MNKActions.TrueStrike,
            MNKActions.SnapPunch,
            MNKActions.ArmOfTheDestroyer,
            MNKActions.Mantra,
            RoleActions.SecondWind,
            RoleActions.LegSweep);
    }

    private void RegisterDragoonActions()
    {
        const uint drgJobId = JobRegistry.Dragoon;
        const uint lncJobId = JobRegistry.Lancer;

        RegisterActions(drgJobId,
            DRGActions.TrueThrust,
            DRGActions.VorpalThrust,
            DRGActions.FullThrust,
            DRGActions.HeavensThrust,
            DRGActions.Disembowel,
            DRGActions.ChaosThrust,
            DRGActions.ChaoticSpring,
            DRGActions.FangAndClaw,
            DRGActions.WheelingThrust,
            DRGActions.Drakesbane,
            DRGActions.DoomSpike,
            DRGActions.SonicThrust,
            DRGActions.CoerthanTorment);

        RegisterActions(drgJobId,
            DRGActions.Jump,
            DRGActions.HighJump,
            DRGActions.MirageDive,
            DRGActions.SpineshatterDive,
            DRGActions.DragonfireDive,
            DRGActions.Geirskogul,
            DRGActions.Nastrond,
            DRGActions.Stardiver,
            DRGActions.WyrmwindThrust,
            DRGActions.RiseOfTheDragon,
            DRGActions.Starcross);

        RegisterActions(drgJobId,
            DRGActions.LanceCharge,
            DRGActions.BattleLitany,
            DRGActions.LifeSurge,
            DRGActions.DragonSight,
            DRGActions.PiercingTalon,
            DRGActions.ElusiveJump,
            DRGActions.WingedGlide);

        RegisterActions(drgJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);

        RegisterActions(lncJobId,
            DRGActions.TrueThrust,
            DRGActions.VorpalThrust,
            DRGActions.DoomSpike,
            DRGActions.PiercingTalon,
            RoleActions.SecondWind,
            RoleActions.LegSweep);
    }

    private void RegisterNinjaActions()
    {
        const uint ninJobId = JobRegistry.Ninja;
        const uint rogJobId = JobRegistry.Rogue;

        RegisterActions(ninJobId,
            NINActions.SpinningEdge,
            NINActions.GustSlash,
            NINActions.AeolianEdge,
            NINActions.ArmorCrush,
            NINActions.DeathBlossom,
            NINActions.HakkeMujinsatsu);

        RegisterActions(ninJobId,
            NINActions.Ten,
            NINActions.Chi,
            NINActions.Jin,
            NINActions.Ninjutsu,
            NINActions.FumaShuriken,
            NINActions.Raiton,
            NINActions.Katon,
            NINActions.Hyoton,
            NINActions.Huton,
            NINActions.Doton,
            NINActions.Suiton,
            NINActions.GokaMekkyaku,
            NINActions.HyoshoRanryu,
            NINActions.RabbitMedium);

        RegisterActions(ninJobId,
            NINActions.Bhavacakra,
            NINActions.HellfrogMedium,
            NINActions.ZeshoMeppo,
            NINActions.DeathfrogMedium,
            NINActions.Mug,
            NINActions.Dokumori,
            NINActions.KunaisBane,
            NINActions.TrickAttack,
            NINActions.Kassatsu,
            NINActions.TenChiJin,
            NINActions.Bunshin,
            NINActions.PhantomKamaitachi,
            NINActions.Meisui,
            NINActions.ForkedRaiju,
            NINActions.FleetingRaiju,
            NINActions.TenriJindo,
            NINActions.Shukuchi,
            NINActions.ShadeShift);

        RegisterActions(ninJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);

        RegisterActions(rogJobId,
            NINActions.SpinningEdge,
            NINActions.GustSlash,
            NINActions.AeolianEdge,
            NINActions.DeathBlossom,
            NINActions.ShadeShift,
            RoleActions.SecondWind,
            RoleActions.LegSweep);
    }

    private void RegisterSamuraiActions()
    {
        const uint samJobId = JobRegistry.Samurai;

        RegisterActions(samJobId,
            SAMActions.Hakaze,
            SAMActions.Gyofu,
            SAMActions.Jinpu,
            SAMActions.Shifu,
            SAMActions.Yukikaze,
            SAMActions.Gekko,
            SAMActions.Kasha,
            SAMActions.Fuko,
            SAMActions.Fuga,
            SAMActions.Mangetsu,
            SAMActions.Oka);

        RegisterActions(samJobId,
            SAMActions.Iaijutsu,
            SAMActions.Higanbana,
            SAMActions.TenkaGoken,
            SAMActions.MidareSetsugekka,
            SAMActions.TsubameGaeshi,
            SAMActions.KaeshiHiganbana,
            SAMActions.KaeshiGoken,
            SAMActions.KaeshiSetsugekka,
            SAMActions.OgiNamikiri,
            SAMActions.KaeshiNamikiri);

        RegisterActions(samJobId,
            SAMActions.Shinten,
            SAMActions.Kyuten,
            SAMActions.Senei,
            SAMActions.Guren,
            SAMActions.Zanshin,
            SAMActions.Shoha,
            SAMActions.MeikyoShisui,
            SAMActions.Ikishoten,
            SAMActions.Hagakure,
            SAMActions.Gyoten,
            SAMActions.Yaten,
            SAMActions.Enpi,
            SAMActions.ThirdEye,
            SAMActions.Tengentsu);

        RegisterActions(samJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);
    }

    private void RegisterReaperActions()
    {
        const uint rprJobId = JobRegistry.Reaper;

        RegisterActions(rprJobId,
            RPRActions.Slice,
            RPRActions.WaxingSlice,
            RPRActions.InfernalSlice,
            RPRActions.SpinningScythe,
            RPRActions.NightmareScythe);

        RegisterActions(rprJobId,
            RPRActions.ShadowOfDeath,
            RPRActions.WhorlOfDeath);

        RegisterActions(rprJobId,
            RPRActions.Gibbet,
            RPRActions.Gallows,
            RPRActions.Guillotine,
            RPRActions.VoidReaping,
            RPRActions.CrossReaping,
            RPRActions.GrimReaping,
            RPRActions.Communio,
            RPRActions.Perfectio);

        RegisterActions(rprJobId,
            RPRActions.BloodStalk,
            RPRActions.GrimSwathe,
            RPRActions.Gluttony,
            RPRActions.UnveiledGibbet,
            RPRActions.UnveiledGallows,
            RPRActions.Enshroud,
            RPRActions.LemuresSlice,
            RPRActions.LemuresScythe,
            RPRActions.Sacrificium,
            RPRActions.ArcaneCircle,
            RPRActions.PlentifulHarvest,
            RPRActions.SoulSlice,
            RPRActions.SoulScythe,
            RPRActions.HarvestMoon,
            RPRActions.Soulsow,
            RPRActions.HellsIngress,
            RPRActions.HellsEgress,
            RPRActions.Regress,
            RPRActions.Harpe,
            RPRActions.ArcaneCrest);

        RegisterActions(rprJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);
    }

    private void RegisterViperActions()
    {
        const uint vprJobId = JobRegistry.Viper;

        RegisterActions(vprJobId,
            VPRActions.SteelFangs,
            VPRActions.ReavingFangs,
            VPRActions.HuntersSting,
            VPRActions.SwiftskinsString,
            VPRActions.FlankstingStrike,
            VPRActions.FlanksbaneFang,
            VPRActions.HindstingStrike,
            VPRActions.HindsbaneFang);

        RegisterActions(vprJobId,
            VPRActions.SteelMaw,
            VPRActions.ReavingMaw,
            VPRActions.HuntersBite,
            VPRActions.SwiftskinsBite,
            VPRActions.JaggedMaw,
            VPRActions.BloodiedMaw);

        RegisterActions(vprJobId,
            VPRActions.Vicewinder,
            VPRActions.HuntersCoil,
            VPRActions.SwiftskinsCoil,
            VPRActions.Vicepit,
            VPRActions.HuntersDen,
            VPRActions.SwiftskinsDen);

        RegisterActions(vprJobId,
            VPRActions.Twinfang,
            VPRActions.Twinblood,
            VPRActions.TwinfangBite,
            VPRActions.TwinbloodBite,
            VPRActions.TwinfangThresh,
            VPRActions.TwinbloodThresh);

        RegisterActions(vprJobId,
            VPRActions.UncoiledFury,
            VPRActions.UncoiledTwinfang,
            VPRActions.UncoiledTwinblood,
            VPRActions.WrithingSnap,
            VPRActions.Reawaken,
            VPRActions.FirstGeneration,
            VPRActions.SecondGeneration,
            VPRActions.ThirdGeneration,
            VPRActions.FourthGeneration,
            VPRActions.FirstLegacy,
            VPRActions.SecondLegacy,
            VPRActions.ThirdLegacy,
            VPRActions.FourthLegacy,
            VPRActions.Ouroboros,
            VPRActions.SerpentsIre,
            VPRActions.DeathRattle,
            VPRActions.LastLash,
            VPRActions.SerpentsTail);

        RegisterActions(vprJobId,
            RoleActions.SecondWind,
            RoleActions.Bloodbath,
            RoleActions.Feint,
            RoleActions.ArmsLength,
            RoleActions.TrueNorth,
            RoleActions.LegSweep);
    }

    private void RegisterBardActions()
    {
        const uint brdJobId = JobRegistry.Bard;
        const uint arcJobId = JobRegistry.Archer;

        RegisterActions(brdJobId,
            BRDActions.HeavyShot,
            BRDActions.BurstShot,
            BRDActions.StraightShot,
            BRDActions.RefulgentArrow,
            BRDActions.VenomousBite,
            BRDActions.CausticBite,
            BRDActions.Windbite,
            BRDActions.Stormbite,
            BRDActions.IronJaws,
            BRDActions.ApexArrow,
            BRDActions.BlastArrow,
            BRDActions.ResonantArrow,
            BRDActions.RadiantEncore,
            BRDActions.QuickNock,
            BRDActions.Ladonsbite,
            BRDActions.Shadowbite);

        RegisterActions(brdJobId,
            BRDActions.MagesBallad,
            BRDActions.ArmysPaeon,
            BRDActions.WanderersMinuet,
            BRDActions.Bloodletter,
            BRDActions.HeartbreakShot,
            BRDActions.RainOfDeath,
            BRDActions.EmpyrealArrow,
            BRDActions.Sidewinder,
            BRDActions.PitchPerfect,
            BRDActions.RagingStrikes,
            BRDActions.BattleVoice,
            BRDActions.RadiantFinale,
            BRDActions.Barrage);

        RegisterActions(brdJobId,
            BRDActions.Troubadour,
            BRDActions.NaturesMinne,
            BRDActions.WardensPaean,
            BRDActions.RepellingShot);

        RegisterActions(brdJobId,
            RoleActions.SecondWind,
            RoleActions.ArmsLength,
            RoleActions.HeadGraze,
            RoleActions.Peloton);

        RegisterActions(arcJobId,
            BRDActions.HeavyShot,
            BRDActions.StraightShot,
            BRDActions.VenomousBite,
            BRDActions.QuickNock,
            BRDActions.RepellingShot,
            RoleActions.SecondWind,
            RoleActions.HeadGraze);
    }

    private void RegisterMachinistActions()
    {
        const uint mchJobId = JobRegistry.Machinist;

        RegisterActions(mchJobId,
            MCHActions.HeatedSplitShot,
            MCHActions.SplitShot,
            MCHActions.HeatedSlugShot,
            MCHActions.SlugShot,
            MCHActions.HeatedCleanShot,
            MCHActions.CleanShot);

        RegisterActions(mchJobId,
            MCHActions.Drill,
            MCHActions.AirAnchor,
            MCHActions.HotShot,
            MCHActions.ChainSaw,
            MCHActions.Excavator,
            MCHActions.FullMetalField,
            MCHActions.HeatBlast,
            MCHActions.BlazingShot,
            MCHActions.AutoCrossbow,
            MCHActions.SpreadShot,
            MCHActions.Scattergun,
            MCHActions.Bioblaster);

        RegisterActions(mchJobId,
            MCHActions.GaussRound,
            MCHActions.Ricochet,
            MCHActions.DoubleCheck,
            MCHActions.Checkmate,
            MCHActions.Reassemble,
            MCHActions.BarrelStabilizer,
            MCHActions.Wildfire,
            MCHActions.Hypercharge,
            MCHActions.AutomatonQueen,
            MCHActions.RookAutoturret,
            MCHActions.QueenOverdrive,
            MCHActions.RookOverdrive);

        RegisterActions(mchJobId,
            RoleActions.SecondWind,
            RoleActions.ArmsLength,
            RoleActions.HeadGraze,
            RoleActions.Peloton,
            MCHActions.Tactician,
            MCHActions.Dismantle);
    }

    private void RegisterDancerActions()
    {
        const uint dncJobId = JobRegistry.Dancer;

        RegisterActions(dncJobId,
            DNCActions.Cascade,
            DNCActions.Fountain,
            DNCActions.ReverseCascade,
            DNCActions.Fountainfall,
            DNCActions.Windmill,
            DNCActions.Bladeshower,
            DNCActions.RisingWindmill,
            DNCActions.Bloodshower);

        RegisterActions(dncJobId,
            DNCActions.StandardStep,
            DNCActions.TechnicalStep,
            DNCActions.Emboite,
            DNCActions.Entrechat,
            DNCActions.Jete,
            DNCActions.Pirouette,
            DNCActions.StandardFinish,
            DNCActions.TechnicalFinish,
            DNCActions.Tillana);

        RegisterActions(dncJobId,
            DNCActions.SaberDance,
            DNCActions.DanceOfTheDawn,
            DNCActions.StarfallDance,
            DNCActions.LastDance,
            DNCActions.FinishingMove);

        RegisterActions(dncJobId,
            DNCActions.FanDance,
            DNCActions.FanDanceII,
            DNCActions.FanDanceIII,
            DNCActions.FanDanceIV);

        RegisterActions(dncJobId,
            DNCActions.Devilment,
            DNCActions.Flourish,
            DNCActions.ClosedPosition,
            DNCActions.Ending,
            DNCActions.ShieldSamba,
            DNCActions.CuringWaltz,
            DNCActions.Improvisation,
            DNCActions.ImprovisedFinish,
            DNCActions.EnAvant);

        RegisterActions(dncJobId,
            RoleActions.SecondWind,
            RoleActions.ArmsLength,
            RoleActions.HeadGraze,
            RoleActions.Peloton);
    }

    private void RegisterBlackMageActions()
    {
        const uint blmJobId = JobRegistry.BlackMage;
        const uint thmJobId = JobRegistry.Thaumaturge;

        RegisterActions(blmJobId,
            BLMActions.Fire,
            BLMActions.Fire2,
            BLMActions.Fire3,
            BLMActions.Fire4,
            BLMActions.HighFire2,
            BLMActions.Despair,
            BLMActions.Flare,
            BLMActions.FlareStar);

        RegisterActions(blmJobId,
            BLMActions.Blizzard,
            BLMActions.Blizzard2,
            BLMActions.Blizzard3,
            BLMActions.Blizzard4,
            BLMActions.HighBlizzard2,
            BLMActions.Freeze,
            BLMActions.UmbralSoul);

        RegisterActions(blmJobId,
            BLMActions.Thunder,
            BLMActions.Thunder2,
            BLMActions.Thunder3,
            BLMActions.Thunder4,
            BLMActions.HighThunder,
            BLMActions.HighThunder2);

        RegisterActions(blmJobId,
            BLMActions.Xenoglossy,
            BLMActions.Foul,
            BLMActions.Paradox,
            BLMActions.Scathe);

        RegisterActions(blmJobId,
            BLMActions.Transpose,
            BLMActions.Triplecast,
            BLMActions.Manafont,
            BLMActions.Amplifier,
            BLMActions.LeyLines,
            BLMActions.BetweenTheLines,
            BLMActions.Retrace,
            BLMActions.Manaward);

        RegisterActions(blmJobId,
            RoleActions.Swiftcast,
            RoleActions.Surecast,
            RoleActions.LucidDreaming,
            RoleActions.Addle,
            RoleActions.Sleep);

        RegisterActions(thmJobId,
            BLMActions.Fire,
            BLMActions.Blizzard,
            BLMActions.Thunder,
            BLMActions.Fire2,
            BLMActions.Blizzard2,
            BLMActions.Transpose,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Addle);
    }

    // Arcanist actions are registered with Scholar.
    private void RegisterSummonerActions()
    {
        const uint smnJobId = JobRegistry.Summoner;

        RegisterActions(smnJobId,
            SMNActions.Ruin,
            SMNActions.Ruin2,
            SMNActions.Ruin3,
            SMNActions.Ruin4,
            SMNActions.Outburst,
            SMNActions.TriDisaster);

        RegisterActions(smnJobId,
            SMNActions.AstralImpulse,
            SMNActions.AstralFlare,
            SMNActions.FountainOfFire,
            SMNActions.BrandOfPurgatory,
            SMNActions.UmbralImpulse,
            SMNActions.UmbralFlare,
            SMNActions.RubyRite,
            SMNActions.RubyCatastrophe,
            SMNActions.TopazRite,
            SMNActions.TopazCatastrophe,
            SMNActions.EmeraldRite,
            SMNActions.EmeraldCatastrophe,
            SMNActions.CrimsonCyclone,
            SMNActions.CrimsonStrike,
            SMNActions.Slipstream);

        RegisterActions(smnJobId,
            SMNActions.SummonCarbuncle,
            SMNActions.SummonBahamut,
            SMNActions.SummonPhoenix,
            SMNActions.SummonSolarBahamut,
            SMNActions.SummonIfrit,
            SMNActions.SummonIfrit2,
            SMNActions.SummonTitan,
            SMNActions.SummonTitan2,
            SMNActions.SummonGaruda,
            SMNActions.SummonGaruda2);

        RegisterActions(smnJobId,
            SMNActions.EnergyDrain,
            SMNActions.EnergySiphon,
            SMNActions.Necrotize,
            SMNActions.Fester,
            SMNActions.Painflare,
            SMNActions.SearingLight,
            SMNActions.SearingFlash,
            SMNActions.RadiantAegis,
            SMNActions.EnkindleBahamut,
            SMNActions.EnkindlePhoenix,
            SMNActions.EnkindleSolarBahamut,
            SMNActions.Deathflare,
            SMNActions.Rekindle,
            SMNActions.Sunflare,
            SMNActions.LuxSolaris,
            SMNActions.MountainBuster);

        RegisterActions(smnJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Addle,
            RoleActions.Surecast,
            RoleActions.Resurrection);
    }

    private void RegisterRedMageActions()
    {
        const uint rdmJobId = JobRegistry.RedMage;

        RegisterActions(rdmJobId,
            RDMActions.Jolt,
            RDMActions.Jolt2,
            RDMActions.Jolt3,
            RDMActions.Verthunder,
            RDMActions.Veraero,
            RDMActions.Verthunder2,
            RDMActions.Veraero2,
            RDMActions.Verthunder3,
            RDMActions.Veraero3,
            RDMActions.Verfire,
            RDMActions.Verstone,
            RDMActions.Impact);

        RegisterActions(rdmJobId,
            RDMActions.Riposte,
            RDMActions.EnchantedRiposte,
            RDMActions.Zwerchhau,
            RDMActions.EnchantedZwerchhau,
            RDMActions.Redoublement,
            RDMActions.EnchantedRedoublement,
            RDMActions.Verflare,
            RDMActions.Verholy,
            RDMActions.Scorch,
            RDMActions.Resolution,
            RDMActions.GrandImpact,
            RDMActions.EnchantedMoulinet,
            RDMActions.EnchantedMoulinetDeux,
            RDMActions.EnchantedMoulinetTrois);

        RegisterActions(rdmJobId,
            RDMActions.Fleche,
            RDMActions.ContreSixte,
            RDMActions.CorpsACorps,
            RDMActions.Engagement,
            RDMActions.Displacement,
            RDMActions.ViceOfThorns,
            RDMActions.Prefulgence,
            RDMActions.Embolden,
            RDMActions.Manafication,
            RDMActions.Acceleration);

        RegisterActions(rdmJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RDMActions.Vercure,
            RDMActions.Verraise,
            RDMActions.MagickBarrier,
            RoleActions.Addle,
            RoleActions.Surecast);
    }

    private void RegisterPictomancerActions()
    {
        const uint pctJobId = JobRegistry.Pictomancer;

        RegisterActions(pctJobId,
            PCTActions.FireInRed,
            PCTActions.AeroInGreen,
            PCTActions.WaterInBlue,
            PCTActions.BlizzardInCyan,
            PCTActions.StoneInYellow,
            PCTActions.ThunderInMagenta,
            PCTActions.Fire2InRed,
            PCTActions.Aero2InGreen,
            PCTActions.Water2InBlue,
            PCTActions.Blizzard2InCyan,
            PCTActions.Stone2InYellow,
            PCTActions.Thunder2InMagenta,
            PCTActions.HolyInWhite,
            PCTActions.CometInBlack);

        RegisterActions(pctJobId,
            PCTActions.CreatureMotif,
            PCTActions.PomMotif,
            PCTActions.WingMotif,
            PCTActions.ClawMotif,
            PCTActions.MawMotif,
            PCTActions.WeaponMotif,
            PCTActions.HammerMotif,
            PCTActions.LandscapeMotif,
            PCTActions.StarrySkyMotif);

        RegisterActions(pctJobId,
            PCTActions.LivingMuse,
            PCTActions.PomMuse,
            PCTActions.WingedMuse,
            PCTActions.ClawedMuse,
            PCTActions.FangedMuse,
            PCTActions.SteelMuse,
            PCTActions.StrikingMuse,
            PCTActions.ScenicMuse,
            PCTActions.StarryMuse);

        RegisterActions(pctJobId,
            PCTActions.HammerStamp,
            PCTActions.HammerBrush,
            PCTActions.PolishingHammer,
            PCTActions.MogOfTheAges,
            PCTActions.RetributionOfTheMadeen,
            PCTActions.RainbowDrip,
            PCTActions.StarPrism);

        RegisterActions(pctJobId,
            PCTActions.SubtractivePalette,
            PCTActions.TemperaCoat,
            PCTActions.TemperaGrassa,
            PCTActions.Smudge);

        RegisterActions(pctJobId,
            RoleActions.Swiftcast,
            RoleActions.LucidDreaming,
            RoleActions.Surecast,
            RoleActions.Addle);
    }
}
