namespace Daedalus.Services.Training;

using System;
using System.Collections.Generic;
using Daedalus.Config;
using Daedalus.Services.Analytics;

public enum SkillLevel
{
    Beginner,

    Intermediate,

    Advanced,
}

public sealed class SkillLevelResult
{
    public SkillLevel Level { get; init; }

    /// <summary>Weighted sum of the components below. All scores here are 0-100.</summary>
    public float CompositeScore { get; init; }

    public float QuizPassRate { get; init; }

    /// <summary>Average score on passed quizzes.</summary>
    public float QuizQuality { get; init; }

    public float LessonsCompleted { get; init; }

    public float ConceptsLearned { get; init; }

    /// <summary>Lessons were completed without passing any quiz.</summary>
    public bool EngagementPenaltyApplied { get; init; }

    public int TotalQuizzes { get; init; }

    public int PassedQuizzes { get; init; }

    public int TotalLessons { get; init; }

    public int CompletedLessonsCount { get; init; }

    public string LevelDescription => Level switch
    {
        SkillLevel.Beginner => "Beginner - Learning the basics",
        SkillLevel.Intermediate => "Intermediate - Building proficiency",
        SkillLevel.Advanced => "Advanced - Mastering the job",
        _ => "Unknown",
    };

    public float ConceptMastery { get; init; }
}

public sealed class ConceptMasteryResult
{
    /// <summary>10+ opportunities and at least 85% success.</summary>
    public string[] MasteredConcepts { get; init; } = Array.Empty<string>();

    /// <summary>10+ opportunities and under 60% success.</summary>
    public string[] StrugglingConcepts { get; init; } = Array.Empty<string>();

    /// <summary>Fewer than 10 opportunities.</summary>
    public string[] DevelopingConcepts { get; init; } = Array.Empty<string>();

    /// <summary>0-100.</summary>
    public float MasteryScore { get; init; }

    public int TotalConcepts { get; init; }

    public string Summary => MasteredConcepts.Length switch
    {
        0 when TotalConcepts == 0 => "No concepts tracked yet",
        0 => $"Working on {DevelopingConcepts.Length} concepts",
        _ => $"{MasteredConcepts.Length} mastered, {StrugglingConcepts.Length} need practice",
    };
}

public sealed class ActionExplanation
{
    public DateTime Timestamp { get; init; }

    public uint ActionId { get; init; }

    public string ActionName { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string? TargetName { get; init; }

    public string ShortReason { get; init; } = string.Empty;

    public string DetailedReason { get; init; } = string.Empty;

    public string[] Factors { get; init; } = Array.Empty<string>();

    public string[] Alternatives { get; init; } = Array.Empty<string>();

    public string? Tip { get; init; }

    /// <summary>Format "job.concept", e.g. "whm.ogcd_weaving".</summary>
    public string? ConceptId { get; init; }

    public ExplanationPriority Priority { get; init; } = ExplanationPriority.Normal;

    public DecisionContext? Context { get; init; }
}

public sealed class LearningProgress
{
    public int TotalConcepts { get; init; }

    public int LearnedConcepts { get; init; }

    /// <summary>Seen 10+ times but not marked as learned.</summary>
    public string[] ConceptsNeedingAttention { get; init; } = Array.Empty<string>();

    public string[] RecentlyDemonstratedConcepts { get; init; } = Array.Empty<string>();

    public float ProgressPercent => TotalConcepts > 0 ? (float)LearnedConcepts / TotalConcepts * 100f : 0f;
}

public static class WhmConcepts
{
    public const string EmergencyHealing = "whm.emergency_healing";
    public const string BenedictionUsage = "whm.benediction_usage";
    public const string TetragrammatonUsage = "whm.tetragrammaton_usage";

    public const string HealingPriority = "whm.healing_priority";
    public const string TankPriority = "whm.tank_priority";
    public const string PartyWideDamage = "whm.party_wide_damage";

    public const string OgcdWeaving = "whm.ogcd_weaving";
    public const string AssizeUsage = "whm.assize_usage";
    public const string DivineBenisonUsage = "whm.divine_benison_usage";

    public const string LilyManagement = "whm.lily_management";
    public const string AfflatusRaptureUsage = "whm.afflatus_rapture_usage";
    public const string AfflatusSolaceUsage = "whm.afflatus_solace_usage";
    public const string AfflatusMiseryTiming = "whm.afflatus_misery_timing";
    public const string BloodLilyBuilding = "whm.blood_lily_building";

    public const string TemperanceUsage = "whm.temperance_usage";
    public const string AquaveilUsage = "whm.aquaveil_usage";
    public const string LiturgyOfTheBellUsage = "whm.liturgy_usage";

    public const string ProactiveHealing = "whm.proactive_healing";
    public const string RegenMaintenance = "whm.regen_maintenance";
    public const string ShieldTiming = "whm.shield_timing";

    public const string DpsOptimization = "whm.dps_optimization";
    public const string GlarePriority = "whm.glare_priority";
    public const string DotMaintenance = "whm.dot_maintenance";

    public const string EsunaUsage = "whm.esuna_usage";
    public const string RaiseDecision = "whm.raise_decision";

    public const string CoHealerAwareness = "whm.cohealer_awareness";
    public const string PartyCoordination = "whm.party_coordination";

    public static readonly string[] AllConcepts = new[]
    {
        EmergencyHealing, BenedictionUsage, TetragrammatonUsage,
        HealingPriority, TankPriority, PartyWideDamage,
        OgcdWeaving, AssizeUsage, DivineBenisonUsage,
        LilyManagement, AfflatusRaptureUsage, AfflatusSolaceUsage, AfflatusMiseryTiming, BloodLilyBuilding,
        TemperanceUsage, AquaveilUsage, LiturgyOfTheBellUsage,
        ProactiveHealing, RegenMaintenance, ShieldTiming,
        DpsOptimization, GlarePriority, DotMaintenance,
        EsunaUsage, RaiseDecision,
        CoHealerAwareness, PartyCoordination,
    };
}

public static class SchConcepts
{
    public const string EmergencyHealing = "sch.emergency_healing";
    public const string LustrateUsage = "sch.lustrate_usage";
    public const string ExcogitationUsage = "sch.excogitation_usage";

    public const string AetherflowManagement = "sch.aetherflow_management";
    public const string AetherflowRefresh = "sch.aetherflow_refresh";
    public const string EnergyDrainUsage = "sch.energy_drain_usage";

    public const string FairyManagement = "sch.fairy_management";
    public const string SeraphUsage = "sch.seraph_usage";
    public const string DissipationUsage = "sch.dissipation_usage";
    public const string FeyUnionUsage = "sch.fey_union_usage";
    public const string WhisperingDawnUsage = "sch.whispering_dawn_usage";
    public const string FeyIlluminationUsage = "sch.fey_illumination_usage";
    public const string FeyBlessingUsage = "sch.fey_blessing_usage";

    public const string ShieldTiming = "sch.shield_timing";
    public const string AdloquiumUsage = "sch.adloquium_usage";
    public const string SuccorUsage = "sch.succor_usage";
    public const string DeploymentTactics = "sch.deployment_tactics";
    public const string EmergencyTacticsUsage = "sch.emergency_tactics_usage";
    public const string RecitationUsage = "sch.recitation_usage";

    public const string IndomitabilityUsage = "sch.indomitability_usage";
    public const string SacredSoilUsage = "sch.sacred_soil_usage";

    public const string DpsOptimization = "sch.dps_optimization";
    public const string ChainStratagemTiming = "sch.chain_stratagem_timing";
    public const string DotMaintenance = "sch.dot_maintenance";

    public const string ExpedientUsage = "sch.expedient_usage";
    public const string RaiseDecision = "sch.raise_decision";
    public const string CoHealerAwareness = "sch.cohealer_awareness";
    public const string EsunaUsage = "sch.esuna_usage";

    public static readonly string[] AllConcepts = new[]
    {
        EmergencyHealing, LustrateUsage, ExcogitationUsage,
        AetherflowManagement, AetherflowRefresh, EnergyDrainUsage,
        FairyManagement, SeraphUsage, DissipationUsage, FeyUnionUsage,
        WhisperingDawnUsage, FeyIlluminationUsage, FeyBlessingUsage,
        ShieldTiming, AdloquiumUsage, SuccorUsage, DeploymentTactics,
        EmergencyTacticsUsage, RecitationUsage,
        IndomitabilityUsage, SacredSoilUsage,
        DpsOptimization, ChainStratagemTiming, DotMaintenance,
        ExpedientUsage, RaiseDecision, CoHealerAwareness, EsunaUsage,
    };
}

public static class AstConcepts
{
    public const string EmergencyHealing = "ast.emergency_healing";
    public const string EssentialDignityUsage = "ast.essential_dignity_usage";
    public const string MacrocosmosUsage = "ast.macrocosmos_usage";

    public const string CardManagement = "ast.card_management";
    public const string DrawTiming = "ast.draw_timing";
    public const string MinorArcanaUsage = "ast.minor_arcana_usage";
    public const string AstrodyneBuilding = "ast.astrodyne_building";
    public const string DivinationTiming = "ast.divination_timing";
    public const string OracleUsage = "ast.oracle_usage";

    public const string HotManagement = "ast.hot_management";
    public const string AspectedBeneficUsage = "ast.aspected_benefic_usage";
    public const string AspectedHeliosUsage = "ast.aspected_helios_usage";
    public const string CelestialOppositionUsage = "ast.celestial_opposition_usage";

    public const string EarthlyStarPlacement = "ast.earthly_star_placement";
    public const string EarthlyStarMaturation = "ast.earthly_star_maturation";

    public const string ProactiveHealing = "ast.proactive_healing";

    public const string CelestialIntersectionUsage = "ast.celestial_intersection_usage";
    public const string ExaltationUsage = "ast.exaltation_usage";
    public const string HoroscopeUsage = "ast.horoscope_usage";
    public const string SunSignUsage = "ast.sun_sign_usage";

    public const string NeutralSectUsage = "ast.neutral_sect_usage";
    public const string CollectiveUnconsciousUsage = "ast.collective_unconscious_usage";

    public const string DpsOptimization = "ast.dps_optimization";
    public const string DotMaintenance = "ast.dot_maintenance";
    public const string RaiseDecision = "ast.raise_decision";
    public const string CoHealerAwareness = "ast.cohealer_awareness";
    public const string EsunaUsage = "ast.esuna_usage";
    public const string SynastryUsage = "ast.synastry_usage";
    public const string LightspeedUsage = "ast.lightspeed_usage";

    public static readonly string[] AllConcepts = new[]
    {
        EmergencyHealing, EssentialDignityUsage, MacrocosmosUsage,
        CardManagement, DrawTiming, MinorArcanaUsage, AstrodyneBuilding,
        DivinationTiming, OracleUsage,
        HotManagement, AspectedBeneficUsage, AspectedHeliosUsage, CelestialOppositionUsage,
        EarthlyStarPlacement, EarthlyStarMaturation,
        ProactiveHealing,
        CelestialIntersectionUsage, ExaltationUsage, HoroscopeUsage, SunSignUsage,
        NeutralSectUsage, CollectiveUnconsciousUsage,
        DpsOptimization, DotMaintenance, RaiseDecision, CoHealerAwareness,
        EsunaUsage, SynastryUsage, LightspeedUsage,
    };
}

public static class SgeConcepts
{
    public const string EmergencyHealing = "sge.emergency_healing";
    public const string HaimaUsage = "sge.haima_usage";
    public const string PanhaimaUsage = "sge.panhaima_usage";
    public const string PepsisUsage = "sge.pepsis_usage";

    public const string KardiaManagement = "sge.kardia_management";
    public const string KardiaTargetSelection = "sge.kardia_target_selection";
    public const string SoteriaUsage = "sge.soteria_usage";
    public const string PhilosophiaUsage = "sge.philosophia_usage";

    public const string AddersgallManagement = "sge.addersgall_management";
    public const string KeracholeUsage = "sge.kerachole_usage";
    public const string IxocholeUsage = "sge.ixochole_usage";
    public const string TaurocholeUsage = "sge.taurochole_usage";
    public const string DruocholeUsage = "sge.druochole_usage";

    public const string EukrasiaDecisions = "sge.eukrasia_decisions";
    public const string EukrasianDiagnosisUsage = "sge.eukrasian_diagnosis_usage";
    public const string EukrasianPrognosisUsage = "sge.eukrasian_prognosis_usage";
    public const string EukrasianDosisUsage = "sge.eukrasian_dosis_usage";

    public const string PhysisUsage = "sge.physis_usage";
    public const string HolosUsage = "sge.holos_usage";
    public const string PneumaUsage = "sge.pneuma_usage";
    public const string KrasisUsage = "sge.krasis_usage";

    public const string ZoeUsage = "sge.zoe_usage";
    public const string RhizomataUsage = "sge.rhizomata_usage";

    public const string DpsOptimization = "sge.dps_optimization";
    public const string DotMaintenance = "sge.dot_maintenance";
    public const string PhlegmaUsage = "sge.phlegma_usage";
    public const string ToxikonUsage = "sge.toxikon_usage";
    public const string PsycheUsage = "sge.psyche_usage";
    public const string RaiseDecision = "sge.raise_decision";
    public const string CoHealerAwareness = "sge.cohealer_awareness";
    public const string EsunaUsage = "sge.esuna_usage";

    public static readonly string[] AllConcepts = new[]
    {
        EmergencyHealing, HaimaUsage, PanhaimaUsage, PepsisUsage,
        KardiaManagement, KardiaTargetSelection, SoteriaUsage, PhilosophiaUsage,
        AddersgallManagement, KeracholeUsage, IxocholeUsage, TaurocholeUsage, DruocholeUsage,
        EukrasiaDecisions, EukrasianDiagnosisUsage, EukrasianPrognosisUsage, EukrasianDosisUsage,
        PhysisUsage, HolosUsage, PneumaUsage, KrasisUsage,
        ZoeUsage, RhizomataUsage,
        DpsOptimization, DotMaintenance, PhlegmaUsage, ToxikonUsage, PsycheUsage,
        RaiseDecision, CoHealerAwareness, EsunaUsage,
    };
}

public static class PldConcepts
{
    public const string OathGauge = "pld.oath_gauge";
    public const string FightOrFlight = "pld.fight_or_flight";
    public const string Requiescat = "pld.requiescat";
    public const string GoringBlade = "pld.goring_blade";
    public const string AtonementChain = "pld.atonement_chain";

    public const string HallowedGround = "pld.hallowed_ground";
    public const string Sentinel = "pld.sentinel";
    public const string Sheltron = "pld.sheltron";
    public const string Bulwark = "pld.bulwark";
    public const string DivineVeil = "pld.divine_veil";
    public const string Cover = "pld.cover";
    public const string PassageOfArms = "pld.passage_of_arms";
    public const string Clemency = "pld.clemency";

    public const string HolySpirit = "pld.holy_spirit";
    public const string Confiteor = "pld.confiteor";
    public const string BladeCombo = "pld.blade_combo";
    public const string Expiacion = "pld.expiacion";
    public const string CircleOfScorn = "pld.circle_of_scorn";
    public const string Intervene = "pld.intervene";

    public const string MagicPhase = "pld.magic_phase";
    public const string BurstWindow = "pld.burst_window";
    public const string MitigationStacking = "pld.mitigation_stacking";
    public const string PartyProtection = "pld.party_protection";
    public const string TankSwap = "pld.tank_swap";
    public const string InvulnTiming = "pld.invuln_timing";

    public static readonly string[] AllConcepts = new[]
    {
        OathGauge, FightOrFlight, Requiescat, GoringBlade, AtonementChain,
        HallowedGround, Sentinel, Sheltron, Bulwark, DivineVeil, Cover, PassageOfArms, Clemency,
        HolySpirit, Confiteor, BladeCombo, Expiacion, CircleOfScorn, Intervene,
        MagicPhase, BurstWindow, MitigationStacking, PartyProtection, TankSwap, InvulnTiming,
    };
}

public static class WarConcepts
{
    public const string BeastGauge = "war.beast_gauge";
    public const string SurgingTempest = "war.surging_tempest";
    public const string InnerRelease = "war.inner_release";
    public const string NascentChaos = "war.nascent_chaos";
    public const string Infuriate = "war.infuriate";

    public const string Holmgang = "war.holmgang";
    public const string Vengeance = "war.vengeance";
    public const string Bloodwhetting = "war.bloodwhetting";
    public const string ThrillOfBattle = "war.thrill_of_battle";
    public const string Equilibrium = "war.equilibrium";
    public const string ShakeItOff = "war.shake_it_off";
    public const string NascentFlash = "war.nascent_flash";
    public const string RawIntuition = "war.raw_intuition";

    public const string FellCleave = "war.fell_cleave";
    public const string InnerChaos = "war.inner_chaos";
    public const string PrimalRend = "war.primal_rend";
    public const string Upheaval = "war.upheaval";
    public const string Onslaught = "war.onslaught";
    public const string Orogeny = "war.orogeny";

    public const string IRWindow = "war.ir_window";
    public const string GaugePooling = "war.gauge_pooling";
    public const string MitigationStacking = "war.mitigation_stacking";
    public const string PartyProtection = "war.party_protection";
    public const string TankSwap = "war.tank_swap";
    public const string InvulnTiming = "war.invuln_timing";

    public static readonly string[] AllConcepts = new[]
    {
        BeastGauge, SurgingTempest, InnerRelease, NascentChaos, Infuriate,
        Holmgang, Vengeance, Bloodwhetting, ThrillOfBattle, Equilibrium, ShakeItOff, NascentFlash, RawIntuition,
        FellCleave, InnerChaos, PrimalRend, Upheaval, Onslaught, Orogeny,
        IRWindow, GaugePooling, MitigationStacking, PartyProtection, TankSwap, InvulnTiming,
    };
}

public static class DrkConcepts
{
    public const string BloodGauge = "drk.blood_gauge";
    public const string Darkside = "drk.darkside";
    public const string DarkArts = "drk.dark_arts";
    public const string BloodWeapon = "drk.blood_weapon";
    public const string Delirium = "drk.delirium";

    public const string LivingDead = "drk.living_dead";
    public const string TheBlackestNight = "drk.the_blackest_night";
    public const string ShadowWall = "drk.shadow_wall";
    public const string DarkMind = "drk.dark_mind";
    public const string Oblation = "drk.oblation";
    public const string DarkMissionary = "drk.dark_missionary";
    public const string LivingShadow = "drk.living_shadow";
    public const string WalkingDead = "drk.walking_dead";

    public const string EdgeOfShadow = "drk.edge_of_shadow";
    public const string Bloodspiller = "drk.bloodspiller";
    public const string CarveAndSpit = "drk.carve_and_spit";
    public const string SaltedEarth = "drk.salted_earth";
    public const string Shadowbringer = "drk.shadowbringer";
    public const string Disesteem = "drk.disesteem";

    public const string TBNManagement = "drk.tbn_management";
    public const string DarksideMaintenance = "drk.darkside_maintenance";
    public const string MitigationStacking = "drk.mitigation_stacking";
    public const string PartyProtection = "drk.party_protection";
    public const string TankSwap = "drk.tank_swap";
    public const string InvulnTiming = "drk.invuln_timing";

    public static readonly string[] AllConcepts = new[]
    {
        BloodGauge, Darkside, DarkArts, BloodWeapon, Delirium,
        LivingDead, TheBlackestNight, ShadowWall, DarkMind, Oblation, DarkMissionary, LivingShadow, WalkingDead,
        EdgeOfShadow, Bloodspiller, CarveAndSpit, SaltedEarth, Shadowbringer, Disesteem,
        TBNManagement, DarksideMaintenance, MitigationStacking, PartyProtection, TankSwap, InvulnTiming,
    };
}

public static class GnbConcepts
{
    public const string CartridgeGauge = "gnb.cartridge_gauge";
    public const string NoMercy = "gnb.no_mercy";
    public const string GnashingFang = "gnb.gnashing_fang";
    public const string Continuation = "gnb.continuation";
    public const string Bloodfest = "gnb.bloodfest";

    public const string Superbolide = "gnb.superbolide";
    public const string HeartOfCorundum = "gnb.heart_of_corundum";
    public const string Nebula = "gnb.nebula";
    public const string Camouflage = "gnb.camouflage";
    public const string Aurora = "gnb.aurora";
    public const string HeartOfLight = "gnb.heart_of_light";
    public const string GreatNebula = "gnb.great_nebula";
    public const string Trajectory = "gnb.trajectory";

    public const string BurstStrike = "gnb.burst_strike";
    public const string DoubleDown = "gnb.double_down";
    public const string SonicBreak = "gnb.sonic_break";
    public const string BowShock = "gnb.bow_shock";
    public const string ReignOfBeasts = "gnb.reign_of_beasts";
    public const string BlastingZone = "gnb.blasting_zone";

    public const string NoMercyWindow = "gnb.no_mercy_window";
    public const string ContinuationChain = "gnb.continuation_chain";
    public const string MitigationStacking = "gnb.mitigation_stacking";
    public const string PartyProtection = "gnb.party_protection";
    public const string TankSwap = "gnb.tank_swap";
    public const string InvulnTiming = "gnb.invuln_timing";

    public static readonly string[] AllConcepts = new[]
    {
        CartridgeGauge, NoMercy, GnashingFang, Continuation, Bloodfest,
        Superbolide, HeartOfCorundum, Nebula, Camouflage, Aurora, HeartOfLight, GreatNebula, Trajectory,
        BurstStrike, DoubleDown, SonicBreak, BowShock, ReignOfBeasts, BlastingZone,
        NoMercyWindow, ContinuationChain, MitigationStacking, PartyProtection, TankSwap, InvulnTiming,
    };
}

public static class NinConcepts
{
    public const string NinkiGauge = "nin.ninki_gauge";
    public const string Kazematoi = "nin.kazematoi";
    public const string MudraSystem = "nin.mudra_system";
    public const string Huton = "nin.huton";
    public const string Suiton = "nin.suiton";
    public const string NinjutsuWeaving = "nin.ninjutsu_weaving";

    public const string KunaisBane = "nin.kunais_bane";
    public const string TenChiJin = "nin.ten_chi_jin";
    public const string Kassatsu = "nin.kassatsu";
    public const string MugDokumori = "nin.mug_dokumori";
    public const string Bunshin = "nin.bunshin";

    public const string ComboBasics = "nin.combo_basics";
    public const string Positionals = "nin.positionals";
    public const string TrueNorthUsage = "nin.true_north_usage";
    public const string KazematoiManagement = "nin.kazematoi_management";

    public const string DreamWithinADream = "nin.dream_within_a_dream";

    public const string RaijuProcs = "nin.raiju_procs";
    public const string PhantomKamaitachi = "nin.phantom_kamaitachi";
    public const string TenriJindo = "nin.tenri_jindo";

    public const string Bhavacakra = "nin.bhavacakra";
    public const string Meisui = "nin.meisui";
    public const string NinkiPooling = "nin.ninki_pooling";

    public const string AoeCombo = "nin.aoe_combo";
    public const string AoeNinjutsu = "nin.aoe_ninjutsu";

    public const string BurstAlignment = "nin.burst_alignment";
    public const string TcjOptimization = "nin.tcj_optimization";

    public static readonly string[] AllConcepts = new[]
    {
        NinkiGauge, Kazematoi, MudraSystem, Huton, Suiton, NinjutsuWeaving,
        KunaisBane, TenChiJin, Kassatsu, MugDokumori, Bunshin,
        ComboBasics, Positionals, TrueNorthUsage, KazematoiManagement,
        DreamWithinADream,
        RaijuProcs, PhantomKamaitachi, TenriJindo,
        Bhavacakra, Meisui, NinkiPooling,
        AoeCombo, AoeNinjutsu,
        BurstAlignment, TcjOptimization,
    };
}

public static class SamConcepts
{
    public const string ComboBasics = "sam.combo_basics";
    public const string SenSystem = "sam.sen_system";
    public const string KenkiGauge = "sam.kenki_gauge";
    public const string Meditation = "sam.meditation";
    public const string FugetsuBuff = "sam.fugetsu_buff";
    public const string FukaBuff = "sam.fuka_buff";

    public const string IaijutsuSelection = "sam.iaijutsu_selection";
    public const string HiganbanaDoT = "sam.higanbana_dot";
    public const string MidareSetsugekka = "sam.midare_setsugekka";
    public const string TenkaGoken = "sam.tenka_goken";
    public const string TsubameGaeshi = "sam.tsubame_gaeshi";

    public const string IkishotenBurst = "sam.ikishoten_burst";
    public const string OgiNamikiri = "sam.ogi_namikiri";
    public const string Zanshin = "sam.zanshin";
    public const string BurstAlignment = "sam.burst_alignment";
    public const string SeneiTiming = "sam.senei_timing";

    public const string MeikyoShisui = "sam.meikyo_shisui";
    public const string MeikyoFinisherPriority = "sam.meikyo_finisher_priority";
    public const string MeikyoBuffRefresh = "sam.meikyo_buff_refresh";

    public const string Positionals = "sam.positionals";
    public const string TrueNorthUsage = "sam.true_north_usage";
    public const string PositionalRecovery = "sam.positional_recovery";

    public const string AoeRotation = "sam.aoe_rotation";
    public const string KenkiSpending = "sam.kenki_spending";
    public const string HagakureUsage = "sam.hagakure_usage";

    public static readonly string[] AllConcepts = new[]
    {
        ComboBasics, SenSystem, KenkiGauge, Meditation, FugetsuBuff, FukaBuff,
        IaijutsuSelection, HiganbanaDoT, MidareSetsugekka, TenkaGoken, TsubameGaeshi,
        IkishotenBurst, OgiNamikiri, Zanshin, BurstAlignment, SeneiTiming,
        MeikyoShisui, MeikyoFinisherPriority, MeikyoBuffRefresh,
        Positionals, TrueNorthUsage, PositionalRecovery,
        AoeRotation, KenkiSpending, HagakureUsage,
    };
}

public static class MnkConcepts
{
    public const string ComboBasics = "mnk.combo_basics";
    public const string FormSystem = "mnk.form_system";
    public const string Positionals = "mnk.positionals";
    public const string DisciplinedFist = "mnk.disciplined_fist";
    public const string DemolishDot = "mnk.demolish_dot";
    public const string Meditation = "mnk.meditation";

    public const string ChakraGauge = "mnk.chakra_gauge";
    public const string TheForbiddenChakra = "mnk.the_forbidden_chakra";
    public const string Enlightenment = "mnk.enlightenment";
    public const string SteelPeak = "mnk.steel_peak";

    public const string BeastChakra = "mnk.beast_chakra";
    public const string MasterfulBlitz = "mnk.masterful_blitz";
    public const string ElixirField = "mnk.elixir_field";
    public const string RisingPhoenix = "mnk.rising_phoenix";
    public const string PhantomRush = "mnk.phantom_rush";

    public const string PerfectBalance = "mnk.perfect_balance";
    public const string RiddleOfFire = "mnk.riddle_of_fire";
    public const string Brotherhood = "mnk.brotherhood";
    public const string BurstAlignment = "mnk.burst_alignment";

    public const string Thunderclap = "mnk.thunderclap";
    public const string TrueNorthUsage = "mnk.true_north_usage";
    public const string RiddleOfWind = "mnk.riddle_of_wind";

    public const string AoeCombo = "mnk.aoe_combo";
    public const string HowlingFist = "mnk.howling_fist";
    public const string AoeThreshold = "mnk.aoe_threshold";

    public static readonly string[] AllConcepts = new[]
    {
        ComboBasics, FormSystem, Positionals, DisciplinedFist, DemolishDot, Meditation,
        ChakraGauge, TheForbiddenChakra, Enlightenment, SteelPeak,
        BeastChakra, MasterfulBlitz, ElixirField, RisingPhoenix, PhantomRush,
        PerfectBalance, RiddleOfFire, Brotherhood, BurstAlignment,
        Thunderclap, TrueNorthUsage, RiddleOfWind,
        AoeCombo, HowlingFist, AoeThreshold,
    };
}

public static class RprConcepts
{
    public const string ComboBasics = "rpr.combo_basics";
    public const string SoulGauge = "rpr.soul_gauge";
    public const string SoulSlice = "rpr.soul_slice";
    public const string DeathsDesign = "rpr.deaths_design";
    public const string SoulReaver = "rpr.soul_reaver";
    public const string Positionals = "rpr.positionals";

    public const string Gibbet = "rpr.gibbet";
    public const string Gallows = "rpr.gallows";
    public const string Guillotine = "rpr.guillotine";
    public const string EnhancedProcs = "rpr.enhanced_procs";

    public const string ShroudGauge = "rpr.shroud_gauge";
    public const string Enshroud = "rpr.enshroud";
    public const string LemureShroud = "rpr.lemure_shroud";
    public const string VoidShroud = "rpr.void_shroud";
    public const string VoidReaping = "rpr.void_reaping";
    public const string GrimReaping = "rpr.grim_reaping";

    public const string Communio = "rpr.communio";
    public const string Perfectio = "rpr.perfectio";
    public const string LemuresSlice = "rpr.lemures_slice";
    public const string Sacrificium = "rpr.sacrificium";

    public const string ArcaneCircle = "rpr.arcane_circle";
    public const string ImmortalSacrifice = "rpr.immortal_sacrifice";
    public const string PlentifulHarvest = "rpr.plentiful_harvest";
    public const string HarvestMoon = "rpr.harvest_moon";
    public const string AoeRotation = "rpr.aoe_rotation";

    public static readonly string[] AllConcepts = new[]
    {
        ComboBasics, SoulGauge, SoulSlice, DeathsDesign, SoulReaver, Positionals,
        Gibbet, Gallows, Guillotine, EnhancedProcs,
        ShroudGauge, Enshroud, LemureShroud, VoidShroud, VoidReaping, GrimReaping,
        Communio, Perfectio, LemuresSlice, Sacrificium,
        ArcaneCircle, ImmortalSacrifice, PlentifulHarvest, HarvestMoon, AoeRotation,
    };
}

public static class VprConcepts
{
    public const string SerpentOffering = "vpr.serpent_offering";
    public const string AnguineTribute = "vpr.anguine_tribute";
    public const string RattlingCoil = "vpr.rattling_coil";

    public const string ComboBasics = "vpr.combo_basics";
    public const string BuffCycling = "vpr.buff_cycling";
    public const string HonedBuffs = "vpr.honed_buffs";
    public const string OfferingGeneration = "vpr.offering_generation";
    public const string DualWieldAoe = "vpr.dual_wield_aoe";

    public const string VenomSystem = "vpr.venom_system";
    public const string PositionalFinishers = "vpr.positional_finishers";
    public const string Positionals = "vpr.positionals";
    public const string TrueNorthUsage = "vpr.true_north_usage";

    public const string DreadCombo = "vpr.dread_combo";
    public const string Vicewinder = "vpr.vicewinder";
    public const string TwinfangTwinblood = "vpr.twinfang_twinblood";
    public const string NoxiousGnash = "vpr.noxious_gnash";

    public const string ReawakenEntry = "vpr.reawaken_entry";
    public const string GenerationSequence = "vpr.generation_sequence";
    public const string LegacyWeaving = "vpr.legacy_weaving";
    public const string BurstWindow = "vpr.burst_window";
    public const string ReadyToReawaken = "vpr.ready_to_reawaken";

    public const string SerpentsIre = "vpr.serpents_ire";
    public const string UncoiledFury = "vpr.uncoiled_fury";
    public const string TimelineAwareness = "vpr.timeline_awareness";
    public const string AoeRotation = "vpr.aoe_rotation";

    public static readonly string[] AllConcepts = new[]
    {
        SerpentOffering, AnguineTribute, RattlingCoil,
        ComboBasics, BuffCycling, HonedBuffs, OfferingGeneration, DualWieldAoe,
        VenomSystem, PositionalFinishers, Positionals, TrueNorthUsage,
        DreadCombo, Vicewinder, TwinfangTwinblood, NoxiousGnash,
        ReawakenEntry, GenerationSequence, LegacyWeaving, BurstWindow, ReadyToReawaken,
        SerpentsIre, UncoiledFury, TimelineAwareness, AoeRotation,
    };
}

public static class DrgConcepts
{
    public const string EyeGauge = "drg.eye_gauge";
    public const string LifeOfDragon = "drg.life_of_dragon";
    public const string FirstmindsFocus = "drg.firstminds_focus";
    public const string PowerSurge = "drg.power_surge";
    public const string ComboBasics = "drg.combo_basics";

    public const string LanceCharge = "drg.lance_charge";
    public const string BattleLitany = "drg.battle_litany";
    public const string LifeSurge = "drg.life_surge";
    public const string BurstWindow = "drg.burst_window";
    public const string BuffAlignment = "drg.buff_alignment";

    public const string HighJump = "drg.high_jump";
    public const string MirageDive = "drg.mirage_dive";
    public const string SpineshatterDive = "drg.spineshatter_dive";
    public const string DragonfireDive = "drg.dragonfire_dive";
    public const string AnimationLock = "drg.animation_lock";

    public const string Geirskogul = "drg.geirskogul";
    public const string Nastrond = "drg.nastrond";
    public const string Stardiver = "drg.stardiver";
    public const string LifeOptimization = "drg.life_optimization";

    public const string Positionals = "drg.positionals";
    public const string TrueNorthUsage = "drg.true_north_usage";
    public const string PositionalRecovery = "drg.positional_recovery";

    public const string WyrmwindThrust = "drg.wyrmwind_thrust";
    public const string DotMaintenance = "drg.dot_maintenance";
    public const string AoeRotation = "drg.aoe_rotation";

    public static readonly string[] AllConcepts = new[]
    {
        EyeGauge, LifeOfDragon, FirstmindsFocus, PowerSurge, ComboBasics,
        LanceCharge, BattleLitany, LifeSurge, BurstWindow, BuffAlignment,
        HighJump, MirageDive, SpineshatterDive, DragonfireDive, AnimationLock,
        Geirskogul, Nastrond, Stardiver, LifeOptimization,
        Positionals, TrueNorthUsage, PositionalRecovery,
        WyrmwindThrust, DotMaintenance, AoeRotation,
    };
}

public static class MchConcepts
{
    public const string HeatGauge = "mch.heat_gauge";
    public const string BatteryGauge = "mch.battery_gauge";
    public const string GaugeOvercapping = "mch.gauge_overcapping";
    public const string GaugeInteractions = "mch.gauge_interactions";

    public const string HyperchargeActivation = "mch.hypercharge_activation";
    public const string OverheatedState = "mch.overheated_state";
    public const string HeatBlastRotation = "mch.heat_blast_rotation";
    public const string OgcdWeaving = "mch.ogcd_weaving";
    public const string HyperchargeTiming = "mch.hypercharge_timing";

    public const string WildfirePlacement = "mch.wildfire_placement";
    public const string WildfireAlignment = "mch.wildfire_alignment";
    public const string BurstPartySync = "mch.burst_party_sync";
    public const string PhaseAwareness = "mch.phase_awareness";

    public const string DrillPriority = "mch.drill_priority";
    public const string AirAnchorUsage = "mch.air_anchor_usage";
    public const string ChainSawUsage = "mch.chain_saw_usage";
    public const string ProcTracking = "mch.proc_tracking";

    public const string QueenSummoning = "mch.queen_summoning";
    public const string BatteryAccumulation = "mch.battery_accumulation";
    public const string QueenDamageScaling = "mch.queen_damage_scaling";

    public const string ReassemblePriority = "mch.reassemble_priority";
    public const string ReassembleCharges = "mch.reassemble_charges";
    public const string InterruptUsage = "mch.interrupt_usage";

    public const string AoeRotation = "mch.aoe_rotation";
    public const string TargetCountThreshold = "mch.target_count_threshold";

    public static readonly string[] AllConcepts = new[]
    {
        HeatGauge, BatteryGauge, GaugeOvercapping, GaugeInteractions,
        HyperchargeActivation, OverheatedState, HeatBlastRotation, OgcdWeaving, HyperchargeTiming,
        WildfirePlacement, WildfireAlignment, BurstPartySync, PhaseAwareness,
        DrillPriority, AirAnchorUsage, ChainSawUsage, ProcTracking,
        QueenSummoning, BatteryAccumulation, QueenDamageScaling,
        ReassemblePriority, ReassembleCharges, InterruptUsage,
        AoeRotation, TargetCountThreshold,
    };
}

public static class BrdConcepts
{
    public const string SongRotation = "brd.song_rotation";
    public const string WanderersMinuet = "brd.wanderers_minuet";
    public const string MagesBallad = "brd.mages_ballad";
    public const string ArmysPaeon = "brd.armys_paeon";

    public const string RepertoireStacks = "brd.repertoire_stacks";
    public const string PitchPerfect = "brd.pitch_perfect";
    public const string SongSwitching = "brd.song_switching";

    public const string SoulVoiceGauge = "brd.soul_voice_gauge";
    public const string ApexArrow = "brd.apex_arrow";
    public const string BlastArrow = "brd.blast_arrow";
    public const string SoulVoiceOvercapping = "brd.soul_voice_overcapping";

    public const string StraightShotReady = "brd.straight_shot_ready";
    public const string RefulgentArrow = "brd.refulgent_arrow";
    public const string Barrage = "brd.barrage";
    public const string ResonantArrow = "brd.resonant_arrow";

    public const string CausticBite = "brd.caustic_bite";
    public const string Stormbite = "brd.stormbite";
    public const string IronJaws = "brd.iron_jaws";

    public const string RagingStrikes = "brd.raging_strikes";
    public const string BattleVoice = "brd.battle_voice";
    public const string RadiantFinale = "brd.radiant_finale";
    public const string RadiantEncore = "brd.radiant_encore";

    public const string EmpyrealArrow = "brd.empyreal_arrow";
    public const string BloodletterManagement = "brd.bloodletter_management";
    public const string PartyUtility = "brd.party_utility";

    public static readonly string[] AllConcepts = new[]
    {
        SongRotation, WanderersMinuet, MagesBallad, ArmysPaeon,
        RepertoireStacks, PitchPerfect, SongSwitching,
        SoulVoiceGauge, ApexArrow, BlastArrow, SoulVoiceOvercapping,
        StraightShotReady, RefulgentArrow, Barrage, ResonantArrow,
        CausticBite, Stormbite, IronJaws,
        RagingStrikes, BattleVoice, RadiantFinale, RadiantEncore,
        EmpyrealArrow, BloodletterManagement, PartyUtility,
    };
}

public static class DncConcepts
{
    public const string StandardStep = "dnc.standard_step";
    public const string TechnicalStep = "dnc.technical_step";
    public const string DanceExecution = "dnc.dance_execution";
    public const string DanceTimers = "dnc.dance_timers";

    public const string SilkenSymmetry = "dnc.silken_symmetry";
    public const string SilkenFlow = "dnc.silken_flow";
    public const string ThreefoldFan = "dnc.threefold_fan";
    public const string FourfoldFan = "dnc.fourfold_fan";

    public const string EspritGauge = "dnc.esprit_gauge";
    public const string SaberDance = "dnc.saber_dance";
    public const string EspritOvercapping = "dnc.esprit_overcapping";

    public const string FeatherGauge = "dnc.feather_gauge";
    public const string FanDanceUsage = "dnc.fan_dance_usage";
    public const string FeatherOvercapping = "dnc.feather_overcapping";

    public const string Devilment = "dnc.devilment";
    public const string Flourish = "dnc.flourish";
    public const string BurstAlignment = "dnc.burst_alignment";
    public const string PartyBurstSync = "dnc.party_burst_sync";

    public const string StarfallDance = "dnc.starfall_dance";
    public const string FinishingMove = "dnc.finishing_move";
    public const string LastDance = "dnc.last_dance";
    public const string Tillana = "dnc.tillana";

    public const string ClosedPosition = "dnc.closed_position";
    public const string ShieldSamba = "dnc.shield_samba";
    public const string PartyUtility = "dnc.party_utility";

    public static readonly string[] AllConcepts = new[]
    {
        StandardStep, TechnicalStep, DanceExecution, DanceTimers,
        SilkenSymmetry, SilkenFlow, ThreefoldFan, FourfoldFan,
        EspritGauge, SaberDance, EspritOvercapping,
        FeatherGauge, FanDanceUsage, FeatherOvercapping,
        Devilment, Flourish, BurstAlignment, PartyBurstSync,
        StarfallDance, FinishingMove, LastDance, Tillana,
        ClosedPosition, ShieldSamba, PartyUtility,
    };
}

public static class SmnConcepts
{
    public const string AetherflowStacks = "smn.aetherflow_stacks";
    public const string EnergyDrainUsage = "smn.energy_drain_usage";
    public const string AetherflowTiming = "smn.aetherflow_timing";
    public const string FesterNecrotize = "smn.fester_necrotize";

    public const string AttunementSystem = "smn.attunement_system";
    public const string IfritPhase = "smn.ifrit_phase";
    public const string TitanPhase = "smn.titan_phase";
    public const string GarudaPhase = "smn.garuda_phase";
    public const string PrimalOrder = "smn.primal_order";

    public const string CrimsonCyclone = "smn.crimson_cyclone";
    public const string MountainBuster = "smn.mountain_buster";
    public const string Slipstream = "smn.slipstream";
    public const string FavorTiming = "smn.favor_timing";

    public const string DemiPhases = "smn.demi_phases";
    public const string BahamutPhase = "smn.bahamut_phase";
    public const string PhoenixPhase = "smn.phoenix_phase";
    public const string SolarBahamutPhase = "smn.solar_bahamut_phase";

    public const string Enkindle = "smn.enkindle";
    public const string AstralFlow = "smn.astral_flow";
    public const string SearingLight = "smn.searing_light";
    public const string SearingFlash = "smn.searing_flash";

    public const string RuinSpells = "smn.ruin_spells";
    public const string RuinIvProcs = "smn.ruin_iv_procs";
    public const string AoeRotation = "smn.aoe_rotation";
    public const string PartyCoordination = "smn.party_coordination";

    public static readonly string[] AllConcepts = new[]
    {
        AetherflowStacks, EnergyDrainUsage, AetherflowTiming, FesterNecrotize,
        AttunementSystem, IfritPhase, TitanPhase, GarudaPhase, PrimalOrder,
        CrimsonCyclone, MountainBuster, Slipstream, FavorTiming,
        DemiPhases, BahamutPhase, PhoenixPhase, SolarBahamutPhase,
        Enkindle, AstralFlow, SearingLight, SearingFlash,
        RuinSpells, RuinIvProcs, AoeRotation, PartyCoordination,
    };
}

public static class BlmConcepts
{
    public const string AstralFire = "blm.astral_fire";
    public const string UmbralIce = "blm.umbral_ice";
    public const string ElementTimer = "blm.element_timer";
    public const string Enochian = "blm.enochian";
    public const string ElementTransitions = "blm.element_transitions";

    public const string UmbralHearts = "blm.umbral_hearts";
    public const string PolyglotStacks = "blm.polyglot_stacks";
    public const string AstralSoul = "blm.astral_soul";
    public const string GaugeOvercapping = "blm.gauge_overcapping";
    public const string MpManagement = "blm.mp_management";

    public const string FirestarterProc = "blm.firestarter_proc";
    public const string ThunderheadProc = "blm.thunderhead_proc";
    public const string ProcPriority = "blm.proc_priority";
    public const string ParadoxMechanic = "blm.paradox_mechanic";

    public const string FirePhase = "blm.fire_phase";
    public const string IcePhase = "blm.ice_phase";
    public const string FireIvSpam = "blm.fire_iv_spam";
    public const string DespairTiming = "blm.despair_timing";
    public const string ThunderDot = "blm.thunder_dot";

    public const string LeyLines = "blm.ley_lines";
    public const string Triplecast = "blm.triplecast";
    public const string Manafont = "blm.manafont";

    public const string MovementOptimization = "blm.movement_optimization";
    public const string XenoglossyUsage = "blm.xenoglossy_usage";
    public const string AoeRotation = "blm.aoe_rotation";

    public static readonly string[] AllConcepts = new[]
    {
        AstralFire, UmbralIce, ElementTimer, Enochian, ElementTransitions,
        UmbralHearts, PolyglotStacks, AstralSoul, GaugeOvercapping, MpManagement,
        FirestarterProc, ThunderheadProc, ProcPriority, ParadoxMechanic,
        FirePhase, IcePhase, FireIvSpam, DespairTiming, ThunderDot,
        LeyLines, Triplecast, Manafont,
        MovementOptimization, XenoglossyUsage, AoeRotation,
    };
}

public static class RdmConcepts
{
    public const string BlackMana = "rdm.black_mana";
    public const string WhiteMana = "rdm.white_mana";
    public const string ManaBalance = "rdm.mana_balance";
    public const string ManaImbalance = "rdm.mana_imbalance";
    public const string ManaOvercap = "rdm.mana_overcap";

    public const string DualcastMechanic = "rdm.dualcast_mechanic";
    public const string DualcastConsumption = "rdm.dualcast_consumption";
    public const string Acceleration = "rdm.acceleration";
    public const string SwiftcastUsage = "rdm.swiftcast_usage";

    public const string VerfireProc = "rdm.verfire_proc";
    public const string VerstoneProc = "rdm.verstone_proc";
    public const string ProcPriority = "rdm.proc_priority";
    public const string ProcFishing = "rdm.proc_fishing";

    public const string MeleeEntry = "rdm.melee_entry";
    public const string ComboProgression = "rdm.combo_progression";
    public const string ComboTimer = "rdm.combo_timer";
    public const string MeleePositioning = "rdm.melee_positioning";

    public const string FinisherSelection = "rdm.finisher_selection";
    public const string ScorchResolution = "rdm.scorch_resolution";
    public const string GrandImpact = "rdm.grand_impact";
    public const string FinisherProcs = "rdm.finisher_procs";

    public const string Embolden = "rdm.embolden";
    public const string Manafication = "rdm.manafication";
    public const string OgcdWeaving = "rdm.ogcd_weaving";
    public const string AoeRotation = "rdm.aoe_rotation";

    public static readonly string[] AllConcepts = new[]
    {
        BlackMana, WhiteMana, ManaBalance, ManaImbalance, ManaOvercap,
        DualcastMechanic, DualcastConsumption, Acceleration, SwiftcastUsage,
        VerfireProc, VerstoneProc, ProcPriority, ProcFishing,
        MeleeEntry, ComboProgression, ComboTimer, MeleePositioning,
        FinisherSelection, ScorchResolution, GrandImpact, FinisherProcs,
        Embolden, Manafication, OgcdWeaving, AoeRotation,
    };
}

public static class PctConcepts
{
    public const string PaletteGauge = "pct.palette_gauge";
    public const string WhitePaint = "pct.white_paint";
    public const string BlackPaint = "pct.black_paint";
    public const string ComboBasics = "pct.combo_basics";
    public const string SubtractiveCombo = "pct.subtractive_combo";

    public const string CreatureMotifs = "pct.creature_motifs";
    public const string WeaponCanvas = "pct.weapon_canvas";
    public const string LandscapeCanvas = "pct.landscape_canvas";
    public const string CanvasPrepull = "pct.canvas_prepull";

    public const string LivingMuse = "pct.living_muse";
    public const string StrikingMuse = "pct.striking_muse";
    public const string StarryMuse = "pct.starry_muse";
    public const string MuseTiming = "pct.muse_timing";

    public const string SubtractivePalette = "pct.subtractive_palette";
    public const string MonochromaticTones = "pct.monochromatic_tones";
    public const string PaletteSpending = "pct.palette_spending";
    public const string FinisherPriority = "pct.finisher_priority";

    public const string HolyInWhite = "pct.holy_in_white";
    public const string CometInBlack = "pct.comet_in_black";
    public const string RainbowDrip = "pct.rainbow_drip";

    public const string StarryMuseBurst = "pct.starry_muse_burst";
    public const string HammerCombo = "pct.hammer_combo";
    public const string AoeRotation = "pct.aoe_rotation";
    public const string MovementOptimization = "pct.movement_optimization";
    public const string PartyCoordination = "pct.party_coordination";

    public static readonly string[] AllConcepts = new[]
    {
        PaletteGauge, WhitePaint, BlackPaint, ComboBasics, SubtractiveCombo,
        CreatureMotifs, WeaponCanvas, LandscapeCanvas, CanvasPrepull,
        LivingMuse, StrikingMuse, StarryMuse, MuseTiming,
        SubtractivePalette, MonochromaticTones, PaletteSpending, FinisherPriority,
        HolyInWhite, CometInBlack, RainbowDrip,
        StarryMuseBurst, HammerCombo, AoeRotation, MovementOptimization, PartyCoordination,
    };
}

public sealed class LessonRecommendation
{
    public LessonDefinition Lesson { get; init; } = null!;

    public string Reason { get; init; } = string.Empty;

    /// <summary>0-100, higher is more urgent.</summary>
    public int Priority { get; init; }

    public IssueType[] TriggeringIssues { get; init; } = Array.Empty<IssueType>();

    public string[] StrugglingConcepts { get; init; } = Array.Empty<string>();

    public bool IsMasteryDriven { get; init; }

    public string PriorityLevel => Priority switch
    {
        >= 80 => "HIGH",
        >= 60 => "MEDIUM",
        _ => "LOW"
    };
}

public sealed record LearningPathRecommendation
{
    /// <summary>Null when all lessons are complete.</summary>
    public string? RecommendedLessonId { get; init; }

    public string Reason { get; init; } = string.Empty;

    public LearningPathReason ReasonType { get; init; }

    public int CompletedLessons { get; init; }

    public int TotalLessons { get; init; }

    public SkillLevel SkillLevel { get; init; }

    public string[] StrugglingConcepts { get; init; } = Array.Empty<string>();
}

public enum LearningPathReason
{
    StartFromBeginning,

    ContinueProgress,

    AddressStrugglingConcept,

    ReviewForMastery,

    AllComplete,
}

public static class IssueConceptMapping
{
    /// <summary>Patterns match by substring of the concept id.</summary>
    public static readonly IReadOnlyDictionary<IssueType, (string[] ConceptPatterns, int BasePriority, string ReasonTemplate)> Mappings =
        new Dictionary<IssueType, (string[], int, string)>
        {
            [IssueType.PartyDeath] = (
                new[] { "emergency_healing", "benediction", "lustrate", "essential_dignity", "haima" },
                90,
                "Party members died during the fight"),

            [IssueType.AbilityUnused] = (
                new[] { "ogcd_weaving", "lily_management", "aetherflow", "addersgall", "card_management" },
                80,
                "Key abilities went unused"),

            [IssueType.NearDeath] = (
                new[] { "proactive_healing", "tank_priority", "healing_priority", "shield_timing" },
                75,
                "Party members dropped to critical HP"),

            [IssueType.GcdDowntime] = (
                new[] { "dps_optimization", "glare_priority", "dot_maintenance", "kardia" },
                70,
                "GCD uptime was below optimal"),

            [IssueType.CooldownDrift] = (
                new[] { "ogcd_weaving", "assize", "divine_benison", "aetherflow_refresh", "earthly_star" },
                65,
                "Cooldowns drifted from optimal timing"),

            [IssueType.HighOverheal] = (
                new[] { "ogcd_weaving", "proactive_healing", "lily_management", "shield_timing" },
                60,
                "Overheal percentage was high"),

            [IssueType.ResourceCapped] = (
                new[] { "lily_management", "blood_lily", "aetherflow_management", "addersgall_management", "card_management" },
                55,
                "Resources were capped (lilies, aetherflow, etc.)"),
        };
}
