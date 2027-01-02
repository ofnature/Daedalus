using System.Collections.Generic;

namespace Daedalus.Data;

public readonly record struct PhantomActionDef(uint ActionId, string Name, PhantomJob Job, byte RequiredLevel)
{
    /// <summary>Usable only while the matching proc status is up (Oracle cards after Predict, Dancer steps after Dance).</summary>
    public bool RequiresProc { get; init; }
}

/// <summary>
/// Phantom action catalog. Ids from RSR's generated action table; the original jobs use
/// 41588-41651, Mystic Knight, Gladiator and Dancer use 46590-46605.
/// </summary>
public static class PhantomActions
{
    /// <summary>
    /// Party buffs mapped to the status they grant. Their recasts are far shorter than their
    /// durations, so they are paced on the status being down.
    /// </summary>
    public static readonly IReadOnlyDictionary<uint, uint> PartyBuffStatusByAction =
        new Dictionary<uint, uint>
        {
            [41608] = 4247, // Offensive Aria
            [41607] = 4246, // Mighty March
            [41610] = 4249, // Hero's Rime
            [41611] = 4251, // Battle Bell
            [41619] = 4257, // Ringing Respite
            [41599] = 4240, // Phantom Aim
            [46590] = 4788, // Magic Shell
        };

    public static readonly IReadOnlyList<PhantomActionDef> All =
    [
        // Freelancer levels come from the mastery count, so unlocks run past 6.
        new(41650, "Occult Resuscitation", PhantomJob.Freelancer, 5),
        new(41651, "Occult Treasuresight", PhantomJob.Freelancer, 10),
        // One cast at a Knowledge Crystal grants the Knight, Monk, Bard and Dancer buffs to self
        // and nearby party, each gated on that job's level (as in PhantomBuffs).
        new(46606, "Inquiring Mind", PhantomJob.Freelancer, 15),

        new(41588, "Phantom Guard", PhantomJob.Knight, 1),
        new(41589, "Pray", PhantomJob.Knight, 2),
        new(41590, "Occult Heal", PhantomJob.Knight, 3),
        new(41591, "Pledge", PhantomJob.Knight, 6),

        new(41592, "Rage", PhantomJob.Berserker, 1),
        new(41594, "Deadly Blow", PhantomJob.Berserker, 2),

        new(41595, "Phantom Kick", PhantomJob.Monk, 1),
        new(41596, "Occult Counter", PhantomJob.Monk, 2),
        new(41597, "Counterstance", PhantomJob.Monk, 3),
        new(41598, "Occult Chakra", PhantomJob.Monk, 5),

        new(41599, "Phantom Aim", PhantomJob.Ranger, 1),
        new(41600, "Occult Featherfoot", PhantomJob.Ranger, 2),
        new(41601, "Occult Falcon", PhantomJob.Ranger, 4),
        new(41602, "Occult Unicorn", PhantomJob.Ranger, 6),

        new(41603, "Mineuchi", PhantomJob.Samurai, 1),
        new(41604, "Shirahadori", PhantomJob.Samurai, 2),
        new(41605, "Iainuki", PhantomJob.Samurai, 3),
        new(41606, "Zeninage", PhantomJob.Samurai, 4),

        new(41608, "Offensive Aria", PhantomJob.Bard, 1),
        new(41609, "Romeo's Ballad", PhantomJob.Bard, 2),
        new(41607, "Mighty March", PhantomJob.Bard, 3),
        new(41610, "Hero's Rime", PhantomJob.Bard, 4),

        // Geomancer Lv.2 buffs are weather-gated: the game offers only the one for the current weather.
        new(41611, "Battle Bell", PhantomJob.Geomancer, 1),
        new(41613, "Sunbath", PhantomJob.Geomancer, 2),
        new(41614, "Cloudy Caress", PhantomJob.Geomancer, 2),
        new(41615, "Blessed Rain", PhantomJob.Geomancer, 2),
        new(41616, "Misty Mirage", PhantomJob.Geomancer, 2),
        new(41617, "Hasty Mirage", PhantomJob.Geomancer, 2),
        new(41618, "Aetherial Gain", PhantomJob.Geomancer, 2),
        new(41619, "Ringing Respite", PhantomJob.Geomancer, 3),
        new(41620, "Suspend", PhantomJob.Geomancer, 4),

        new(41621, "Occult Slowga", PhantomJob.TimeMage, 1),
        new(41623, "Occult Comet", PhantomJob.TimeMage, 2),
        new(41624, "Occult Mage Masher", PhantomJob.TimeMage, 3),
        new(41622, "Occult Dispel", PhantomJob.TimeMage, 4),
        new(41625, "Occult Quick", PhantomJob.TimeMage, 5),

        new(41626, "Phantom Fire", PhantomJob.Cannoneer, 1),
        new(41627, "Holy Cannon", PhantomJob.Cannoneer, 2),
        new(41628, "Dark Cannon", PhantomJob.Cannoneer, 3),
        new(41629, "Shock Cannon", PhantomJob.Cannoneer, 4),
        new(41630, "Silver Cannon", PhantomJob.Cannoneer, 6),

        // Occult Potion and Occult Ether both consume an Occult Potion item.
        new(41631, "Occult Potion", PhantomJob.Chemist, 1),
        new(41633, "Occult Ether", PhantomJob.Chemist, 2),
        new(41634, "Revive", PhantomJob.Chemist, 3),
        new(41635, "Occult Elixir", PhantomJob.Chemist, 4),

        new(41636, "Predict", PhantomJob.Oracle, 1),
        new(41637, "Phantom Judgment", PhantomJob.Oracle, 1) { RequiresProc = true },
        new(41638, "Cleansing", PhantomJob.Oracle, 1) { RequiresProc = true },
        new(41639, "Blessing", PhantomJob.Oracle, 1) { RequiresProc = true },
        new(41640, "Starfall", PhantomJob.Oracle, 1) { RequiresProc = true },
        new(41641, "Recuperation", PhantomJob.Oracle, 2),
        new(41642, "Phantom Doom", PhantomJob.Oracle, 3),
        new(41643, "Phantom Rejuvenation", PhantomJob.Oracle, 4),
        new(41644, "Invulnerability", PhantomJob.Oracle, 5),

        new(41646, "Occult Sprint", PhantomJob.Thief, 1),
        new(41645, "Steal", PhantomJob.Thief, 2),
        new(41647, "Vigilance", PhantomJob.Thief, 3),
        new(41648, "Trap Detection", PhantomJob.Thief, 4),
        new(41649, "Pilfer Weapon", PhantomJob.Thief, 5),

        new(46591, "Sundering Spellblade", PhantomJob.MysticKnight, 1),
        new(46590, "Magic Shell", PhantomJob.MysticKnight, 2),
        new(46592, "Holy Spellblade", PhantomJob.MysticKnight, 3),
        new(46593, "Blazing Spellblade", PhantomJob.MysticKnight, 4),

        new(46594, "Finisher", PhantomJob.Gladiator, 1),
        new(46595, "Defend", PhantomJob.Gladiator, 2),
        new(46596, "Long Reach", PhantomJob.Gladiator, 3),
        new(46597, "Bladeblitz", PhantomJob.Gladiator, 4),

        new(46598, "Dance", PhantomJob.Dancer, 1),
        new(46599, "Phantom Sword Dance", PhantomJob.Dancer, 1) { RequiresProc = true },
        new(46600, "Tempting Tango", PhantomJob.Dancer, 1) { RequiresProc = true },
        new(46601, "Jitterbug", PhantomJob.Dancer, 1) { RequiresProc = true },
        new(46602, "Mystery Waltz", PhantomJob.Dancer, 1) { RequiresProc = true },
        new(46603, "Quickstep", PhantomJob.Dancer, 2),
        new(46604, "Steadfast Stance", PhantomJob.Dancer, 3),
        new(46605, "Mesmerize", PhantomJob.Dancer, 4),

        // Phantom Ninja: every action is an ability (oGCD). Lv.5 is the First Strike trait, nothing to press.
        new(49062, "Fuma Shuriken", PhantomJob.PhantomNinja, 1),    // 230 potency, 60s, single target
        new(49063, "Smoke", PhantomJob.PhantomNinja, 2),            // +20% evasion, 90s, 5s recast
        new(49064, "Lightning Scroll", PhantomJob.PhantomNinja, 3), // 150 (195 lightning-weak), 5y AoE, 60s
        new(49065, "Flame Scroll", PhantomJob.PhantomNinja, 4),     // 150 (195 fire-weak), 5y AoE, 60s
        new(49066, "Image", PhantomJob.PhantomNinja, 6),            // 3 stacks, nullifies most physical, 30s

        // Phantom Blue Mage actions are learned from enemies: these levels are the Occult Learning
        // trait tiers, and the duty-bar slot proves the action is known. Aero I/II/III are grades
        // of one button, so only the best learned one is fired.
        new(49085, "Occult Aero", PhantomJob.PhantomBlueMage, 1),          // wind, 150 (195 vs wind-weak), 30s
        new(49086, "Occult Missile", PhantomJob.PhantomBlueMage, 1),       // 35% chance of 75% current HP, 30s
        new(49087, "Occult Aqua Breath", PhantomJob.PhantomBlueMage, 1),   // unaspected 300, 5y AoE, 60s
        new(49088, "Occult Mighty Guard", PhantomJob.PhantomBlueMage, 2),  // party 20% mit 15s, 20y, 120s
        new(49089, "Occult Aero II", PhantomJob.PhantomBlueMage, 2),       // wind, upgrade of Aero
        // Lv.3 pair inferred from the Learning III trait tier.
        new(49090, "Occult White Wind", PhantomJob.PhantomBlueMage, 3),    // party heal equal to own current HP, 150s
        new(49091, "Occult Aero III", PhantomJob.PhantomBlueMage, 3),      // wind, top grade

        // Phantom Red Mage: Fire II, Blizzard II and Thunder II share one 30s recast, so the target's
        // weakness picks one (300, 390 on a match). Lv.6 is the Dualcast trait.
        new(49092, "Occult Fire II", PhantomJob.PhantomRedMage, 1),      // fire
        new(49093, "Occult Cure II", PhantomJob.PhantomRedMage, 2),      // 40,000 cure potency, 1500 MP
        new(49094, "Occult Libra", PhantomJob.PhantomRedMage, 3),        // reveals elemental affinity, 120s
        new(49095, "Occult Blizzard II", PhantomJob.PhantomRedMage, 4),  // ice
        // Level 5: the five actions are Lv.1-5 and the Dualcast trait is Lv.6.
        new(49096, "Occult Thunder II", PhantomJob.PhantomRedMage, 5),   // lightning

        // Phantom Dragoon: three actions plus a Lv.4 trait. Occult Jump is a weaponskill, the other two are abilities.
        new(49077, "Occult Jump", PhantomJob.PhantomDragoon, 1),  // 400 potency + 60% damage taken down 2s
        new(49078, "Step Forth", PhantomJob.PhantomDragoon, 2),   // 10y directional hop, 10s
        new(49079, "Lance", PhantomJob.PhantomDragoon, 3),        // 300, drains as HP, overheal becomes a 60s barrier

        // Phantom Summoner: 4s casts that haste and Dualcast do not shorten. Hellfire, Judgment Bolt
        // and Thunderstorm share one 60s recast. Thunderstorm deals wind damage.
        new(49080, "Hellfire", PhantomJob.PhantomSummoner, 1),      // fire 600/780, 12y
        new(49081, "Judgment Bolt", PhantomJob.PhantomSummoner, 2), // lightning 600/780, 12y
        new(49082, "Earthen Wall", PhantomJob.PhantomSummoner, 3),  // 40,000-potency party barrier, 20y, 120s
        new(49083, "Thunderstorm", PhantomJob.PhantomSummoner, 4),  // wind 600/780, 30y cone
        new(49084, "Megaflare", PhantomJob.PhantomSummoner, 5),     // unaspected 1,000, 15y, 90s

        // Phantom White Mage. The sheet has two Occult Cure II rows: 49067 is this one, 49093 is Red Mage's.
        new(49067, "Occult Cure II", PhantomJob.PhantomWhiteMage, 1),   // 40,000 cure, 1,500 MP
        new(49068, "Occult Cure III", PhantomJob.PhantomWhiteMage, 2),  // 30,000 cure, 15y AoE, 3,000 MP
        new(49069, "Occult Blink", PhantomJob.PhantomWhiteMage, 3),     // immune to one magic hit, 30s
        new(49070, "Occult Raise", PhantomJob.PhantomWhiteMage, 4),     // instant, works under Res Restricted
        new(49071, "Occult Holy", PhantomJob.PhantomWhiteMage, 5),      // 500 (750 vs undead), 8y, 60s

        // Phantom Black Mage: the three III-tier nukes have independent 40s recasts (400, 520 on a
        // match), so weakness only decides the order.
        new(49072, "Occult Fire III", PhantomJob.PhantomBlackMage, 1),
        new(49073, "Occult Blizzard III", PhantomJob.PhantomBlackMage, 2),
        new(49074, "Occult Thunder III", PhantomJob.PhantomBlackMage, 3),
        new(49075, "Occult Toad", PhantomJob.PhantomBlackMage, 4),   // -99% damage dealt, 20s
        new(49076, "Occult Flare", PhantomJob.PhantomBlackMage, 5),  // unaspected 500, 8y, 2.3s cast

        // Unattributed North Horn ids: 49060 Meteor, 49061 Comet. Catalog them once seen on a bar.

        // Necromancer: only actions seen on the duty bar are cataloged.
        new(49097, "Drain Touch", PhantomJob.Necromancer, 1),
        // Doom nukes: 1.5s cast, 30y line, cost 10% max HP and Doom the caster for 10s (cleared only
        // by a heal to full). Off by default, see PhantomConfig.
        // Deep Freeze, Hell Wind and Chaos Drive share one 40s recast in three elements: 300 base,
        // 390 weak, 400/520 under Drain Touch.
        new(49098, "Deep Freeze", PhantomJob.Necromancer, 2),   // ice
        new(49099, "Hell Wind", PhantomJob.Necromancer, 3),     // wind (+10% Petrify with Drain Touch)
        new(49100, "Chaos Drive", PhantomJob.Necromancer, 4),   // lightning (+Paralysis with Drain Touch)
        // Doomsday: own 120s recast, unaspected (350, 500 under Drain Touch), strips one buff under Drain Touch.
        new(49101, "Doomsday", PhantomJob.Necromancer, 5),
    ];

    /// <summary>
    /// Statuses during which the job owns the hotbar or is mid-chain. These hold the whole phantom layer.
    /// </summary>
    public static readonly IReadOnlyList<uint> LockoutStatusIds =
    [
        3670, // Reawakened (VPR)
        2688, // Overheated (MCH)
        2606, // Eukrasia (SGE)
        496,  // Mudra (NIN)
        1186, // Ten Chi Jin (NIN)
    ];

    /// <summary>
    /// Buffs that hold phantom GCDs only; oGCDs and utility still fire.
    /// </summary>
    public static readonly IReadOnlyList<uint> GcdHoldStatusIds =
    [
        1177, // Inner Release (WAR)
        3866, // Full Metal Field ready (MCH)
        851,  // Reassembled (MCH)
    ];

    /// <summary>Phantom status ids, from RSR's StatusID enum.</summary>
    public static class StatusIds
    {
        public const uint PredictionOfJudgment = 4265;
        public const uint PredictionOfCleansing = 4266;
        public const uint PredictionOfBlessing = 4267;
        public const uint PredictionOfStarfall = 4268;
        public const uint PoisedToSwordDance = 4794;
        public const uint TemptedToTango = 4795;
        public const uint Jitterbugged = 4796;
        public const uint WillingToWaltz = 4797;

        /// <summary>Dancer's Steadfast Stance barrier (10% of max HP, 30s).</summary>
        public const uint SteadfastStance = 4800;

        /// <summary>Dancer's Mesmerize, the 100s half: -10% damage dealt, +5% damage taken.</summary>
        public const uint Mesmerized = 4802;

        /// <summary>Cannoneer's Silver Cannon debuff. Mesmerized does not stack with it.</summary>
        public const uint SilverSickness = 4264;

        /// <summary>Ranger's Occult Unicorn barrier (absorbs 40,000, 30s).</summary>
        public const uint OccultUnicorn = 4243;

        /// <summary>Oracle's Recuperation: 20s, then it becomes Fortified Recuperation, which does the cleanse.</summary>
        public const uint Recuperation = 4271;
        public const uint FortifiedRecuperation = 4272;

        /// <summary>Oracle's Phantom Doom on an enemy: dead when the counter (8-60s) runs out.</summary>
        public const uint PhantomDoom = 4273;

        /// <summary>Oracle's Phantom Rejuvenation: heals the bearer and party within 30y when it expires (20s).</summary>
        public const uint PhantomRejuvenation = 4274;

        /// <summary>Thief's Vigilance (out of combat, 20s) and what it becomes on the pull: +60% critical hit rate.</summary>
        public const uint Vigilance = 4277;
        public const uint ForeseenOffense = 4278;

        /// <summary>White Mage's Occult Blink: the next magic attack does nothing (30s).</summary>
        public const uint OccultBlink = 5316;
        public const uint PentupRage = 4236;
        public const uint Invulnerability = 4275;

        /// <summary>Drain Touch self-buff: most attacks cannot drop HP below 1.</summary>
        public const uint DrainTouch = 5326;

        /// <summary>Doom that Deep Freeze puts on the caster (10s). Only a heal to full HP removes it.</summary>
        public const uint DoomDispelledByFullHeal = 1769;

        /// <summary>Target debuff that boosts ice-aspected phantom damage (Deep Freeze).</summary>
        public const uint IceWeakness = 5323;

        public const uint Smoke = 5327;
    }

    /// <summary>
    /// Every status row named "Dualcast". 5438 is probably the phantom one, so the whole set is
    /// matched; callers exclude a Red Mage main job, whose Dualcast belongs to its own rotation.
    /// </summary>
    public static readonly IReadOnlyList<uint> DualcastStatusIds = [5438, 1249, 1378, 1393, 1798];

    /// <summary>
    /// Enemy buffs Occult Dispel is used on (RSR's PhantomDispellable list): Damage Up (1161, 61),
    /// Dark Defenses (4355), Magic Damage Up (2556), Evasion Up (1706).
    /// </summary>
    public static readonly IReadOnlyList<uint> DispellableStatusIds = [1161, 61, 4355, 2556, 1706];

    /// <summary>
    /// Instant-cast buffs Occult Quick would overlap (RSR's SwiftcastStatus list): Swiftcast,
    /// Triplecast, Dualcast (both rows), Occult Quick itself, Lost Chainspell.
    /// </summary>
    public static readonly IReadOnlyList<uint> InstantCastStatusIds = [167, 1211, 1249, 5438, 4260, 2560];

    /// <summary>
    /// Red Mage burst states RSR will not spend a Quick in: Manafication, Embolden, Magicked Swordplay,
    /// Grand Impact Ready.
    /// </summary>
    public static readonly IReadOnlyList<uint> RedMageBurstStatusIds = [1971, 1239, 3875, 3877];

    /// <summary>Every status row named "Slow". Occult Slowga has no row of its own, so any of these counts.</summary>
    public static readonly IReadOnlyList<uint> SlowStatusIds =
        [9, 10, 193, 442, 561, 1346, 1509, 2246, 3464, 3493];

    public static IReadOnlyList<PhantomActionDef> ForJob(PhantomJob job)
    {
        var result = new List<PhantomActionDef>();
        foreach (var def in All)
        {
            if (def.Job == job)
                result.Add(def);
        }

        return result;
    }
}
