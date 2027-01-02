# Changelog

All notable changes to Daedalus will be documented in this file.

<!-- LATEST-START -->
## v0.1.148 — 2027-01-02

### Tanks — interrupts
- **Dark Knight now interrupts with party coordination off.** That is the default setting, and with it Interject and
  Low Blow never went out.
- **Warrior, Dark Knight and Paladin use Low Blow from level 12** instead of waiting for Interject at 18.
- **Gunbreaker falls back to Low Blow** when Interject is on cooldown.

### All jobs — AoE combos finish when the pack thins out
- **Warrior, Gunbreaker, Viper, Ninja, Dancer and Dragoon now finish an AoE combo they have started**, even if enemies
  die in the middle of it. Before, the finisher was dropped.

### Healers — raised and stunned party members
- **Healers no longer skip a stunned party member**, and no longer spend heals on someone who was just raised and is
  still immune.

### Party coordination
- **Dark Missionary and Heart of Light are now coordinated** like the other party mitigations.
- **Warriors are no longer counted as shielded** just for having Surging Tempest up.

### Settings and windows
- **Nine sliders now save the value you set**, including vNav Flex, the ranged stand distances, the ether and potion
  thresholds and the Sheltron overcap. They used to save the previous value.
- **The Occult Cure II and Deep Freeze HP sliders work again** instead of snapping to their minimum.
- **Overheal is no longer overstated** in the parser and analytics.
- **Training quiz suggestions open the right lesson**, and Dream Within a Dream counts toward Ninja progress.
- **Boss timeline predictions reset between pulls.**
- **A failed FFLogs character lookup waits a minute before trying again** instead of retrying nonstop.

### Occult Crescent
- **Enemy data refreshed** from recent runs: higher max HP on 14 enemies and three more Critical Encounter tags.

<!-- LATEST-END -->

## v0.1.147 — 2027-01-02

### All jobs — GCD timing
- **A GCD that landed is no longer treated as "not cast".** When the game fired a queued GCD on the exact frame the
  previous one ended, Daedalus missed that a new GCD had started. It then held back the next GCD instead of queueing
  it, so it went out late, and turned you toward the target for no reason. The Debug Log also showed those GCDs as
  "submitted but not cast".

### Tanks — long cooldowns kept for the hits a fight calls (with Minerva)
- **When Minerva is the boss engine and the fight announces every hit that needs a long cooldown** (the Final Verse,
  Quantum, is the first), tanks no longer spend those cooldowns on damage already taken or on a pack, and two bosses
  are no longer treated as a pack to hold.
- **Warrior meets each announced hit with Bloodwhetting and one long cooldown**, Rampart before Vengeance, so the next
  hit seconds later still has the other. With Holmgang on cooldown, a hit that wanted it gets everything.
- Needs Minerva v0.1.5 or later; with another boss engine nothing changes.

### Occult Crescent — pot coffer hunt removed
- **The pot coffer hunt readout and its map are gone from the Debug window (Duty tab).** The coffer finder is being
  rebuilt in Mercury, where it narrows the FATE's known coffer spots with each Magical Elixir hint, as it already does
  for the Eureka bunnies. The pot FATE timers in the Occult window stay.

## v0.1.146 — 2027-01-02

### Gear — the meld optimizer has moved to Charon
- **Melding now lives in Charon** (its Melds tab, from Charon v0.1.82), where it also plans crafter and gatherer melds. The Analytics ▸
  Melding tab and the `/daedalus meld` and `/daedalus dumpgear` commands are gone from Daedalus.

## v0.1.145 — 2026-12-18

### Edge dock — the Control tab's text fits
- **The option descriptions in the Control tab now wrap** instead of running off the edge of the pop-out.

## v0.1.144 — 2026-12-12

### Targeting — a Manual Targeting switch
- **New "Manual Targeting" checkbox** in the Control window and on the FATE sync row of the Party
  Coordination window. On, the toon attacks only the enemy you have targeted, pulled or not, and switches
  when you switch; a tank throws its ranged attack at a target outside melee, so clicking through several
  mobs pulls them together. When your target dies in a fight the next mob is selected for you.
- It is the "Current Target" enemy strategy under a plainer name. Unticking it returns to the strategy you
  had before; the first hit of a pull is still yours, since tanks do not attack out of combat.
- It changes only the toon whose window it is. Nothing is sent to the other toons.

### Edge dock — a Control tab
- **New "Control" tab** that pops out the Control window: auto movement, manual targeting and the tank
  options. It shows wherever the edge dock is on; turn it off or pick its edge in Settings ▸ General, and
  drag it like the other tabs.

## v0.1.143 — 2026-12-12

### Tanks — the loose-mob pickup is for your own toons only
- **"Pick Up Loose Mobs" now only acts when the mob is on one of your other toons**: a character on the LAN
  Party roster that is not a tank. Party members who are not on the roster, Trust allies and strangers are no
  longer picked up for, so the pickup stays out of ordinary duty runs. It needs the LAN coordinator on; with
  it off the option does nothing.
- **Tanks no longer throw at a stranger's mob.** "Tag Adds While Moving" and the ranged filler between packs
  took any mob in range, including one chasing a player outside your party past the group; in Eureka that
  brought the mob in. A mob that is on a player outside your party is now left alone unless you target it
  yourself.

### Astrologian — Earthly Star is set off before an unpulled mob walks into it
- **A placed star now detonates early when a mob that is in no fight comes within 8 yalms of its edge.** The
  star sits for up to 20 seconds and then bursts by itself over 20 yalms, and the check made when it is placed
  cannot see a mob that wanders up afterwards. In one Eureka Hydatos afternoon three of 65 stars burst on a
  mob nobody was fighting, one of them a pack of three.
- **The star is not placed while an unpulled mob is within 28 yalms of the spot** (was 20).
- Both follow "Keep area attacks off unpulled mobs" (Settings ▸ General ▸ Targeting); with that off nothing
  changes.
- Not covered: a mob that appears inside the star, or gets inside before the detonation can be woven in.

## v0.1.142 — 2026-12-08

### Tanks — a mob on a healer or DPS gets picked up
- **The tank now throws its ranged attack at any mob that is hitting a healer or DPS.** Tomahawk, Shield Lob,
  Unmend or Lightning Shot goes out ahead of everything else when a mob within 20 yalms is on a party member
  who is not a tank and stands outside the tank's melee reach. It fires standing still, in the middle of a
  combo (the combo is lost) and with no target selected. Before, the ranged tag only fired while the tank was
  moving inside a duty, so a tank standing on its own target left a second mob on the healers; in Eureka Pyros
  that mob killed the astrologian four seconds after its first hit.
- **The same mob is not thrown at again for 5 seconds**, so a mob that cannot be turned does not take every
  attack.
- **"Pick Up Loose Mobs"** in the Control window's Tank section, on by default. It stands down while
  "Ignore Adds With Co-Tank" is on and another tank is in the party.
- Not covered: a mob inside the tank's melee reach is left to its area attacks, a mob further than 20 yalms or
  out of sight is not reached, and Provoke is still only used on the tank's own target.

## v0.1.141 — 2026-12-07

### Targeting — "Keep area attacks off unpulled mobs" is now on by default
- **The option is on for everyone, existing characters included.** It is switched on once when this version
  first loads, so nobody has to find it on every character. Off, a stray splash kept bringing the mob next to
  the fight onto healers and casters.
- **Turn it off where pulling more is the point** (Settings ▸ General ▸ Targeting): mob farming, where it now
  takes one mob at a time, and FATEs, where area attacks wait until the untouched mobs nearby have joined the
  fight. Once you turn it off it stays off.

## v0.1.140 — 2026-12-07

### Targeting — splash attacks no longer pull the mob next to your fight
- **"Keep area attacks off unpulled mobs" now covers every attack that splashes.** The option only held the
  attacks that are chosen by counting enemies (Gravity, Outburst). Attacks that splash every time were never
  checked: Hammer Stamp, Mog of the Ages, Phlegma, Ruin IV and the like each brought a fresh mob onto the
  healer or caster who cast them. Now any attack aimed at an enemy that also hits a circle around it, a line
  through it or a cone towards it is skipped while a mob in no fight at all stands in that area, and the next
  single-target attack is used instead. This applies to every job.
- **Earthly Star** is not placed while an unpulled mob stands inside its 20-yalm burst. In Eureka Pyros one
  burst reached a mob behind the party, which then killed both healers.
- The option is still off by default and set per character: Settings ▸ General ▸ Targeting. Turn it on for
  zones where mobs stand close together, such as Eureka; leave it off for mob farming.
- Not covered: a mob that walks into a star after it is placed, self-centred bursts such as Assize and
  Macrocosmos, pet attacks, and mobs that notice you by themselves.

## v0.1.139 — 2026-12-06

### Blue Mage — the rest of the spellbook
- **Most of the spellbook is now cast when you slot it.** Until now the rotation only knew the spells in its reference loadouts,
  so a levelling or home-made spellbook mostly stood there casting Water Cannon. Nothing changes for a
  spellbook that slots none of the new spells.
- **1000 Needles** is cast when your target's share of the 1,000 damage kills it (the damage is split between
  everything within 4y of you), and only on an enemy still above half health — the cast is 6 seconds.
- **Other damage spells** (Flame Thrower, Drill Cannons, Choco Meteor, Mustard Bomb, Abyssal Transfixion and
  about twenty-five more): the best one for the enemies in reach is cast when it clearly beats the usual filler, and
  carries the rotation when Sonic Boom is not slotted.
- **Whistle → Tingle → Triple Trident** is set up as one sequence, and every other physical spell waits while
  either buff is up so it cannot eat them.
- **New weaves:** Being Mortal, Sea Shanty, Shock Strike / Mountain Buster, J Kick / Quasar, Nightbloom,
  Eruption and Veil of the Whorl. Moon Flute waits for the big ones you have slotted.
- **Phantom Flurry** is channelled to the end with the finisher pressed in the last second; nothing else is
  cast during it. With Moon Flute slotted it is saved for the last seconds of the window.
- **Winged Reprobation** chains its four casts, then spends Winged Redemption on Conviction Marcato.
- **Utility:** Flying Sardine interrupts, Off-guard / Peculiar Light in a party of four or more, Magic Hammer /
  Candy Cane for MP, Blood Drain / Divination Rune when MP is low, Devour on cooldown, Hydro Pull to gather a
  spread pack for the freeze, Aetherial Spark as the bleed when Song of Torment is not slotted.
- **Tank / solo:** Dragon Force and Chelonian Gate (then Divine Cataract) into a forecast tankbuster, Dragon
  Force and Force Field at low HP, Schiltron or Ice Spikes while a pack is on you.
- **Healer:** Angel's Snack and Stotram when two or more are hurt; Rehydration below 40% HP for any role when
  White Wind is not slotted.
- **Deliberately never cast:** knockbacks, sleeps, instant-death and gravity spells other than Missile,
  Self-destruct, Transfusion, and Wild Rage unless you turn it on. Jump attacks only fire from within 8y and
  can be turned off. Each group has its own switch under Blue Mage ▸ Spellbook.

### Parser
- **Phantom jobs show in borderless mode too.** The parser's phantom job label ("Samurai 5", "Oracle 4") was only
  drawn in the normal window, so anyone running the compact overlay in the Occult Crescent never saw it. It is
  still left out on a row too narrow to fit it beside the numbers; widen the window to bring it back.

## v0.1.138 — 2026-11-28

### Targeting
- **New option: keep area attacks off unpulled mobs** (General, Targeting; off by default). With it on, an area
  attack is not used while it would also hit a mob that is in no fight at all, and the single-target attacks are
  used until it is clear. Made for zones where mobs stand close together, such as Eureka, where a stray hit
  brings another mob onto a healer or caster. Mobs someone else is already fighting do not count, so FATEs and
  critical encounters keep their area attacks. Leave it off for mob farming.
- It covers the area attacks every job picks by enemy count, circles aimed at a target, and the Astrologian's
  Lord of Crowns (20 yalms around her). Cone and line attacks, and area heals that also do damage (Earthly Star,
  Macrocosmos), are not held.
- When an area attack is held this way the debug log names the mob it was protecting.

## v0.1.137 — 2026-11-28

### Diagnostics
- **A quick way to the debug log.** Type `/dae log` and the folder holding `daedalus-debug.log` opens in Explorer
  with the file selected; the path is also printed in chat. The Debug Log tab has an "Open folder" button that does
  the same. Use it when you are asked to send the log.

## v0.1.136 — 2026-11-28

### Diagnostics
- **The debug log says why a DoT went to a mob that was not attacking the party.** When that happens the log now
  names the mob, the targeting rule that picked it and what let it through (its own combat flag, your hard target,
  who it was targeting). Nothing about targeting itself has changed; this is to track down reports of healers
  putting a DoT on mobs nobody had pulled.

## v0.1.135 — 2026-11-28

### Healers
- **A tank under Holmgang or Superbolide is healed before it ends.** Healers skip a tank who has an invulnerability
  up, because a heal there is wasted while the hits keep coming. But Holmgang only holds health at 1, and Superbolide
  sets it to 1: when either ran out the tank was one auto-attack from dead, and no heal had been cast. For those two
  the skip now lifts in the last 6 seconds, so the tank is topped up while still protected. Hallowed Ground and
  Living Dead are unchanged.

### Tanks
- **Cooldowns go up for a tankbuster the fight announces.** Rampart, the short cooldown and the big one (Vengeance or
  Damnation, Sentinel or Guardian, Shadow Wall, Nebula) were pressed ahead of a tankbuster only when a fight
  timeline knew it was coming. With Minerva as the boss engine, a tankbuster it forecasts for your character now
  counts too, from 6 seconds before it lands. Each job's order of cooldowns is unchanged.
- **The invulnerability is pressed 6 seconds ahead, not 3.** When the fight asks for it (added in v0.1.134), the press
  waited for a free slot behind other cooldowns and could come a fraction of a second before the hit, or not at
  all. They last 10 seconds, so 6 still covers the hit.
## v0.1.134 — 2026-11-28

### Tanks
- **The invulnerability is pressed for a hit the fight says needs it.** Holmgang, Hallowed Ground, Living Dead and
  Superbolide were pressed only at 15% HP, and a hit of several times a tank's HP kills before HP is ever low. With
  Minerva as the boss engine, a fight can now say that a hit needs the invulnerability, and the tank it is aimed at
  presses it in the last 3 seconds before it lands. First used for Spinelash in the Final Verse (Quantum), where the
  character at the front of the line takes over two million. The settings that switch each invulnerability on or
  off still apply, and the 15% rule is unchanged.

### Healers
- **Healers prepare for the raidwides Minerva announces.** Shields, Kerachole, Panhaima and the other "raidwide
  imminent" responses waited for a fight timeline or for a damage pattern learned during the fight, so in a fight
  with neither they came after the hit. With Minerva as the boss engine and mechanic awareness on, a raidwide it
  forecasts counts as imminent once it is inside your raidwide preparation window (5 seconds unless you changed it).

## v0.1.133 — 2026-11-26

### After a raise
- **The wait before attacking now actually happens.** A raised character is immune to damage until it uses
  something, and Daedalus is meant to hold its attacks so that immunity lasts while you are walked clear. It was
  watching for the wrong status, so the hold never started: characters attacked the moment they stood up and often
  died again. Fixed, and the hold now starts from the moment you stand up rather than from when the status is read.
- **New "Wait at least" setting** (General, under "Hold attacks after being raised"), 2 seconds to start: the
  shortest wait after standing up, however clear things look — time for a healer to reach you while you are still
  immune. The existing slider stays the longest it will ever wait.
- **A raidwide on the way is waited out.** With Minerva as the boss engine, a raised character that is otherwise
  clear keeps holding while a raidwide is due inside the wait, so the immunity takes the hit instead of a
  character on raise HP.
- The deep dungeon potion also waits while the raise immunity is up, since drinking would end it.

### Deep dungeons — potions
- **The dungeon's own potion on low HP.** New setting under Consumables, off by default: in a fight in a deep
  dungeon, a character whose HP drops below the threshold you set (50% to start) drinks that dungeon's regen
  potion — Sustaining in Palace of the Dead, Empyrean in Heaven-on-High, Orthos in Eureka Orthos, Pilgrim's in
  Pilgrim's Traverse. It waits while the regen from an earlier potion is still running, and on floors where
  items are sealed.

### Beastmaster — the Crucible
- **A Legendary run spends its spare points on staying alive.** Until now a Legendary run never rested and drank
  only at 20% HP, whatever the score looked like. It now works out what a finished run can count on, and when that
  is comfortably over the Legendary line it rests at a campsite (below 60% HP) and drinks at about half HP. On
  Standard with three beasts nothing changes: that score has no points to spare. On a degree, whose bonus is paid
  just for finishing, it does.
- **The degree bonus is counted.** The Crucible tab's projected score left the First, Second and Third Degree
  bonuses out; they are now included once the board's degree is known.
- **Every run is written down.** Each board result goes into a ledger, and after every run the log says how often
  runs made that way (same board, degree and team size) have reached Legendary and where the others ended.


## v0.1.132 — 2026-11-24

### Safety — stand-still mechanics
- **Everything stops before Pyretic lands, not after.** The pause for "any action kills you" debuffs only began
  once the debuff was on the character, and the game shows it about half a second after it has been decided. An
  attack pressed in that half second was fatal: Invoked Succubus's Passions' Heat (Pilgrim's Traverse 81-90) killed
  four characters in three casts that way. With Minerva as the boss engine, the pause now starts when Minerva says
  the mechanic is about to land, and still holds for as long as the debuff lasts. Needs Minerva's matching update,
  which also walks the rest of the party out of the circle.

## v0.1.131 — 2026-11-23

### Deep dungeons — transformations
- **A transformed character starts the fight.** v0.1.130's transformation actions never fired in practice: they
  waited to be in combat, and a pomander transforms the whole party, so nobody was left to start one. The form's
  action is now used on your target as soon as it is in reach, in or out of combat. A character with no target
  of its own (one following you) joins in on the enemy its job would have picked once the fight is on.
- **The mudball rolls indoors.** Rocky Roll was refused in most rooms because the end of its 25-yalm dash is
  behind a wall; it now checks the ground at the enemy instead.

## v0.1.130 — 2026-11-21

### Deep dungeons — transformations
- **A pomander's transformation now attacks.** Turned into a bomb or a mudball in Pilgrim's Traverse (or a
  manticore, succubus, kuribu or dreadnaught in the older deep dungeons), the character used to stand in the pack
  doing nothing: the game refuses every job action while transformed. The form's own action is now pressed
  instead — Big Burst once an enemy is in its blast, Rocky Roll at the target, and so on — and the job's rotation
  picks up again when the transformation ends.

## v0.1.129 — 2026-11-21

### Interface
- **Parser tab on the edge dock.** Settings ▸ General ▸ Edge dock has a new "Parser tab" switch. It adds a
  "Parser" tab that pops out the DPS meter when you point at it; click the tab to pin it open, drag it to any
  screen edge. The ordinary Parser window still opens from the main window.

## v0.1.128 — 2026-11-19

### Automation — Daedalus fights for Orion
- **Orion can hand its kills to Daedalus.** Orion is the new mob-farming and hunt-log plugin: it picks the
  mob and travels to it, and Daedalus does the fighting while an Orion run is going, the same way it does
  for Parcae, Odysseus and Demeter. Orion needs this version of Daedalus to fight at all.


## v0.1.127 — 2026-11-19

### Occult Crescent
- **Phantom Dancer no longer freezes your rotation after Dance.** The four dance steps (Phantom Sword Dance,
  Tempting Tango, Jitterbug, Mystery Waltz) are attacks on an enemy, but they were being pressed with no
  target. The game refused each one with "Invalid target" and the refused step held up your job's own
  attacks, often for 15 seconds or more after every Dance. Steps now go to your current enemy, and Dance is
  only pressed when there is one.

## v0.1.126 — 2026-11-17

### Targeting
- **AoE no longer goes to mobs nobody is fighting.** When a job picked where to aim an AoE (Astrologian's
  Gravity, Pictomancer's AoE, and the cone and line attacks of every job), it looked at every enemy in range
  and took the densest group, pulled or not. In open zones like Eureka that pulled fresh packs onto the
  group. The aim and the enemy count now use only enemies already in your group's fight.


## v0.1.125 — 2026-11-17

### Party coordination
- **FATE sync button.** One press in the Party Coordination window level-syncs every toon in the group to the
  FATE it is standing in, Eureka notorious monsters included. It uses the game's own level sync, so a toon that
  has not reached the FATE yet is refused; press again once it has arrived.

### Occult Crescent
- **Phantom Aim waits for your burst.** On Ranger, Phantom Aim went out whenever its recast ended. It now waits up
  to 30 seconds for your job's own burst cooldown (Samurai, Warrior, Ninja, Bard, Pictomancer, Summoner) so the
  two land together. Other jobs use it on cooldown as before.

## v0.1.124 — 2026-11-17

### Eureka
- **The Magia Board turns on a brand-new character too.** The auto-turn was set once, a few seconds after arriving,
  which on a first visit is before the opening quest hands over the board, so it never took. It is now set again
  after every cutscene and zone change, and whenever you gain or place a magicite.

### Beastmaster — combo chains
- **A chain is no longer dropped while one half waits for the other.** With your axe ready but the beast's Trick not
  (or the other way round), the ready one was held for up to 12 seconds, longer than a chain's 7. Now it goes out
  with about 2 seconds left, so the chain carries on.
- **Intentional and instinctual links alternate.** Two intentional combos can't come back to back, so after one the
  next link no longer chases the clockwise colour. It takes the colour just before the beast's Trick colour, so the
  Trick after it completes the next intentional combo. A Trick that would complete an intentional combo now goes at
  once instead of waiting for an axe to pair with.
- **Level 50 infinity combo on a longer chain.** With two of your diamonds, a beast charge, and Rally and Rallying
  Cheer both ready, the infinity combo now goes beast → you → Rallying Cheer → beast → Rally → finisher, as the
  Third Degree guides play it. Rallying Cheer is kept for that moment instead of being spent the first time the
  beast's TP runs low.
- **Rally, Tempered Release and the other off-GCD buttons no longer miss their moment.** Only one of them fits
  between two weaponskills, in a half-second gap, and a button tried outside that gap was then left alone for two
  seconds, usually until the gap had passed again. Rally landed about 4 seconds after the axe it should follow, and
  the next axe made the 7-second chain only one time in ten. Now they go out in the very next gap, so Rally's axe
  lands inside the chain as one more combo.

### Beastmaster — familiars
- **The next beast comes out sooner after one leaves.** A Battlehorn pressed while a weaponskill was already queued,
  or a moment after another button, was refused by the game, and each refusal then meant a 15-second wait before the
  next try, sometimes twice in a row. The horn now waits the fraction of a second until the game will take it, and a
  single refusal is retried after 3 seconds. The same timing applies to the swap for a falling beast and to the
  Borrow before a Crucible fight.
- **The debug log now says what the beasts are doing.** Each Crucible battle logs which beasts went on the horns,
  what the plan was, and why a planned beast was left off (down, worn, or not on the team). In a fight it logs a
  beast leaving, what a wanted horn is waiting for, each horn pressed or refused, and how long there was no beast
  out. The Borrow before a fight logs why it is waiting or was skipped.

### Beastmaster — the Crucible
- **On a degree, the beasts a later battle needs are kept whole.** A beast's HP carries over between a board's
  battles, and beasts that tanked every fight were worn out by the second battle.
  - **A beast no later battle needs does the tanking.** It Snarls, covers you, and takes the tankbusters, down to
    the line where it is pulled back.
  - **While the beast out is one a later battle needs, you hold the enemy.** Challenge keeps it on you, and that
    beast takes no tankbuster and does not cover you even when you are critical.
  - **A tankbuster you can't afford goes to a spare beast.** With a kept beast out and you at 75% HP or less, the
    horn of a beast no later battle needs is blown, and that beast takes the hit, even if it falls to it.
  - **The Ogre's wisps:** the beasts stay out until the Ogre is active, each swapped out before it falls. Parting
    Blow is no longer spent on the small wisps there.
- **A potion is kept when a campsite follows the battle.** The camp heals 90% anyway, so in that battle a potion is
  only drunk at 20% HP or less, and once the battle is won nothing is drunk on the way to the camp. On the First
  Board that keeps one for the Banemite, where the second Deadly Thrust was killing you with nothing left to drink.
- **Pas de Seul on a degree: you take every hit until the succubi are dead.** The beast out is kept out of the
  tanking, the first Cold Caress included, and the Behemoth's Meteor waits for the succubi to come and close in.
  Before, the Behemoth tanked, was sent away hurt, and its Meteor was gone before they arrived.
- **An item for a tankbuster cast at you (First Board).** When the Banemite casts Deadly Thrust at you, a held Tome
  of the Impervious is used: its Blink cancels the hit and the poison. With no Tome, or against Pas de Seul's Cold
  Caress and Blood Sword (magic, which Blink does not stop), a held Crucible Tannin is used instead (20% less
  damage for 60 s). The Tannin is no longer sold at the shop.
- **The Banemite's poison is cleansed (First Board, degrees).** The poison after Deadly Thrust costs more HP than
  the hit itself. The Geshunpest and the Ice Golem trade battles: the Ice Golem fights the Arch Demon, the
  Geshunpest the Banemite. There its Scouring Ash is borrowed in place of its release and kept until you are
  poisoned: it removes the poison and heals 10%. Nothing is borrowed before that fight.
- **Phantom Oracle: a card is no longer starved by your own burst.** A card chosen for play now takes the next
  weave slot ahead of your job's abilities. Before, cards only got the slots the job left over, and a job
  weaving something behind every weaponskill (a Warrior in Inner Release) could let all four cards go by and
  end the prophecy in a False Prediction.
- **Phantom Oracle: Rejuvenation is timed for Starfall.** With Starfall turned on, Phantom Rejuvenation is pressed
  about 12 seconds before Predict comes back, so its heal lands a few seconds into the prophecy, and Starfall is
  held a moment so the heal follows it. It is no longer spent on chip damage between prophecies. With Starfall
  turned off it works as before (anyone under 90% HP).
- **The parser shows each player's phantom job** in the Occult Crescent, with its level, next to their name.
- **A second Third Degree plan for the First Board (Crucible Team window, "Degree plan").** The default stays
  "Wespe sting". "Beasts take the busters" follows a video guide instead: its own ten beasts and no Wespe, the
  right fork (Piscodemon, then a treasure), a card borrowed before every pull, and a beast no later fight needs
  taking each tankbuster — at the Banemite the Flying Trap takes the first Deadly Thrust and the Ziz is kept out
  for the second. Not yet tried in a run. Choose it before starting a run: the team is set from it.
- **Food is eaten before every Crucible run.** The chosen meal was only eaten when the loop walked to Lauda by
  itself, so a run begun with Start run (every Third Degree and Legendary attempt) went in without it. It is now
  eaten as you stand near Lauda with none of her windows open, when Well Fed has under 25 minutes left.
- **Beastskin waits while a beast is covering you** on a board, so its 25% protection is on you when you are hit.
- **The Crucible Antidote on the First Board.** It is kept instead of sold, bought at a shop when no gear answers
  poison, and used when you are poisoned at 60% HP or less: it cures the poison and heals 25%.
- **The Behemoth's Meteor waits for the Mitelings to gather.** They stand still for about 5 seconds after they
  appear, and Meteor went out just as they set off, with some still out of its reach. It now waits until all of
  them are within 10 yalms, or 9 seconds at most.
- **The Bone Knight and Bishop fight opens on the Wespe.** It stings the Bishop at once and leaves at full HP, as in
  the documented Third Degree clears; the Mandragora and the Opo-opo then tank. Held back to tank the Knight, the
  Wespe ended that fight at about 30% and missed every battle after it.
- **Poisoned and hurt, the Antipoison Soul Serum is drunk in any battle.** It was kept for the final boss, even
  while the Banemite's Deadly Thrust poison was killing you.
- **A degree or Legendary pull waits for the first beast and the Borrow.** The fight used to open about 5 seconds
  after the horns were set, with you already walking to the boss, so the Borrow before the fight never happened and
  every fight began with no beast out. Now you stand still until the Borrow is done and the first beast is out,
  then open. The Borrow beast is called first, so this takes about 6 seconds; after 15 it opens regardless.
- **The Bone Bishop dies first, then the Bone Knight.** While the Bishop stands he is the target. Before, the target
  switched to the Knight whenever you were behind his Forward Guard, and went back and forth all fight.
- **Degree runs collect gear from the Third Degree gear list, in its order.** Coffers and shops both follow it.
  - **1 elemental axe.** It adds flat damage to every auto-attack whatever the colour, and the Ogre needs it. A second
    axe is never taken, since only one works. When two are offered, the one matching the next fight's weakness wins
    (water before the Ogre).
  - **1–2 crit pieces:** Beast Earring, Beast Mask, Beastly Knife, Silver Specs.
  - **1–2 special effects:** Briar Armor, Wind Shield, Mirage Vest.
  - **5–6 HP pieces.** Max HP comes first, then cuts to the final boss's kind of damage: magic on the First Board
    and First Master's Board, physical on the Second and Third Boards. Damage Taken down counts everywhere.
  - **1 paralysis/poison resist** if the board needs one (Angel Robe, Crimson Ribbon).
  - Pure damage gear (Heavy Axe, Green Beret's damage) is no longer chased. The Beret still counts for its HP.
- **Crimson Ribbon turns soul serums into heals.** While you hold the Ribbon, every soul serum heals 50% HP.
  - Serums are drunk at the potion line, alongside potions; the bigger heal goes first.
  - They're no longer sold, and the shop buys them as heals.
  - The final boss's own serums (antisleep and antipoison on the First Board) are saved for that fight unless
    nothing else can heal you.
  - On degree runs the Ribbon takes the resist slot on any board.
- **A skin is borrowed before each board fight.** Between fights, a Beastkin from your horns (else a Vilekin) is
  called out, borrowed from, and swapped back to your first horn. Every fight then opens with Beastskin or Vileskin
  ready, the way the Third Degree clears do it. A borrowed Vileskin is kept for the moment you need it, not replaced
  by the next Borrow.
- **No more getting stuck on "Take 0 territory tokens?"** A Chemist's Satchel potion at a campsite offers no tokens,
  so the autopilot no longer tries to take them, and answers No if the prompt comes up anyway.
- **The Vampiric Fang is kept for healing.** It's no longer thrown at bunched adds or sold at the shop. When you're
  under the potion line with no potion left, it's used on your target instead and heals you from the damage.
- **Quelling Wave kills the Ogre's small wisps.** In the First Board's Ogre fight, Quelling Wave is borrowed from the
  Megalocrab and kept on the button, then fired at each small wisp from range — one Wave kills one, on Third Degree
  too — instead of chasing them with the axes before they reach the centre.
- **The Great Wisp is killed before it reaches the Ogre.** Its blast hits the whole arena, so your beast's Parting
  Blow goes at it as soon as the Blow would finish it, never sooner. If it can't, the beast stays out to Cover the
  blast instead. On Third Degree the
  Ogre fight now keeps a beast out for this: no Parting Blow to bring the Wespe out early, and the Wespe's Final
  Sting waits if no other beast could follow it, until the wisps are gone.
- **The bomb push on the Second Board's final boss.** Knocking one of Loosefrox's small bombs into the quicksand
  where the worm surfaces stuns it and leaves it open to damage. As Loosefrox starts casting the small bombs, your
  beast is sent away with Parting Blow and isn't called back until a bomb is caught or the bombs are gone, because
  it attacks whatever you hit and would push the bomb off line. Meanwhile only your 1-2-3 combo goes out, on whatever
  Minerva picks (the bomb while you're lined up behind it), and your axes and combo chain are saved for the worm.
  You take Loosefrox's hits yourself for those ~20 seconds. Needs Minerva's matching update; without it the fight
  plays as before.
- **A Third Degree mode.** "Run for" now has Third Degree beside Clear, Level and Legendary: it always enters on
  Third Degree and plays only to survive (all five boards cleared on Third Degree earns the Beastmaster's Earrings,
  at any score). It uses the Third Degree teams and takes and uses every item and piece of beast gear.
- **Legendary and Third Degree are one attempt each.** Start run goes in once; they never loop. Legendary enters on
  the degree you pick.
- **The live bonus list is gone from the Crucible team window.** The result window still opens at the end of a
  Legendary or Third Degree run (no longer after Clear runs), and the log now records your remaining HP, your max HP
  and the points it scored.
- **On Legendary you tank.** Every Japanese Legendary clear has the beastmaster hold the enemy (Challenge) and keep
  Unbeastable by dodging, so the "Tank" choice is gone: Legendary always has you tank. Snarl now only goes for a wisp
  about to blow, when you're critical, or on the Second Master's Board, where the familiar takes the tankbusters.
- **"Until all rank 25" keeps looping after Start run.** Once the run count had reached 0 (for example after "Stop
  loop"), the box stayed ticked but Start run set just one run, so the loop stopped at Lauda after every board. With
  Level and "until all rank 25" ticked, Start run now loops on.
- **Legendary drinks to save the run on every board.** The last-resort potion at 20% HP now also goes on the First
  Board (it never did), since dying scores no bonuses at all. It is skipped only when it can't save the run: no beast
  is left to fight and the enemy would outlast you even with the potion.
- **Third Degree teams for the First Board.** On any degree above Standard, the Clear and Level goals bring the team
  documented Third Degree clears use for each First Board fight (the Wespe first, for example with Behemoth and
  Colibri for Pas de Seul; the Bone Knight fight is Mandragora, Wespe, Opo-opo), and put those ten beasts on the
  roster. Your own
  horn picks for a battle still come first, and a beast you haven't captured is filled in as before.
- **Beasts are pulled out earlier on a degree.** Above Standard a beast is sent back at 35% HP instead of 20%: on
  Third Degree they were dropping from under 20% to 0 before Parting Blow could land.
- **The Wespe stings in every fight on a degree, and at once.** Above Standard, Final Sting goes as soon as the
  Wespe is out instead of waiting for the enemy to reach 30%, and the Wespe comes back whenever its horn is ready, as
  the documented clears play it. Standard keeps the old timing.
- **A Bone Knight plan on a degree.** The fight opens on the Mandragora to burst the Bishop and hit the Knight. At
  his first Forward Guard the Wespe comes out and is Snarled onto him, holding him while you hit his back, until he
  is down to 35%. Then Challenge takes him back and the Wespe's Final Sting goes at him from behind, and the next
  beast comes out. The guard Snarl now also goes on every degree as the cast starts (it was Legendary only).
- **Shopping on a degree.** The gear for the final boss's statuses goes first (for Pas de Seul: the Angel Robe and
  anti-sleep gear). At the last shop before the boss, a serum is bought for each of those statuses the gear didn't
  cover. Next come the axes and damage gear: the elemental axe the final boss is weak to first (any elemental axe
  still adds damage, so one is bought either way), the Heavy Axe and Thunder Axe once their downside is covered,
  and Briar Armor. On the Second and Third Boards and the Master's Boards, gear to finish holding ten pieces (Walking
  Armory) comes next, the cheapest first; the last shop only buys for it when it can reach ten. Then potions, then
  every other piece of gear whose downside you have a counter for: the Demonic Helm with Soulreaper's Armor, Genji
  Armor with Mystic Boots, and so on. Gear with an uncountered downside (Flame Knife, Ice Shield, Wind Mask…) is
  left.
- **Coffers on a degree** take gear over items: the final boss's resistances first, then an axe or damage gear,
  then the rest.
- **No serum for a status your gear already blocks.** At the final boss a held serum is only drunk for a status
  none of your gear resists.
- **With Briar Armor you take the hits on a degree.** Briar Armor hits back every time you take physical damage, so
  Challenge keeps the enemy on you. The beast only covers you when you're critical.
- **You take the tankbusters on a degree.** A tankbuster kills a beast outright on a degree, and recalling it just
  before the hit no longer saves it, so Snarl no longer hands a tankbuster or raidwide to the beast. If the enemy is
  on the beast when a tankbuster is coming, Challenge takes it back. Only when you're critical does the beast still
  cover you. Standard is unchanged.
- **Items Daedalus doesn't use are sold** at every shop off Legendary: the tomes, Temporal Sand, kits, reraisers
  and the like. Potions, Eyes, Fangs and the board's boss serums are kept. Celestial Sand is now used like a Fang.
  Several items can be sold in one shop visit.
- **The Fang clears Pas de Seul's succubi** once they bunch, as it already did for the Ogre's wisps.
- **The Behemoth saves its Meteor for the Banemite's Mitelings.** They come on a timer (about 56 s into the fight,
  then again at about 113 s), so it waits for the first wave, and for the second when it's due within 30 s, then goes
  once they close in. A nearly dead Banemite or a falling Behemoth gets the Meteor at once.
- **A plan for the Ymir on a degree** (Third Board): Wespe, Ice Golem, Diremite. The Wespe stings the shell, the
  familiar holds the Sahagin while you break the shell, Soul Crush is borrowed from the Ice Golem and kept for
  Dreadwash, and your instinct skills are saved for the Ymir. When the shell breaks, the Ice Golem's Parting Blow
  hits the Ymir and the Diremite's release binds it for 30 seconds.
- **Food before each run.** A new Food setting beside Degree: the loop eats the meal you pick (HQ first) before
  talking to Lauda when Well Fed is missing or has under 25 minutes left.
- The log now says which degree a board was entered on.

### Movement
- **Melee walk back in sooner after a BossMod dodge.** With BossMod's AI dodging but not following the target, the
  walk back into melee waited 3.75–6 s after every dodge, and up to 14 s passed without an attack in the Crucible.
  It now goes once BossMod has been still for a second. An AoE about to land still holds it, and BossMod moving
  again stops it at once.

## v0.1.123 — 2026-11-05

### Beastmaster — the Crucible
- **A warning icon beside the Legendary goal.** Hover it for why Legendary is heavy RNG and not a guarantee, and why a
  Third Degree clear (+9,000 points) usually reaches the Legendary line anyway.
- **Pick the degree.** A new Degree setting next to "runs to loop": Standard, First, Second or Third Degree. The loop
  and Start run set it on the board layout before the team. "As set in game" (the default) leaves it alone. If the
  character can't choose that degree, the loop stops and says so.
- **Loop until every beast is rank 25.** With the Level goal, tick "until all rank 25" beside the run count and
  the loop keeps going until every beast you have captured is rank 25, then stops at Lauda.
- **Temporal Sand is sold.** At a shop the autopilot now sells any Temporal Sand you hold (315 tokens) before it
  buys, so the tokens go toward potions and gear. Legendary runs keep it.
- **Gear for the First Board's final boss.** Pas de Seul puts you to sleep and poisons you, so coffers and shops there
  now favour the Black Cowl (sleep) and Angel Robe (poison), and the last shop buys an Antisleep serum for the fight.
- **No doubled-up resistances.** On every board, once you hold a piece that resists a status, another piece for the
  same status no longer scores as one.
- Fixed: the shop could not see the beast gear you hold, so its "ten pieces at most" check counted none. It now
  remembers your gear from the board screen.

### Eureka
- Fixed: the Magia Board was sometimes never set. Daedalus sent /magiaauto a second after zone-in, the game answered
  "unavailable at this time", and it never tried again. It now waits a few seconds after arriving, and sends again if
  the game refuses.

## v0.1.122 — 2026-11-03

### Beastmaster — the Crucible
- **The Demonic Helm is never taken or bought.** It has a 1% chance on every hit you take to put a 2-second Doom on
  you, which is a KO. Its +20% damage used to outscore that, so the shop bought it. Coffers, spoils and the shop now
  pass it over, and a coffer offering nothing else is closed empty-handed.

## v0.1.121 — 2026-11-03

### Beastmaster — the Crucible
- Fixed: the Mantis could still use its Soundwave at a boss's pull. It only held while the Wespe's horn was ready,
  and a Wespe pulled out in an earlier fight could still be cooling then. It now holds for a Wespe in any of the
  horns; the swap itself still waits for the Wespe's horn. The debug log now says why each Mantis Soundwave went.
- **Legendary attempts are recorded automatically.** With the goal on Legendary, the Crucible recording starts when you
  are on a board and stops when you leave it (stopping it by hand keeps it off until the next board). "Auto
  (Legendary)" next to Record turns it off, and the new **Folder** button opens the recordings folder.
- Fixed: with **Use Parting Blow** on, the Crucible fired it on every cooldown — the beasts cycled out every 10 seconds
  and the Wespe used its Final Sting in every fight. The setting now only applies off a board; on a board Parting Blow
  is used only when the board needs it (a falling beast, the swap to the Wespe, bunched adds, a cast that would kill it).
- **Medusa's Lamias are kept even.** A living Lamia raises a dead one, so while you are on a Lamia, Daedalus switches to
  any other Lamia more than 10% fuller — they go down together, interrupt or not. It never pulls you off Medusa.
- **Interrupts and dispels.** On a board, a cast the game marks interruptible (such as the Lamias' Raise) now gets
  Soul Crush: with a Soulkin out, Borrow goes at once, and an unused Soul Crush is kept for the next interrupt instead
  of being spent as damage. **Quelling Wave** is finally pressed: at any enemy carrying a buff it can strip (the
  Drake's Blaze Spikes, the toad's regen, Strix's Ultimate Focus), with Borrow going at once when a Wavekin is out.
- Fixed: a boss pull could open on the wrong horn. Daedalus remembered the horn of the last beast out in the
  previous fight, but the horns are reordered for each battle, so Pas de Seul (after the Ogre) opened with
  Damselfly's poison on a boss that resists it. Each board fight now opens on the First Battlehorn, as planned.

### Eureka
- **Magia Board by job.** The default mode now keeps a tank on Defense and every other job on Attack, all the time.
  It used to switch a tank to Defense only while enemies were on it and back after each pull, spending Magia Aether
  on every turn. Each box in a party sets its own board from its own job.

## v0.1.120 — 2026-11-01

### Beastmaster — the Crucible
- **A falling familiar is swapped out even when Parting Blow is on cooldown.** Parting Blow is the usual way to pull a
  familiar out before it is knocked out, but it has a 10 second cooldown — a second familiar dropping soon after one
  was pulled out died waiting for it. Now, if Parting Blow is not ready, Daedalus blows the next ready horn, which
  switches the falling familiar out.
- **First Board: the Wespe's Final Sting only on the Ogre and the final boss.** Its other fights play normally — no
  cycling the beasts to bring the Wespe out, and no sting. Other boards are unchanged.
- **The Mantis saves its Soundwave for the sting.** In a Final Sting fight the Mantis holds its Eerie Soundwave (+10%
  physical vulnerability, 30 s) until just before it swaps out for the Wespe — the target at 35%, or 14 seconds before
  the Ogre's ward — so the Final Sting lands with the vulnerability up.



## v0.1.119 — 2026-11-01

### Beastmaster — the Crucible
- **The Wespe now comes out for Final Sting.** A familiar that never fell stayed out the whole fight, so the Wespe
  behind it was never summoned. Now, while a Wespe waits in a ready horn, each beast ahead of it uses its special and
  then Parting Blow to bring the next horn (the guides' Release → Parting → next), and the Wespe stings at 30% or
  before the Ogre's ward. Never with no other horn ready, nor with a raidwide, tankbuster or wisp explosion due.
- Fixed: the Crucible's own Parting Blows (the Siren's adds, the Morbol's Seedlings, the Treant's slugs) were
  dropped unless the general "Parting Blow" option was on. They now follow the Crucible Parting Blow option.



## v0.1.118 — 2026-11-01

### Beastmaster — the Crucible (Legendary)
- **The Ogre's wisps no longer cost Unbeastable.** Each wisp that reaches the Ogre blows up across the whole arena and
  gives a Vulnerability Up to whoever it hits — your familiar instead of you while its Cover is up. Daedalus now Snarls
  in the last 10 seconds before each explosion (unless the Cover will still be up), in every tanking mode, and no
  longer sends the familiar away with Parting Blow or uses a Fang on the wisps. Clear and Level runs are unchanged.
- **Bone Knight's Forward Guard:** the familiar Snarls him so he turns to it, and Challenge is held until the guard
  drops, so you can hit his back instead of his shield.
- **No potions on First Board Legendary runs**, not even the last-resort one at 20% HP: a potion costs Economic Ethos,
  and the First Board has no other bonuses to make up for it. The other boards keep the last-resort drink.



## v0.1.117 — 2026-11-01

### Beastmaster — the Crucible
- **The Treant's slugs are cleared in one hit** on Clear and Level runs: once the six Slug Pieces have crawled in
  and bunched, Parting Blow takes them if it is ready, otherwise the autopilot throws your Fang (the one the first
  enemy always drops). Not on Legendary, where using the Fang costs Economic Ethos.

### Eureka — new
- **Magia Board kept turned for you.** On entering Eureka, Daedalus sets the game's own auto-turn: Attack (the
  element that beats your target), Defense, or the default, Attack with tanks switching to Defense while enemies
  are on them. It only changes when it has to, since every turn costs Magia Aether. Settings ▸ Eureka.
- **Logos Actions are used**, like Bozja's Lost Actions: whatever you have slotted. Raise L, Cure L / II / III,
  Protect L, Shell L and Bravery L on you and the party, your Wisdom and Spirit of the Remembered kept up (a second
  Wisdom never replaces the first), Feint L on Wind enemies, Bloodbath L below 50% HP. Each can be turned off.
- **Elemental level guard:** Farm mode no longer goes after enemies more than 3 elemental levels above you
  (adjustable). The Eureka settings page shows your elemental level, Magia Aether, magicite and your target's
  element and level.
- **Eureka tab on the edge dock** while you are in Eureka: the readout, the Magia Board mode, the Farm level limit
  and toggles for your slotted Logos Actions. It can be turned off in Settings ▸ General with the other tabs.



## v0.1.116 — 2026-11-01

### Beastmaster — the Crucible
- **Parting Blow no longer waits for a melee target.** Clearing the Seedlings, the Siren's adds and the Ogre's wisps,
  and sending the familiar away from a deadly cast, only ran while you were in melee range of something. When the
  boss engine had you dodging, the Seedlings sat bunched on the familiar for seconds and the Blow never went.
- **Read ranks is back in the Crucible dock tab** whenever you're off a board, not only in the full team window.
- Read ranks counted one beast short: it posted the total just before the last beast's panel came up (that beast
  was still read and saved).

## v0.1.115 — 2026-11-01

### Beastmaster — the Crucible (shops)
- **Shops buy beast gear.** With "Take beast gear" on (any goal but Legendary), the tokens the potions leave go on
  the shop's most useful gear, up to ten pieces held. Before, the shop bought potions only and left the gear.

### Beastmaster — the Crucible (Morbol Piece)
- **Parting Blow clears the Seedlings.** Every Seedling Piece hit stacks Poison, and the poison outlives them: it
  killed familiars well after the wave was dead. Like the Siren's adds, each wave now takes one Parting Blow as soon
  as it is bunched, on every goal.

### Beastmaster — the Crucible (bosses)
- **The Ogre's wisps.** Burning Ward always comes about 52 s in, so Final Sting now goes in the seconds before it
  instead of waiting for the Ogre to be low, and the wisp waves get Parting Blow (or a Fang) once they bunch.
- **Familiars sent away from what kills them.** King Ahriman's Curtains for Rank 5, and Guttler's Molten Metal and
  Beastly Aura, now get a Parting Blow that sends the familiar away (ending Cover), and no Snarl goes out during them.
- **Zu eggs are safe from Parting Blow too.** It splashes 8 yalms round its target and broke eggs like Shield Charge.
- **A serum for the final boss.** With "Use potions" on (not Legendary), shops on the Third and both Master's Boards
  buy one resistance serum for the board's boss — Antiparalysis for Guttler and Lauda, Antipoison for Borgny — and it
  is drunk as the boss fight starts.
- **Poison where it lands.** The Bug team's horn order now reads which enemies poison works on from the game's data,
  so it no longer leads with Damselfly into poison-immune bosses like the Gargoyle.
- **Safer forks.** The Arch Demon over the Piscodemon on the First Board; on the Second Master's Board the Chimera over
  the Sphinx and King Ahriman over the Behemoth, and never a lane that can only lead into the Drake.

## v0.1.114 — 2026-10-31

### Beastmaster — the Crucible (Legendary)
- **No beast gear on any board.** Taking gear from Board 2 on aimed at Walking Armory (500, ten pieces at the end),
  which no Legendary run reached from loot alone, and gave up Nameday Attire (750) every time. Legendary now keeps
  Nameday Attire everywhere.
- **The Master's Boards' elites are on the route.** The Golem on the First Master's Board (without it the board is
  only 50 points over Legendary), and the Mindflayer, Chimera and King Ahriman on the Second.
- **Potions once an item is used anyway.** Legendary still drinks only at 20% while Economic Ethos holds; once an
  item has been used on the board, it drinks at 45%.
- **HP topped up for the end.** The share of your remaining HP is scored only when the board ends, and low HP scores
  nothing. At the final boss, once Economic Ethos is gone, Legendary drinks potions that won't overheal to keep HP
  high — unless you hold the ten items Habitual Hoarder still pays for.

### Targeting — enemies the boss engine forbids
- **Lowest HP, Highest HP and Nearest no longer pick a forbidden enemy.** These picks skipped the boss engine's
  "never attack" list, so Beastmaster kept hitting the Drake Piece through Blaze Spikes and died to the reflect. Tank
  Assist no longer follows a tank onto a forbidden enemy either.
- **Auto-attacks stop too.** A forbidden hard target is swapped for another enemy, or dropped when there is none, and
  targeted again once the engine allows it.

### Beastmaster — the Crucible (walking the board)
- **The Second Master's Board is walked.** It is laid out as a grid, not a straight strip, so the walker could not place
  its spaces and left it to you. Every board is now walked along the game's own map of it: where each space is and which
  spaces it leads to.
- **Legendary looks down the lane.** At a fork, an elite worth Legendary points further down only one lane now counts
  for that lane: the Chimera on the Second Master's Board sits behind a random space the walker used to pass up for
  the shop.

### Beastmaster — the Crucible (beast ranks)
- **Ranks no longer drop to the board's sync.** The Master's Bestiary shows ranks synced to the board you're on, the
  same as the team screens, and reading it there knocked true ranks down (a rank-19 Cu Sith saved as 10). A reading
  now only ever raises a rank.
- **Ranks keep counting past the board's cap.** The Bestiary's EXP is never synced, so EXP going down between readings
  counts as a rank-up, and a beast showing EXP "-/-" is rank 25. Hovering a beast in the Bestiary, or Read ranks, keeps
  it current; read from a Master's Board to see the true ranks.

## v0.1.113 — 2026-10-31

### Beastmaster — the Crucible
- **Shield Charge really waits for the Zu's eggs now.** Its splash lands where you end up, and the Zu dashes: in a
  run on 0.1.112 the Zu crossed onto you just as the charge went off and two eggs beside you broke, because only
  the spot around the Zu was checked. Where you stand, where you would land and the Zu itself are all checked now.
- **Thief's Eye and Merchant's Eye actually go off.** An Eye pressed in the middle of an action is refused by the
  game ("Cannot execute at this time."), and it was counted as used anyway. An Eye now counts only once it has left
  your items, and is pressed again — up to three times a battle — when it didn't go off.

## v0.1.112 — 2026-10-31

### Beastmaster — the Crucible
- **The Zu's eggs are left alone.** Every egg broken before it hatches makes the Zu stronger, and a run died there
  after three were broken: a weaponskill went straight into an egg, Shield Charge (it hits everything within 6
  yalms of its target) broke the two beside a hatched Cockerel, and Tempered Release went out at a Pullet. Eggs are
  now never attacked, Shield Charge waits while an egg is in its splash, and Tempered Release and Parting Blow wait
  until the Zu itself is at 15% or less, whatever you are hitting. A beast about to fall still retreats.

## v0.1.111 — 2026-10-31

### Beastmaster — the Crucible
- **Third Board Legendary fields the Beastkin team.** Cu Sith starts, Coeurl's debuff buffs Behemoth's Trick, and
  Behemoth does the damage (the team from the Third Board Legendary guide). At the board's rank sync it tied the
  Bug team, which won the tie. The Bug team is still used when one of the three isn't captured or is weaker at
  the sync, and your own team picks always come first.
- **The Siren's adds are cleared on Level and Clear runs too.** Once her summoned adds bunch up, Tempered Release
  goes first (for Lingering Vantage), then Parting Blow hits the bunch; when Parting Blow isn't ready, the strongest
  Fang you hold is used. Before, only Legendary did this, and on Level runs the adds wore the familiars down until
  the beastmaster was left alone. With "Use potions" on, Third Board shops also buy one Fang when you have none.
- **Thief's Eye and Merchant's Eye are used in battle (Level and Clear).** At the start of each battle except the
  final boss, a held Thief's Eye (loot ×3) and Merchant's Eye (tokens ×2) are used, once each, for that battle's
  spoils. Legendary keeps them (using an item costs Economic Ethos).

## v0.1.110 — 2026-10-31

### Beastmaster — the Crucible
- **Live bonus tracker in the Crucible tab.** Every bonus the board pays, as it stands: intact, lost (the moment it
  happens — a familiar knocked out, a Damage Down or Vulnerability Up on you, an item used, beast gear taken, a rest),
  earned, or decided at the end — plus the score it projects against the Legendary line, "sure" and "if kept" —
  including feeds, tokens spent and the gear, items and tokens you hold.
- **Legendary plays smarter.** The team prefers Damselfly, Mantis and Wespe (the "Bug team") when every kin ties at
  the board's rank sync, and the horn order follows each boss: poison first, or Mantis first against a boss poison
  doesn't land on. Wespe's Final Sting is kept for the kill (target at 30% or less) instead of being spent by Borrow.
- **Who tanks on Legendary: Familiars, You or Shared.** Shared keeps the familiar on the enemy so its Cover takes the
  debuffs that cost Unbeastable, and you take over only to save a familiar about to fall.
- **The Siren on Legendary (Third Board).** You hold her with Challenge until she casts Summon; then a familiar takes
  her with Snarl, so her Crawling Piece goes for the familiar instead of you. You leave that crawler alone until it has
  grabbed the familiar (it binds on contact — Bind and Damage Down cost Unbeastable), then kill it, and take the Siren
  back once no crawler is left.
- **Every battle gets a fresh beast when one is standing.** A worn beast (under 35% HP) — even one from the core
  team on a Level run, or one you picked — gives its horn to a healthy beast from the roster. A Level run on the
  Third Board sent the same three worn beasts into Lakhamu and the Siren while eleven sat at full HP, and the
  beastmaster ended up tanking and died.
- **A falling familiar is no longer retreated when no other horn is ready** — three quick retreats once left you alone
  with the boss for over a minute. It stays out and soaks.
- **Potions.** Clear and Level runs pick potions up and drink at 40% HP; Legendary picks them up too and drinks only as
  a last resort at 20% (it costs Economic Ethos, dying costs every bonus). A drink is only counted once the potion has
  left the HUD, and a press that did nothing is retried at once.
- **Results window** after Clear and Legendary runs: the score, how far from Legendary, and the bonuses missed.
  **Pause** button (and `/dae crucible pause`) to stop the autopilot mid-board and take over.
- **Fixes:** the multi-run loop no longer stops when beast ranks rise while the team is being set; the walker keeps to
  its lane inside a branch — taking one side of a fork closes the other, so it no longer stands still aiming at a
  space that can't be reached (or walks into the wrong one); Legendary closes a coffer of only beast
  gear on Board 1 (Nameday Attire) and presses Leave at campsites; bosses nearly dead are finished before adds; a
  Siren crawler that binds you is killed first; march statuses are treated like a gaze.
- **Rally waits for the next beast.** With diamonds banked, a beast leaving (a retreat or a swap) no longer sets
  Rally off at once — it holds up to 20 seconds for the next one, so the diamonds still feed a finisher.
- **Third Board Legendary takes the Zu.** At move 4 the walker now goes left to the Zu elite (800 points) instead of
  the catoblepas. At the Zu, Tempered Release and Parting Blow wait until it is nearly dead, so they don't break the
  eggs that make it stronger.
- **One hit for the Siren's adds (Legendary).** Once her summoned adds bunch up on your beast, Parting Blow goes out
  on them — it kills the whole set, crawler included. Tempered Release goes first when it's ready, for Lingering
  Vantage (1,500 potency instead of 1,000). When Parting Blow isn't ready, the strongest Fang you hold is
  used instead (that one costs Economic Ethos).
- **The autopilot buys at shops.** With "Use potions" on, Clear and Level runs buy the strongest healing items in the
  shop (beast potions, crucible ash), up to ten held — rows below the fold included. Legendary buys only at the last
  shop on the route, and only the cheapest items that bring you to ten held for Habitual Hoarder (1,000), when that
  pays more than the Coin Clutcher (and Rolling in Riches) it costs. Feed and beast gear are never bought.

### Rotations — checked against RotationSolverReborn
- **Dark Knight: Oblation no longer burns both charges at once.** When your HP was low, the second weave slot could
  press Oblation again before the first one's buff showed up, wasting the other charge on a refresh. It now waits
  for another oGCD in between.
- **Machinist: the raid Automaton Queen plan stays in step.** In trials and raids (or with the Complex Queen mode)
  the plan of Battery amounts per summon could start one step ahead on every pull after the first, and its 12th
  summon (80 → 100 Battery) could never match. Each summon is now counted when the Queen comes out.
- **Melee jobs (Samurai, Ninja, Monk, Dragoon, Reaper, Viper): rear and flank are read on the ground.** Standing
  above or below a target (a slope, a raised platform) tilted the check toward "flank", so True North could be
  spent when you were already at the rear, or skipped when you were at the front. Height no longer counts.
- **Viper: the second Coil and both Dens are pressed again.** The rotation misread which twinblade step the job gauge
  was on: after Hunter's Coil it tried Hunter's Den instead of Swiftskin's Coil, and after Vicepit it tried
  Swiftskin's Coil instead of a Den, so those hits (and their Twinfang/Twinblood follow-ups) were lost.
- **Sage: no Eukrasian Dosis on an enemy about to die.** The "skip the DoT on a dying target" check was undone for
  Sage alone, so the last mob of a pull still got Eukrasia + Eukrasian Dosis instead of a stronger Dosis.
- **Scholar: Recitation waits for its follow-up.** Recitation was pressed for Excogitation (or Indomitability) even
  while that action was still on cooldown, so the 15-second buff had nothing to go on. It is now held until the
  follow-up is ready, and never pressed for a follow-up you have turned off.
- **Red Mage: synced below level 18, packs get Jolt again.** Against three or more enemies the rotation reached for
  Veraero II, which you don't have yet, and cast nothing — so no Dualcast either. It now casts Jolt.
- **Beastmaster: Trick and Parting Blow no longer step on each other.** With Parting Blow turned on, it could go out
  right after a Trick (the familiar left before its Trick landed), or a Trick could go to a familiar that was just
  sent away. One of them now waits for the next weave. The Crucible's "familiar falling" retreat is unchanged.
- **Dragoon: Lance Charge waits for Battle Litany.** When Battle Litany is back within 10 seconds, Lance Charge now
  waits for it so both buffs go out together. Before you learn Battle Litany, Lance Charge is used as before.
- **Monk: The Forbidden Chakra is held for one GCD, not eight seconds.** With burst pooling on, it used to sit on a
  full Chakra gauge for 8 seconds before every party burst. It now waits only for the last GCD before Brotherhood
  comes back, so it lands inside Brotherhood. Enlightenment in packs is never held.
- **Samurai and Ninja: automatic True North waits for the last weave slot.** It used to go out as soon as a rear or
  flank hit was coming, even with time left to walk there. It now waits until just before that hit, so moving into
  position yourself saves the charge.
- **Warrior: Nascent Flash skips invulnerable allies.** A co-tank in Superbolide, Holmgang, Living Dead or Hallowed
  Ground (or under HP Recovery Down) no longer wins the "lowest HP" pick; Nascent Flash goes to the next ally who
  needs it. Walking Dead still counts, since that Dark Knight has to be healed.
- **Viper: automatic True North only when a positional is owed, in the last weave slot.** It used to go out
  whenever you stood at the front — in packs, during Reawaken, before the Dens — and in the first weave slot.
  It now waits for a Coil or Sting finisher you're out of position for, just before that hit.
- **White Mage: heals, raises and Doom top-offs no longer stall.** Without the Thin Air quest (or level-synced below
  it), every Cure II, Medica and Raise waited for a Thin Air that never came, and out of combat a fallen ally was
  never raised. A Doomed ally also got no heal when Benediction or Afflatus Solace was turned off. Thin Air is now
  only waited for when you can use it, and the next usable heal goes out.
- **Astrologian: raises out of combat, and Synastry goes to an ally.** Out of combat it waited for Lightspeed before
  raising, which is never used out of combat, so the fallen ally stayed down. Synastry could also pick the
  Astrologian, which the game refuses; it now goes to the lowest-HP ally other than you.
- **Dark Knight: Edge and Flood below level 74, Dark Missionary from 66.** Below 74 the rotation reached for
  Edge/Flood of Shadow, which you don't have yet, so Darkside was never up, Delirium never went out at 68–73 and Dark
  Arts procs were wasted. It now uses Edge/Flood of Darkness until they upgrade (Flood alone below 40), and Dark
  Missionary is used from its real level, 66 instead of 76.
- **Samurai: AoE combo and Tsubame-gaeshi at lower levels.** Below 26 a pack got no weaponskills at all; from 26 to 85
  Fuga was aimed at yourself, which the game refuses, so the AoE combo never started. Tsubame-gaeshi follow-ups now go
  out from level 74 (not 76), and at 40–49 two Sen are spent on Tenka Goken instead of sitting there forever, so
  Higanbana is refreshed again.
- **Dragoon: Life Surge isn't wasted on True Thrust at low level.** Below 26 it went out after Vorpal Thrust, but the
  next hit there is True Thrust. It now waits for a real third hit (Full Thrust and its upgrades, or Coerthan Torment
  once learned).
- **Pictomancer: Mog of the Ages and Retribution of the Madeen fire again; low-level Hammer Time is spent.** The
  portrait gauge was read from the wrong bits, so Retribution of the Madeen never fired and Mog could be skipped after
  Clawed Muse. Below level 86 the second and third Hammer Stamps were never pressed and Hammer Time ran out.
- **Black Mage: the fire phase follows Dawntrail's rules.** It no longer drops to Blizzard III in the middle of Astral
  Fire every 30 seconds (that timer is the Polyglot timer), casts Flare Star after Manafont instead of a second
  Despair, and goes to ice when Fire IV costs more than the MP left instead of stalling. Below level 80 the single
  Polyglot is spent on Foul; job-quest spells you haven't learned, low-level AoE Fire/Blizzard and the Thunder upkeep
  settings are respected.

## v0.1.109 — 2026-10-27

### Beastmaster — the Crucible
- **Legendary run goal.** "Run for" now has **Legendary** next to Clear and Level, in the team window and the Crucible
  edge tab. It registers only three beasts of one kin (Beast Squad III + a Kin Gambit, 5,000 points) and puts them on
  the horns; it never rests (it presses **Leave** at a campsite) and never buys; it takes no beast gear on Board 1
  (Nameday Attire) and all of it from Board 2 on; the walker keeps off campsite sides at forks. The hover says it
  plainly: not a guarantee — coffers of only gear, random spaces and avoidable hits decide the bonuses.
- **"You tank (Challenge)"** for Legendary: Challenge keeps the enemies on you so the familiars end at full HP
  (Selfless, +1,000); Snarl then only covers you at 30% HP or less. Off by default — it needs the gear and ranks to
  take every hit.
- **The real score in the log.** The result line printed only the performance part (e.g. "Apex 7,550" for a 16,300
  run); it now prints the total, the rank, and every bonus with its points.
- **The walker learns forks that sit the other way round.** Board 1's first fork sent it to the campsite while aiming
  for the treasure; that fork is now known, and any campsite, coffer or shop that opens where the other one was
  expected is remembered from then on.
- **Coffers after gear:** once a piece of gear has been taken on a board, coffers pick the best offer again instead
  of avoiding gear for a bonus that is already gone.

## v0.1.108 — 2026-10-27

### Beastmaster — the Crucible
- **A familiar about to fall is retreated with Parting Blow.** The retreat never fired for anyone with the normal
  "Parting Blow" setting off (the default): every familiar was knocked out instead. It now goes out on its own
  setting, and earlier when the familiar is being hit hard — the line rises with its biggest recent hit and how fast
  it is losing HP, so a beast that drops from over 20% to 0 in one blow is pulled out first.
- **Snarl before raidwides.** With Minerva's raidwide warning, a raidwide due in 10 seconds is Snarled onto any
  familiar still standing, so Cover takes your share. Raidwides Cover cannot take (Durga's Atomic Ray) are skipped.
- **Soul Crush interrupts.** With a Soulkin's Borrow up, Soul Crush goes at a caster Minerva flags to interrupt
  (Ossify, Rallying Cheer, Dreadwash, Confound, Natural Nurture and others) before its free-damage use.
- **Treasure coffers: both picks, and the best one.** With a thief's knife the second pick is taken instead of
  leaving the window open. Offers are ranked by their effect — survival first (max HP, damage taken down, HP back
  after battles), then damage — and each board's key resistance counts: paralysis on the Third Board and the Second
  Master's, poison on the First Master's, Doom on the Second Board.
- **Crucible edge tab with the run controls.** The edge dock's Crucible tab now holds just the controls — autopilot,
  walk, beast gear, runs to loop, **End after this run** (or **Stop loop** off a board), Start run and Record. It
  shows on a board, with a board's screens open, at Lauda, or while a loop has runs left.
- Fixed: "Read ranks" logged an ImGui error the moment it was pressed, and reading ranks could stall a frame (each
  beast saved the whole config; they are now saved once).

## v0.1.107 — 2026-10-25

### Beastmaster — the infinitive combo
- **Universality lands in its 7-second window.** At level 50 Rally now waits for the intentional combo that
  lights half the Inner Compass, then fires first; the opposite-affinity finisher follows, and nothing else
  (no Trick, no other axe) goes out in between. Rallying before the half was lit used to spend the 250 TP lighting
  it, with nothing left to finish.

### Beastmaster — the Crucible
- **Snarl no longer stops partway through a board.** A familiar on 20-25% HP was neither Snarled nor retreated, so
  nothing covered you — a tankbuster could kill you with your familiar standing beside you. Snarl now reaches down
  to the falling line, and when you are at 30% HP or less it Snarls onto any familiar still standing (and keeps it
  tanking rather than retreating it). Familiars that start a battle worn (under 35%) go on the horns after the
  healthy ones.
- **Snarl goes out ahead of a tankbuster.** With your boss plugin warning of a tankbuster on you within 10 seconds
  (Minerva or BossMod), Snarl hands it to any familiar still standing, so the familiar takes it instead of you.
- **Every piece of beast gear in the spoils is taken**, not just the first: the autopilot keeps taking gear until
  none is left (or the game refuses one), then the tokens.
- **A beast the game won't add no longer stops the loop.** Setting the team skips it and carries on with the rest.

### Targeting
- **Your target follows the fight's priority adds.** With Minerva running the fight, Daedalus now switches your
  target to the add the fight module says to kill first (e.g. risen Zombie Pieces beside the Voidmancer, the
  fuller bull in the Tablitaur fight), instead of staying on the boss until something dies. Not when you picked
  Current/Focus target yourself, out of combat, or right after you click a target.

## v0.1.106 — 2026-10-25

### Beastmaster — the Crucible
- **Beast gear, not just the first item.** *Take beast gear* (was *Take loot items*) now takes the first piece of
  beast gear the spoils offer — Ring of Sacrifice, Belt of Constitution, armour — wherever it sits in the list,
  and leaves potions and other items. Each spoils window is logged with what was offered and what was taken.
- **A Record button** in the Crucible team window starts and stops a Crucible recording — no command to
  remember.
- **You walk into melee range on a board.** Beastmaster never moved itself into reach (limited jobs had range-
  keeping switched off), so with nothing else positioning you the axe could miss for a whole fight — 4-minute
  fights and a wipe at the Banemite on one character. On a Crucible board Daedalus now walks you in.
  Settings ▸ Beastmaster ▸ Crucible ▸ *Keep in melee range on a board* (on by default).
- **Shield Charge closes the gap.** When your target is 5-20y away, Beastmaster rushes in with Shield Charge
  instead of running — only when the dash is safe (no dodge in progress, safe landing, your own target). In melee it
  is still used for damage, but always keeps one charge banked for the next gap. *Close gaps with Shield Charge*
  (on by default).
- **A falling familiar is spent, not lost.** Under 20% HP on a board, your familiar fires its Tempered Release (if
  still unused) and then Parting Blow — 1,000 potency, and it retreats instead of being knocked out, so it keeps
  its last HP for later in the run. *Spend a falling familiar* (on by default).

## v0.1.105 — 2026-10-25

### Movement — fix: Ariadne was never used on Auto
- **With the navmesh plugin on Auto, Daedalus never noticed Ariadne was loaded** (since v0.1.100) and sent every
  move to vnavmesh instead — on an Ariadne-only setup nothing moved: walk-ins, positional hops, raise walks, farm
  travel. Auto now finds Ariadne again.

### Beastmaster — plan a Crucible run
- **The Crucible window now plans the board.** It recommends three captured familiars of one kin — the most
  of them hitting the final boss's weakness, the finisher on the last horn — and shows the bonus points a run
  keeps if you never shop, feed, rest or use an item (and how many more if nobody falls). Since 7.57 a team of
  three fills your Battlehorns by itself every battle.
- **Off a board, `/dae crucible` lets you pick a board** to plan before you go in.
- **Route and teams.** The window lays the board out move by move from the game's own data — every enemy,
  elite, campsite, shop, treasure and random space, forks left and right — with each battle's weakness and the
  three captured beasts to bring to it. At each fork an arrow marks the easier side: a campsite first (HP never
  refills), a normal enemy over an elite, and between two battles the one your beasts cover.
- **The Battlehorns are set for you before each battle.** On the horn screen Daedalus puts the three members
  of your team that hit that battle's weakness on the horns — the Bug team for the final boss — skipping any
  that have fallen. You still start the battle. Settings ▸ Beastmaster ▸ Crucible of the Unbroken.
  The first horn fights alone until it falls, so it goes to your strongest beast when the weakness pick is below
  the board's recommended rank; horns the weakness cannot fill go to your highest ranks.
- **A recommended roster** for each board (up to its 10/12/14 cap) heads the route, to add in Team Composition.
  It covers every battle's weakness once before bringing a second beast for any.
- **Pick your own horns per battle.** A Crucible team window opens on the board layout: the next battle, what it
  is weak to, and three horn slots on Auto (the recommendation, shown) or a beast you choose. Picks are kept per
  board and battle and the horns are set from them; fallen beasts are skipped. `/dae crucible team` opens it.
- **Plan before you enter.** On a board's layout and Team Composition the same window shows the board's
  roster against your team, a **Set team** button that swaps Team Composition to it, and the horns for every battle.
- **Clear or Level.** Pick a **core** of three beasts (Auto = your highest ranks). *Clear* brings the core plus the
  beasts that cover each battle's weakness. *Level* brings the core plus your lowest-rank beasts under 25 and puts
  the core on the horns every battle — every beast on the team earns Crucible EXP. Ranks are read from Team
  Composition and shown beside each beast.
- **Crucible autopilot (opt-in).** On a board, tick *Autopilot* in the team window: it starts each battle once the
  horns are set, takes the spoils' tokens (and the first item if you tick *Take loot items*), takes the first
  treasure, leaves shops without buying, rests at a campsite (alone when you are under half HP, for the full 90%;
  otherwise with your most hurt beast) and closes the result screen.
  It only answers the prompts its own clicks raise; anything else is left to you.
- **Walks the board too.** With *Walk the board* ticked (on by default) the autopilot walks from space to space
  with vnavmesh, taking the suggested side at each fork. The spaces' positions come from the board's own layout
  data. It waits while a screen is open or you're fighting, and stops if it gets stuck.
- **True beast ranks from the Master's Bestiary.** *Read ranks* in the team window clicks through the Bestiary and
  reads every beast's real rank (team screens show ranks synced to the board — Board 1 shows everyone at 5 or
  under). Clicking a beast in the Bestiary yourself reads it too.
- **Start run.** With a board's layout open, *Start run* in the team window sets the team, presses Challenge This
  Board, accepts the warning and commences; the autopilot takes it from there.
- **Crucible loop.** Set *runs to loop* beside the autopilot: after a run Daedalus talks to Lauda (stand next to
  her), opens the same board, sets the team for your goal and goes in again, until the count runs out.
- **The community Bug team comes first.** For a piercing-weak boss the recommendation is Damselfly > Mantis >
  Wespe (Diremite opens without Damselfly, keeping one kin); attack-type matching is only the fallback.
- **Your familiar tanks; your HP is the run.** Your HP does not refill between a board's battles and your death
  ends the board; a familiar's costs one beast. Snarl goes out whenever it is ready (its Cover takes all your
  damage), and Challenge only pulls the enemy back to save a familiar under 25% while you are above 70%.

## v0.1.104 — 2026-10-22

### Beastmaster — the Crucible of the Unbroken
- **A Crucible window.** On a board it shows the enemy you are fighting, what it is weak to, what each of its
  moves does and who it goes for, the rest of that battle's lineup, and which of your familiars hit the weakness
  (captured ones first). Read straight from the game's own Crucible data, all five boards. Opens on entering a
  board; `/dae crucible` any time; also available as an edge-dock tab.
- **Snarl and Challenge are used for you.** Snarl keeps your familiar tanking while it is above half HP; when it
  drops under 30% with the enemy on it, Challenge takes the enemy onto you (not when you are under 40%).
  Settings ▸ Beastmaster ▸ Crucible of the Unbroken.

### End a striking-dummy fight
- **An "End dummy fight" button** in the main window (and `/dae dummy`) does what the dummy's own "Reset
  Striking Dummy Enmity" does — and keeps at it until combat has really ended: the rotation pauses, your pet
  heels (and is sent Away if it keeps fighting), your chocobo withdraws, and the reset repeats while your
  damage-over-time and stray hits would pull the dummy back. Daedalus stays enabled.

## v0.1.103 — 2026-10-19

### Edge dock — a Party tab
- **Party Coordination can live on the edge dock.** Turn on **Party Coordination tab** under Settings ▸
  Display ▸ Window Behavior ▸ Edge dock and a "Party" tab pops the whole window out — roster, target
  mode, limit break, burst readiness and alerts. It shows while the LAN coordinator is on, and drags to any
  edge like the others.

## v0.1.102 — 2026-10-19

### Edge dock — put a tab anywhere
- **A tab now stays exactly where you let go of it,** anywhere along any edge, instead of snapping to the
  middle. Drop one onto another and the two sit side by side, centred on where you put them.
- **Charon's tabs work the same way.** Daedalus and Charon tabs can share any edge, top and bottom included,
  and never cover each other. Update both plugins: an older one lays its tabs out without the other's.
- **Reset tab positions** (Settings ▸ Display ▸ Window Behavior ▸ Edge dock) puts both tabs back in
  the middle of the left edge.

## v0.1.101 — 2026-10-19

### Edge dock — an Occult tab, and tabs on any edge
- **The Occult HUD can live on the edge dock too.** In Occult Crescent an "Occult" tab sits under the
  Daedalus one and pops the HUD out the same way. Off by default — turn on **Occult Crescent tab** under
  Settings ▸ Display ▸ Window Behavior ▸ Edge dock.
- While it is on, the floating Occult HUD no longer opens by itself when you zone in.
- **Drag a tab to any edge — top and bottom too.** Press on a tab, drag, and let go near an edge; the edge
  it will land on lights up gold. Each tab remembers its own edge, so Daedalus and Occult can sit apart. A
  plain click still pins the panel. On the top and bottom the tabs run along the edge and the panel drops
  down or pops up.
- The same choice is in Settings as **Daedalus tab edge** and **Occult tab edge**, replacing the single
  Right edge setting (a right-edge Daedalus tab stays on the right).

### Gap closers — checked where you actually land
- **A gap closer's safety check now looks at where the dash stops**, at the edge of the target's hitbox,
  instead of the target's centre. On a big boss those can be several yalms apart: the centre was clear while
  the landing spot sat inside a line attack about to go off (Elm Gigas, Ancient Aero).

## v0.1.100 — 2026-10-16

### Edge dock (trial)
- **A "Daedalus" tab can sit on the edge of your screen.** Point at it and the main window's controls pop out
  beside it; click it to keep them out, click again to let them go. Off by default — turn it on under
  Settings ▸ Display ▸ Window Behavior ▸ **Edge dock (trial)**, with **Right edge** to move it across.
- The ordinary window still opens with /daedalus, and can stay closed while you use the tab.
- **It shares the edge with Charon's dock.** On the same side the two stack as one group — Daedalus above,
  Charon below — instead of drawing on top of each other, and close up when one goes away.

## v0.1.99 — 2026-10-13

### Patch 7.57
- **Rebuilt for patch 7.57** (Dalamud 15.0.3.7). This version needs that Dalamud or newer.

### Beastmaster — the rotation now reads the real job gauge
- **TP, Familiar TP and the instinct diamonds are read from the game** instead of guessed. Until the 7.57
  Dalamud update the Beastmaster gauge could not be read at all, so the rotation inferred "out of TP" from the
  game refusing an axe and counted the diamonds itself.
- **Rally waits for the right number of diamonds:** all three at level 50 (exactly the 250 TP that upgrades your
  axes), two below 50. **Rallying Cheer** fires when your familiar's TP is under 100.
- **The level 50 finisher is now played.** With 250 TP and half of the centre lit, the rotation uses the upgraded
  skill of the opposite half to complete Universality. It picks Calamity or Risen Fall, the two that do not rush
  you at the target.
- **Trick combos answer what is actually lit.** The axe that follows your familiar's Trick is chosen from the
  Heart shown on the gauge, the moment it lights, instead of from a per-beast table and a timer.
- If the gauge cannot be read, the rotation falls back to the old behaviour rather than stopping.

### Beastmaster — a familiar is kept out for you
- **A Battlehorn is blown whenever you have no familiar out** — after a death, a zone change or a Parting Blow.
  Without one the job has no Trick, no combos and no Tempered Release, and until now it stayed that way until
  you pressed a horn yourself.
- **The beast that was out comes back** when its horn is ready; otherwise the next horn in line goes out, which
  is the swap after a Parting Blow.
- The horn is a one-second cast, so it waits until you are standing still, on foot and not already casting.
- New setting: Beastmaster ▸ Familiar ▸ **Keep a familiar out** (on by default).

### Beastmaster — the rest of the kit is now pressed
- **Rally** when your axes have run out of TP, once two Trick combos' worth of Mastered Instinct is banked.
- **Rallying Cheer** when Trick has run out of Familiar TP.
- **Shield Charge** for its damage — only from inside melee range, so it never dashes you across the room.
- **Borrow**, once Tempered Release is spent, and then **the action Beast Mode turns into**: Beastskin on
  cooldown, Vileskin or Scaleskin below 80% HP, Seedsower with enemies close, Soul Crush in melee, Scouring Ash
  when you have a debuff to cleanse. Cloud Skim (a dash) and Quelling Wave are left to you.
- New settings under Beastmaster ▸ Familiar: **Use Rally and Rallying Cheer**, **Use Shield Charge**,
  **Use Borrow and Beast Mode** (all on by default).

### Targeting — a boss's part is an enemy
- **Parts of a boss that are targets of their own are now attacked**: the Voracious Maw that holds whoever the
  Decaying Gourmand ate (the Lost City of Amdapor), and weak points like it. They were filtered out as "not an
  enemy", so even with one targeted by hand the rotation kept hitting the boss.
- With Minerva as the engine, a fight that names such a part as the priority target is now followed.

## v0.1.98 — 2026-10-11

### Occult Crescent — Phantom Dancer's last two actions
- **Mesmerize** (Dancer Lv4) is kept up on your target: 5% more damage taken for 100 seconds (and 40% off its damage
  for the first 4). Not on a target that already has it or Cannoneer's Silver Sickness (they don't stack), nor one
  about to die.
- **Steadfast Stance** (Dancer Lv3) goes up when you're hurt in combat: a barrier for 10% of your max HP. Always on
  yourself — cast on a party member it rushes you to their side, which Daedalus never does for you.

### Occult Crescent — six more phantom actions are now used
- **Occult Unicorn** (Ranger Lv6): the 40,000 party barrier goes up when you or the party are hurt in combat.
- **Phantom Rejuvenation** (Oracle Lv4): started as soon as anyone is chipped, since its heal lands 20 seconds later.
- **Recuperation** (Oracle Lv2): cast on a party member carrying a cleansable debuff that will still be there when
  the cleanse arrives 20 seconds later.
- **Phantom Doom** (Oracle Lv3): tried on ordinary enemies, up to three times each (it only has a chance to land).
  Never on critical-encounter or FATE enemies. It shares a recast with Recuperation, which goes first.
- **Occult Blink** (White Mage Lv3): on whoever is lowest and in trouble, to swallow the next magic hit.
- **Vigilance** (Thief Lv3): cast out of combat with an enemy targeted within 30 yalms, so the pull starts with
  +60% critical hit rate. Never while mounted.

### Occult Crescent — Treasuresight
- **New "Treasuresight" button in the Occult Crescent window**, shown once Freelancer reaches Lv10. It switches you
  to Freelancer, casts Occult Treasuresight and switches you back. Occult Treasuresight has to be on the Freelancer
  duty bar.
- **The coffer count stays in the window.** The answer ("4 silver · 27 bronze") is shown under the button with how
  long ago it was taken, instead of scrolling away in chat.
- **The "Use Occult Treasuresight" setting now does something.** It was read by nothing. Ticked, and while you are
  playing Freelancer, the count is refreshed once a minute out of combat (never while mounted).

### Beastmaster — your familiar uses its signature move
- **Tempered Release is now ordered for you**, once per summon, at your target, as soon as it is ready in combat. Until now the
  rotation only ordered Trick (and Parting Blow, if you turned it on), so each beast's own move — Meteor, King's
  Will, The Ram's Voice and the rest — never went out unless you pressed it.
- **With Parting Blow on, the release goes first**, so it is never lost when the familiar leaves.
- **Two beasts are held back.** Wespe's Final Sting sends the familiar away, so it only fires with Parting Blow
  on. Sabotender's Hypodermic Hustle puts a DoT on you, so it waits until you are above 50% HP.
- New setting: Beastmaster ▸ Familiar ▸ **Use Tempered Release** (on by default).

## v0.1.97 — 2026-10-06

### Fix — fewer regen GCDs on a tank who doesn't need them (Astrologian, White Mage)
- **"Heavy damage" no longer means a boss hitting the tank.** It raised Aspected Benefic and Regen to 95% whenever
  the party took 300 damage a second — which a boss's auto-attacks do at almost any level — so the regen went out on a
  90% tank every 15-20 seconds, about a quarter of an Astrologian's GCDs. It now also needs the party to be losing 5%
  of its combined HP every second (a wall-to-wall pull, a raidwide).
- **One group heal instead of a single heal each.** With two or more party members low enough to each need a GCD
  heal, the Astrologian casts Aspected Helios / Helios once, even while the tank sits near full and holds the party
  average up (it cast three Aspected Benefics in five seconds instead).
- **Essential Dignity goes first.** When it's ready and covers the hurt party member, the Astrologian no longer casts
  a GCD heal on them a moment before it lands.

## v0.1.96 — 2026-10-05

### Fix — Astrologian, checked at level 71
- **Gravity now goes off on packs you are standing back from.** It hits 8 yalms around its target, but Daedalus counted
  enemies within 5 yalms of the Astrologian, so a healer at range never saw a pack and spread Combust instead.
- **A mature Earthly Star no longer stops your GCD heals**, and it detonates at 2 injured in a 4-player party (it
  waited for 3, so a tank at 15% with everyone else full got no heal until the star expired).
- **Lady of Crowns is used on the default setting** (it only ever fired in "Emergency only"), including just before
  the next draw would replace her. **Lord of Crowns** waits for an enemy within its 20 yalms of you.
- **Aspected Helios** isn't recast on top of its own regen (plain Helios heals instead), and the pre-emptive Aspected
  Benefic skips someone who already has it.
- Ranges and levels corrected from the game's data: Helios, Aspected Helios and Celestial Opposition reach 20 yalms,
  Collective Unconscious 30, Earthly Star 20; Play III is level 30, Aspected Helios 40.

### Astrologian — free heals first, more damage GCDs
- **The free oGCD heals now go before the GCD heals.** The old defaults had them backwards (Aspected Benefic at 75%,
  Essential Dignity at 60%; Helios and Celestial Opposition sharing 70%), so the Astrologian spent damage GCDs while
  free heals sat ready. Now: Essential Dignity 70%, Aspected Benefic 65%; Celestial Opposition (new slider), Lady of
  Crowns and Earthly Star 75%, Helios 65%. Your settings move only if they were still on the old defaults. Below
  level 78, Essential Dignity's single charge uses the higher threshold (there is nothing to bank).
- **Earthly Star goes down on cooldown in combat** — free damage and healing every 60 seconds — when the enemies will
  live long enough for it to mature (10 s); not under a pack about to die. Toggle: Earthly Star ▸ Place on cooldown.
- **Fix — Beastmaster auto-capture never fired by itself**: it times Capture off the enemy's time-to-kill, which only
  Paladin was ever given, so it always stood down with "no confident TTK". Every job now gets the estimate.

### Fix — DoTs on the whole pack, and Astrologian without its job-quest skills
- **DoTs now go on the rest of a pack** when the targeting pick can't take one (already dotted, or about to die). Under
  Tank Assist the party burns the tank's target, so nothing else in a trash pack was ever dotted. Only enemies already
  attacking your party are dotted — never an unpulled mob or someone else's. All jobs with DoTs.
- **Astrologian dots the pack, then Gravities it.** With 3+ enemies in Gravity's reach it used to skip Combust
  altogether. Now Combust goes on each mob that will live long enough to out-damage one more Gravity (about 20 s
  with three enemies, 26 s with four; never with five or more), and Gravity does the rest.
- **Astrologian without Aspected Helios, Gravity, Synastry, Collective Unconscious or Celestial Opposition** (job-quest
  unlocks) now falls back cleanly: plain Helios for group heals instead of none, and an unlearned Celestial Opposition
  no longer holds the group-heal slot so Helios couldn't go out.
- Debug: the DoT line shows "DoT: up (Ns left)" while it is ticking (it said "no target"), and the AoE line says when
  no AoE spell is learned.
- **Missing window names the quest**: each locked ability shows the job quest that unlocks it ("Gravity (Lv.45) — quest:
  Ewer Right"). An ability that only counts as learned through its level-learned upgrade (Gravity through Gravity II at
  82) says so, and that it is locked again when synced below the upgrade's level until the quest is done.
- Debug ▸ Astrologian: a **Card buffs** column beside Cards lists every card, who has it from you, and the seconds
  left.

## v0.1.95 — 2026-10-05

### Settings — pick the navmesh plugin Daedalus moves through
- **Settings ▸ General ▸ Boss handling ▸ Navmesh plugin**: Auto (Ariadne when it is loaded, otherwise vnavmesh),
  Ariadne, or vnavmesh. Daedalus always moved through vnavmesh; with Ariadne loaded as well, Minerva walked the
  character through Ariadne while Daedalus drove vnavmesh, both took over movement, and a walk "ran" for nearly a
  minute while the character stood still and cast nothing. Auto now picks the same plugin Minerva does. The Debug
  window's vNav line says which plugin is in use.

## v0.1.94 — 2026-10-04

### Fix — Astrologian's healing lockout no longer stops all healing
- **"Healing lockout" held every heal**, including Stellar Detonation and Microcosmos, the very releases it was
  waiting for, and it also fired on Divining (Oracle ready, up to 30 seconds). It now holds only the GCD heals while
  Macrocosmos or a mature Earthly Star is up; detonations, oGCD heals, Esuna and Doom top-offs still go out.
- Healers' damage readout now says **why** a hard cast is held (moving, this spot isn't safe, or a raidwide/buster
  due) instead of just "mechanic imminent".

### Settings — choose which plugin is polled for movement
- **Settings ▸ General ▸ Boss handling ▸ Movement polled from**: the plugin Daedalus asks "is something moving the
  character right now?" — while it says yes, Daedalus's own movement stands down and dashes wait. Same as the
  mechanics engine by default; or BossMod Reborn AI, Minerva, or vnavmesh only. The Debug window's Current State
  shows which plugin is polled and whether it says it is steering.

## v0.1.93 — 2026-10-04

### Automation — Sprint out of what you cannot walk out of in time
- **Minerva now says when a dodge needs Sprint**: the way out is longer than walking covers before the mechanic lands.
  Daedalus presses Sprint then (Nav: **Sprint for Dodges**, on by default, Minerva only). In Eale's Arresting Gaze the
  way out was 18.4y with 2.9s left; walking covers 17.4y and the character was paralysed a yalm and a half short,
  sprinting only half a second before the hit. Sprint at the start covers about 22y.

## v0.1.92 — 2026-10-01

### Fix — Beastmaster settings no longer pop the Bestiary open
- **Opening the Beastmaster settings opened the Master's Bestiary**, and the horn **Set** buttons stayed greyed out
  until you closed it. The horn setter now does nothing until you press Set.

### Automation — a quest battle's requests are pressed out of combat too
- **Minerva now plays whole solo duties** from BossmodReborn's quest battle scripts, and they ask for things before any
  fight: Hide before a sneak, Swift Deception in A Frosty Reception, Physick on the wounded you walk up to. The
  role-play layer now presses what Minerva names in or out of combat. Minerva names actions only inside a quest duty,
  so nothing else changes.

## v0.1.91 — 2026-09-30

### Fix — your job stops walking you around while you play someone else
- **Playing Y'shtola in The Will of the Moon, the character kept running off**, toward a staff or away from Magnai,
  and a caster on the move cannot cast: the centre staff took one Stone IV of the two it needed and the duty was
  lost. Your own job's movement (a melee job's walk to melee range, positional hops, a tank's walk-in) was still
  running underneath the role-play kit. While a role-play kit is being played it now stands down, and Minerva does
  the moving for the character on screen.

### Beastmaster — which enemies count, in the Bestiary list
- **Bestiary: where to catch them** now lists, under each beast, the enemies that count as it (Black Eft for
  Salamander, Roselet for Flying Trap, and so on) — the same community-compiled names auto-capture goes after.

## v0.1.90 — 2026-09-30

### Automation — play the character a quest battle gives you
- **In quest battles where you play someone else, Daedalus now plays their kit** instead of sitting idle with your
  job's rotation and nothing to press. Minerva's boss module decides what to use and on whom; Daedalus presses it. The
  first is The Will of the Moon: as Y'shtola it keeps Hien alive (he drops fast under Tomahawk and Tranquil
  Annihilation, and losing him fails the duty), keeps Aero II on Magnai, uses Stone IV otherwise and Aetherwell when
  low on MP. More characters follow. Toggle: Nav Control -> **Play Role-play Kits** (on by default). Needs Minerva
  with the matching update.

### Fix — Beastmaster actually lands its combos
- **Trick and your axe now go out as a pair**: the familiar's Trick first, then the axe one step clockwise
  of its colour (red → blue → yellow → green), which is the intentional combo and banks Mastered Instinct
  for Rally. Before, the axes and Trick fired on their own and only combined by chance. The axe waits for the
  familiar to act first — press it too early and it lands first, and the combo comes out backwards.
- Daedalus knows every beast's Trick colour, and which beast is out from its name or the Battlehorn you
  pressed. A ready axe or Trick waits up to 12 seconds for its partner, then goes alone rather than sit on
  a full bar. With no familiar out, or one it can't identify, it plays as before.

### Beastmaster — teams for your Battlehorns, and where to catch every beast
- **Auto-set Battlehorns** (Beastmaster settings -> Battlehorns): tick it and pick a team from the dropdown.
  Out of combat, when your horns don't match the team, Daedalus opens the Master's Bestiary, puts the team on
  your three horns and closes it again. Teams: single target /
  Crucible piercing-weak (Damselfly, Mantis, Wespe), Crucible slashing-weak, balanced utility, dungeon AoE,
  party support, levelling, and **My saved horns** ("Save current horns" keeps whatever you have on them now).
  A beast you haven't caught falls back to the next pick for that horn, or the horn is left alone. Clear the
  Bestiary's filter and sort first. The teams come from popular community postings; they are starting points
  and do not guarantee victory in the Crucible.
- **Set a Battlehorn** (same section): shows what is on your three horns now; for each horn, pick one of your
  caught beasts from its dropdown and press **Set** — Daedalus opens the Bestiary, puts it on the horn and closes
  it. Needs Auto-set off, or the team would be put back.
- **Auto-capture knows which enemies are which beast**: it used to act only on enemies you had scanned with
  Gauge. It now carries a community-compiled list of 314 enemy names (Black Eft is a Salamander, Roselet a Flying
  Trap, and so on) and captures any of them whose beast you don't have yet, as long as the enemy isn't above your
  level. A Gauge scan of an enemy still overrides the list, and names the sources disagree on are left out.
- **Bestiary: where to catch them**: all 50 beasts with capture level, Trick colour and where to find them,
  caught ones in green. **Flag** puts the map flag on the spot and opens the map.

### Fix — hook warning on every load
- Dalamud logged "Hook verification failed" for Daedalus's fly-text hook on every start: the game function
  gained a new shape. The hook now matches it, so the original gets the right arguments.

## v0.1.89 — 2026-09-27

### Fix — Summoner no longer stutter-steps below level 62
- **Summoner kept starting Ruin II while moving and cancelling it on the next step**, over and over, whenever it
  was below Ruin IV (any sync under level 62). Ruin II was treated as instant; it is a 1.5-second cast. On the move
  without Swiftcast or Further Ruin, the GCD now waits for you to stop instead of starting a cast it cannot finish.

## v0.1.88 — 2026-09-27

### Automation — pull the boss when only NPCs are with you
- **With Trust or Duty Support, nobody pulled the boss** unless you did it by hand: the NPCs wait for you, and the
  rotation never opens out of combat. Now, when Minerva is the boss engine and the only others in your party are
  NPCs, your toon targets the boss and opens on it from where it stands. Toggle: Nav Control -> **Pull When Nobody
  Else Will** (on by default). Needs Minerva with the matching update.

### Automation — click what the fight needs clicked
- **Toons now interact with the object a boss mechanic needs** once they are in range, when Minerva is the boss
  engine: Aulus mal Asina's Empty Vessel after Mind Jack, Aurum Vale's fruit, Naadam's ovoo and the rest. Minerva
  names the object and walks the toon there where the fight needs it; Daedalus does the click. Toggle: Nav Control ->
  **Interact for Mechanics** (on by default). Needs Minerva with the matching update.

## v0.1.87 — 2026-09-26

### Fix — a disabled Daedalus stops your target being grabbed
- **With Daedalus switched off, the Questionable bridge kept setting an enemy as your target** every
  time you had none — so a healer clicking a party member was pulled straight back onto a mob and
  couldn't target anything. It now only targets while Daedalus is on, the same as the rotation.
- **Odysseus** did the same during quest fights: with Daedalus off nobody fights, so its combat step
  kept pulling and re-targeting the nearest mob every tick. Daedalus now tells Odysseus when you've
  switched it off, and Odysseus waits instead of pulling (update Odysseus too).

### Automation — Odysseus can pause the rotation for a quest item
- **Quest steps that want an item used on a mob "once it is below half health" now work at high level.**
  One GCD at level 100 killed the mob from full, so it never sat below half long enough to take the
  item. Odysseus now asks Daedalus to hold its actions for the fight; your auto-attack chips the mob
  down, and the item goes on in time. The hold renews every few seconds while Odysseus wants it and
  lapses on its own otherwise, so it can never leave you standing idle (update Odysseus too).

## v0.1.86 — 2026-09-26

### Fix — healers actually heal a Doomed toon to full
- **A Doomed party member is now healed to full even when they look healthy.** Doom only clears at
  100% HP, and a toon at 83-85% died to its own Deep Freeze Doom twice while the Sage cast Dosis.
  Healers already picked the Doomed toon first, but every heal then checked their real HP against
  its own threshold and skipped them.
- Each healer now tops them off before any other heal or damage, with its strongest heal on hand:
  - **White Mage:** Benediction, else Tetragrammaton, else Afflatus Solace or Cure II.
  - **Sage:** Druochole or Taurochole, else Diagnosis.
  - **Astrologian:** Essential Dignity, else Celestial Intersection, else Benefic II.
  - **Scholar:** Lustrate, else Physick. No Adloquium: a shield doesn't clear Doom.
- The same goes for the Oracle's False Prediction and for a top-off called from another box.

## v0.1.85 — 2026-09-26

### New — toons walk to a dead healer to Phoenix Down them
- **When the only healer dies out of Phoenix Down range, a toon now walks over and raises them.**
  Before, the Phoenix Down only fired from within 15 yalms, and nothing ever brought anyone that close
  — a healer lay dead for three and a half minutes in Appalling Behavior.
- The living non-tank nearest the body goes first, tanks last, and the next toon only sets off 10
  seconds later, so the whole party doesn't leave the boss at once. Whoever starts the cast claims the
  body and the rest stop.
- Works under Minerva (update Minerva too — older builds just skip the walk); the Revive tab shows
  "walking to <healer>".

## v0.1.84 — 2026-09-25

### Fix — Samurai lands its positionals under Meikyo Shisui
- **After an Iaijutsu, when both Getsu and Ka are missing and you're already on a flank, the first
  Meikyo stack now goes on Kasha**, so it needs no walk, and the walk to the rear for Gekko gets a whole
  GCD. Before, Gekko went first from the flank and missed its positional nearly every time (16 of 22
  misses across three boss fights).
- The positional hint sent to your movement plugin now follows the same finisher order, so it asks for
  the side the next Meikyo finisher actually needs.

## v0.1.83 — 2026-09-25

### Fix — healers drop a long phantom cast to answer a Doom call
- **A healer halfway through Occult Comet (8s) or a Phantom Summoner cast (4-6s) now cancels it when a
  party member needs healing to full** — the Phantom Necromancer's Deep Freeze call, a Doom, or False
  Prediction — so its own heal goes out next instead of after the cast.
- While that call stands, the healer doesn't start another long phantom cast, and phantom spells no
  longer take the GCD ahead of the healer's own heals.

## v0.1.82 — 2026-09-25

### Fix — Time Mage stops recasting Slowga on enemies that resist it
- **Occult Slowga is no longer cast over and over at an enemy that shows "Resist" or "Immune".**
  It waits for Slow to be missing before casting, and an enemy that can't be slowed never has it, so
  the Time Mage kept spending GCDs on it. Once an enemy resists, Daedalus leaves it alone for the rest
  of its life; the rest of the pack still gets slowed.

### New — Time Mage uses Mage Masher, Dispel and Quick
- **Mage Masher (level 3) is now kept on your target** — 10% less magic damage from it for 60
  seconds, on a 30-second recast, so it stays up. It's a weave, so it never costs a GCD. Skipped on a
  target that already has it, one about to die, or one that resisted it. Toggle in Settings ▸ Occult
  Crescent under Time Mage.
- **Occult Dispel (level 4)** strips Damage Up, Evasion Up, Magic Damage Up or Dark Defenses off your
  target. It only costs a GCD when one of those is on it, and gives up on an enemy it doesn't work on.
- **Occult Quick (level 5)** goes on you in combat: 10% faster casts, GCDs and auto-attacks for 20
  seconds. Held while another instant-cast buff is running, and during a Red Mage's burst.

### Fix — Phantom Oracle: a prophecy is never left to expire
- **Predict is only used on a target that will live long enough to play a card** — 20 seconds or
  more by its time-to-kill, or a fresh pull. Before, it could open a prophecy on a nearly dead mob,
  and if nothing was played in time it turned into False Prediction, which kills the Oracle.
- **When the fight ends with a prophecy still open, the Oracle plays whatever card is up right away**
  (out of combat, no target, or the target about to die) instead of waiting for a better one.

### New — surviving False Prediction
- If False Prediction does land, every healer now heals that toon ahead of everyone else until it's
  full again, the same way Doom is handled. The Oracle also announces it to the healers on your other
  boxes, with a chat line.
- The same priority now also applies when healers use damage-intake triage, which ignored Doom before.
- **The Oracle casts Invulnerability the moment False Prediction lands** (HP can't drop below 1 for
  8 seconds) — on itself, or on another party member who has it.

## v0.1.81 — 2026-09-25

### New — Bozja: Lost Actions
- **Daedalus now uses the Lost Actions RSR's Bozja rotation uses** — whichever you've set to a duty
  action slot from your holster:
  - **Raise:** Lost Arise (and Lost Sacrifice, off by default because it KOs you 10 seconds later).
    Two toons never start on the same body, and it reports to the Revive tab.
  - **Heals:** Lost Cure, Cure II, Cure III, Cure IV and Full Cure on anyone below the heal threshold;
    the area heals need 2 or more hurt. Weave heals go first.
  - **Barriers:** Lost Stoneskin on whoever the enemy is casting at, Stoneskin II on everyone near you
    when an AoE is coming.
  - **Party buffs:** Lost Protect, Shell (either tier), Bravery and Bubble — on you, then every party
    member in 30y. Renewed before running low out of combat; in combat only a missing one is cast.
  - **Forges:** Spellforge for physical attackers against an enemy with Magical Aversion, Steelsting
    for healers and casters against Physical Aversion.
  - **Damage:** Lost Burst and Rampage on 2+ enemies (or only against the matching aversion — your
    choice), Flare Star, Lost Slash, and Seraph Strike (never on a healer, and only onto a safe landing).
  - **Combat buffs:** the Fonts of Power and Magic, Chainspell, Banners of Honed Acuity and Honored
    Sacrifice on cooldown; Lost Focus only on a GCD your job leaves free. Banner of Solemn Clarity is
    off by default — it ends the moment you act or move.
- Your toons don't double up: one that sees another already casting the same thing on someone
  picks the next person.
- New **Bozja** page in Settings: a toggle per action (with a live [SLOTTED] tag), "Buff the party too",
  the heal threshold, and the Burst/Rampage mode.

## v0.1.80 — 2026-09-25

### Fix — toons stop picking fights with strangers' mobs in Bozja
- **In open-world zones like the Southern Front, toons attacked mobs other players were fighting**,
  and pulled untouched ones, instead of helping their own party. "This mob is in a fight" was being
  treated as "this mob is in *our* fight" — true in a dungeon, not in a zone full of strangers.
- A mob now counts only if it's fighting your side: you, your party, a Trust ally, or a pet one of
  them owns. A mob that's merely wounded no longer counts, since strangers wound mobs constantly.
- **"Include hostiles without your in-combat flag" is now "Include mobs fighting your alliance".** It
  was a blanket "every hostile counts"; now it adds only mobs fighting your alliance, which is what
  alliance raids need, and never a stranger's fight. It also only applies while your group is in
  combat again, as its description always said.
- To have a DPS follow your tank's target rather than choose its own, set its targeting to **Tank
  Assist**.

### Fix — Phoenix Down: one toon at a time, and cancelled casts retry
- **Two toons would cast Phoenix Down on the same body.** The game reports an item use as failed even
  when the cast starts, so each toon thought it had been refused and never told the others. Daedalus
  now watches the cast bar instead, and announces the cast the moment it actually begins.
- When several toons notice at the same moment, they now take turns in a fixed order, a second and a
  half apart, so the first one's announcement reaches the rest before they start.
- **A cast cancelled partway — by a dodge, say — no longer counts as used.** Nothing was spent, so it
  retries after two seconds instead of locking the item out for the rest of the fight.

### Fix — Samurai closes to melee instead of spamming Enpi
- **Samurai threw Enpi the instant a target was out of reach**, even when it was already walking
  back in or had Gyoten available — so an add across the arena got a stream of weak ranged hits
  instead of melee.
- Now, out of melee: **Hissatsu: Gyoten** dashes you in if you have 10 Kenki and the landing spot
  is safe; if you're already closing and will arrive within about a GCD, it waits for the melee hit;
  and **Enpi** is only thrown when you genuinely can't get back in.
- New "Gap close with Hissatsu: Gyoten" toggle under Samurai settings. Gyoten goes through the same
  safety check as every other gap closer, so it won't dash you onto ground that's about to go off.

## v0.1.79 — 2026-09-20

### New — a Revive tab in the Debug window
- **Every way Daedalus can rez now reports to one screen**: your job's raise, Phoenix Down,
  Variant Raise and the Occult phantom raise, each with the reason it is or isn't firing and how
  long it's been saying so.
- It also lists who's actually down, how far away they are (raises reach 30y, Phoenix Down only
  15y), whether a raise is already pending on them, and any reservation held by another toon.
- Each path already worked this out every frame and then dropped it somewhere different — a job
  tab, a line nobody reads, or nowhere at all — so "why did nobody rez" meant guessing.

### Fix — healers can rez again inside variant dungeons
- **Nothing was getting rezzed in a variant dungeon — not by the healer, not by anything.** The
  variant action layer claims the GCD before your job's own rotation runs, so with a body on the
  floor it kept taking the window your Sage needed for Egeiro. Only inside variant duties, which
  is why raising worked fine everywhere else.
- The layer now stands down from the GCD whenever your own job has somebody it could raise, and
  still takes it for its own Variant Raise. Same guard the Occult phantom layer already had — it
  hit this exact problem and this layer was never given the fix.
## v0.1.78 — 2026-09-20

### Fix — Variant Cure heals the party, and Spirit Dart stops re-applying itself
- **Variant Cure was a self-heal.** It read your own HP and cast on you, so a Cure slotted on a DPS
  could never be spent on the tank dying next to it. It now picks whoever is lowest below the
  threshold, anywhere in its 30y range. New "Cure yourself only" toggle if you'd rather it didn't.
- **Spirit Dart was re-applying its DoT every few seconds.** Sustained Damage stacks per source, so
  the check is "is *my* dart still up" — but it was matching the status owner against the wrong id,
  so your own DoT always looked missing and the dart went out on its 2.5s recast instead of every
  ~27s, burning a weave slot each time. Other toons' darts still never suppress yours.

## v0.1.77 — 2026-09-20

### Fix — Variant Raise now actually gets used
- Variant Raise was set to leave a dead DPS to a living healer — but nothing ever gave up waiting,
  so in any party with a healer still standing (which is almost always) it never fired at all.
- It now steps in after 10 seconds if the healer hasn't raised them, matching what the Occult
  phantom layer already did. A dead healer is still picked up immediately, as before.
- When it does hold off, Debug ▸ Occult now says why — waiting on the healer, not selected for this
  run, on cooldown, needs a hard cast while you're moving, out of range — instead of just showing
  "nothing eligible" with a body on the floor.

### New — dodge first, then the rotation takes over
- **Being raised inside an AoE used to kill you twice.** After a raise you're immune to damage for
  10 seconds — but only *until you act*. Daedalus attacked on the very first frame, which spent that
  immunity instantly and let the same AoE finish you where you stood, with no dodge awareness at all.
- Now it holds off attacking, and stops walking you back to the boss on melee and tanks, so your
  dodge plugin moves you out first. Movement doesn't break the immunity, so you stay untouchable
  while it happens.
- **The rotation takes back over the moment you're clear** — standing still, nothing steering you,
  and on ground that reads safe. It doesn't sit out the rest of the invulnerability once the dodge
  has done its job, so a raise costs a moment rather than ten seconds.
- Pressing something yourself also hands control straight back, since that consumes the buff.
- Settings ▸ General caps the wait for the case where you never read clear (default 10s, the length
  of the buff). 0 disables it.

### Fix — gap closers no longer dash you into ground that's about to go off
- A gap closer roots you for the length of its dash. Onslaught fired a tenth of a second into a
  cast, the dodge wanted five yalms and couldn't move until the dash ended, and the hit landed with
  a vulnerability stack.
- Daedalus only checked whether the dodge was *already* steering, which it wasn't yet — but the
  ground already knew. It now also checks the spot stays safe for as long as the dash roots you.

### Fix — under Minerva, where you're walking to is checked before you go
- Every travel destination read as safe under Minerva, so the max-melee approach walked straight
  back into an AoE the dodge had just stepped out of.
- Daedalus now asks Minerva whether the destination is somewhere it forbids, and whether the line
  to it is clear, instead of assuming a spot it can't measure must be fine.

### Fix — the facing recovery no longer turns you into a gaze
- A look-away mechanic turned a Warrior away from the boss; the next GCD was refused because it
  wasn't facing, and the facing recovery snapped it back onto the boss's bearing — which was the
  orb's. It was petrified two seconds later.
- Nothing will turn you toward a target while a look-away is active. A GCD dropped for facing is
  lost damage; turning into a gaze is a wipe risk.

## v0.1.76 — 2026-09-19

### New — stop throwing away your post-raise invulnerability
- **Being raised inside an AoE used to kill you twice.** After a raise you're immune to damage for
  10 seconds — but only *until you act*. Daedalus attacked on the very first frame, which spent
  that immunity instantly and let the same AoE finish you where you stood.
- Daedalus now holds off attacking while the buff is up, and stops walking you back to the boss on
  melee and tanks. Movement doesn't break the immunity, so your dodge plugin walks you clear while
  you're still untouchable — dodge first, attack once you're safe.
- The hold ends the instant the buff does, including when you press something yourself, so taking
  manual control hands the rotation straight back.
- Settings ▸ General has a cap (default 10s, the length of the buff). Lower it to get back to
  damage sooner at the cost of less time to be moved clear; 0 disables the hold.

<!-- LATEST-END -->
## v0.1.75 — 2026-09-17

### Fix — no more pulling the next pack while the tank is fighting
- **Casters and everyone else now leave untouched mobs alone.** Once any party member was in
  combat, every hostile nearby counted as a valid target — pulled or not. The nearest mob to a
  backline caster is very often a pack nobody has touched, so it got hit, and then it came.
- A mob only counts as part of the fight if it's actually in it: fighting someone, coming for you,
  or already wounded. "My party is fighting" no longer means "everything here is fair game".
- This also stops untouched mobs inflating AoE target counts. An AoE fired because the count
  looked high enough would clip the next pack and pull it — so that route is closed too.
- If you *want* the old behaviour, Targeting still has "include hostiles without a combat flag";
  it's off by default and now the only thing that waives the check.

### Fix — healers now follow the Focus target command
- **"Focus this target" was silently ignored on healers.** A Sage kept casting Dosis at whatever
  its own auto-target had picked while the rest of the party switched. Healers now follow Focus.
- Healing is untouched: every heal picks its own target, so only the damage casts move.
- Healers still sit out **Split** and **Kill Adds** on purpose — those modes spread the party
  across different enemies, and a healer chasing its own add is out of range of the party.
- The Focus readout in the party window counts healers now, so you can see them comply.

### Fix — casters actually hold their range under Auto-Manage BMR AI
- **"Ranged Stand Distance" never reached BossMod Reborn.** The preset told it how far a backline
  job should stand but never which ally to stand off, and BMR ignores that module entirely without
  one — so its own default (2.6y, the melee figure) governed, and casters walked in and hugged the
  boss. The preset now names the tank as the anchor.
- **The distance is pushed to BMR as well**, so the slider moves the number BMR actually uses
  instead of only the one in the preset.
- **Two Movement Cadence options were named after BossMod but never belonged to it.** "Yield
  movement to BossMod" is now "Yield movement to the boss engine", and "Hold BMR movement while
  casting" is now "Hold movement while casting" — both have always followed whichever engine Boss
  Handling selects, so under Minerva they yield to Minerva and ask it to hold. Your settings are
  unchanged; only the labels were wrong.
- **Both now sit in Settings ▸ General ▸ Boss handling**, beside the engine they follow, instead of
  in the Nav panel. The Nav panel keeps their live readouts and points at the new home.
- **Auto-Manage BMR AI moved there too, and is hidden unless BossMod Reborn is the engine.** It only
  ever managed BossMod's preset, and under Minerva it already did nothing — so the switch is no
  longer offered there. Its stand-distance sliders travelled with it.
- **New: "Ranged Min Distance" (default 1y).** BMR's band used to start at the hitbox, so a caster
  pushed under the boss had no reason to leave and micro-adjusted there instead of casting. Melee
  and tanks keep no floor — their range is the hitbox.
## v0.1.74 — 2026-09-17

### Fix — Phantom Berserker's Rage waits for a quiet moment
- Rage takes control of your character for 10 seconds. Daedalus already kept it off ground that was
  about to go off, but it couldn't see an AoE that hadn't been drawn yet — so Rage still locked you
  into mechanics that appeared after it started.
- Rage now also waits while any enemy nearby is casting, and until there's been 10 seconds without a
  dodge. It comes up less often in busy fights, and stops walking you into mechanics you could see coming.
- Deadly Blow no longer sits idle waiting for a Rage that's being held — it fires on its own instead.
- The Duty tab says why Rage is being held.

### Fix — Black Mage's Ley Lines is placed on the ground, and Retrace brings it back
- **Ley Lines is placed at your feet now.** It's a circle drawn on the ground, but Daedalus was
  pressing it the way it presses a self-buff, without telling the game where to put it.
- **New: Retrace** (Lv96, on by default). Ley Lines keeps burning where it was drawn, so any dodge
  leaves you outside your own circle with the haste still ticking away. Retrace re-places the circle
  at your feet — it doesn't reset the duration, so it only costs its own 40s cooldown. It fires when
  the circle is up, you're out of it, at least 5s are left, and you're not about to be moved again.
- Ley Lines' duration was recorded as 30s; it's 20s. Retrace's cooldown was recorded as 3s; it's 40s.
  Both were being planned around the wrong numbers.
- The Debug tab now shows whether you're actually standing in the circle, separately from whether
  one exists.

## v0.1.73 — 2026-09-14

### Fix — Phantom Chemist's Occult Potion and Occult Ether
- **"Occult Potion on self only" and "Occult Ether on self only" now do something.** Both toggles
  were shown in Settings but ignored — the potion and the ether always went to you. Turned off, the
  potion goes to whichever party member (you included) is lowest on HP below the threshold, and the
  ether to whoever is lowest on MP, both within 30y.
- **New: Occult Potions kept for HP** (default 1). Ether and Occult Potion use the same item, so an MP
  top-up could spend the last potion an HP emergency needed. Ether now leaves that many alone;
  Occult Potion itself can still drink them. Set it to 0 for the old behaviour.
- The Duty tab says when Ether is being held back for the reserve.

### Fix — Phantom Berserker's Rage no longer locks you in an AoE
- Rage takes control of your character for its full 10 seconds, auto-attacking the nearest enemy —
  you can't steer. Daedalus didn't know that, so it could press Rage while you were dodging and
  hold you in a mechanic for ten seconds.
- Rage is now treated like a 10-second cast: it won't fire while you're moving, and only fires when
  the boss module says the ground you're on stays safe for the whole lock.
- The trade-off: in busy fights Rage comes up less often. The Duty tab says why when it's held.

## v0.1.72 — 2026-09-14

### Fix — Phantom Berserker's Deadly Blow now waits for Pent-up Rage
- Rage grants **Pent-up Rage**, and Deadly Blow gains up to **2,000** potency from the damage you
  take while it is active. Deadly Blow used to fire the moment after Rage, before any damage had
  landed — throwing almost all of that bonus away every minute.
- It now soaks the window and fires as Pent-up Rage is about to expire. Off-cycle, when Rage is
  on cooldown, Deadly Blow still fires freely rather than sitting idle.
- If Rage isn't on your duty bar, Deadly Blow no longer waits for it.
- The Duty tab shows why Deadly Blow is being held.

## v0.1.71 — 2026-09-12

### Jobs — Beastmaster capture assist
- Auto-capture no longer spends a Capture on a beast that is already in your Bestiary.

### Privacy — the startup telemetry ping is gone
- Daedalus no longer contacts any telemetry server. The plugin used to send an anonymous ping
  carrying its version to a third-party endpoint on every load, on by default.
- The code, the endpoint, the setting and the Privacy section of Settings have all been removed —
  there is nothing left to switch off, on any install.
- The only outbound requests left are ones you ask for: the update check against this repo,
  GarlandTools lookups for Farm mode, and FFLogs parse *reads*. None of them upload your data.

## v0.1.70 — 2026-09-10

### Jobs — Beastmaster capture assist
- **Auto-capture.** Once a beast is known to be capturable, Capture is applied automatically and
  timed so the kill lands inside its two-minute window — as late as it can safely go, so little of
  the window is wasted. Off by default; Settings ▸ Beastmaster.
- It will not guess. If the time-to-kill estimate is not confident — early in a pull, or damage is
  erratic — it stands down and leaves the timing to you rather than burning the attempt.
- Two sliders: how close to death to apply, and a safety margin against an estimate that runs low.
  The margin is a real guarantee: no slider value can make the debuff expire before the kill.
- **Battlehorn readout.** The three assigned Battlehorns and your Bestiary count now show in the
  debug window, read from the game rather than reported as unknown.

## v0.1.69 — 2026-09-08

### Fix — The Forbidden Folios books will stop asking to be Libra'd
- The four **Pages** in that critical encounter are entities that exist to **cast an action**, not enemies: targetable, flagged attackable, and immune to damage. Libra lands nothing on them
- Both of the table's "is this a real enemy" tests said otherwise, so they sat on the *"still needs Libra"* list on 226–342 sightings each — through three runs of the encounter with Libra cast on them by hand every time
- They're excluded now. A revealed element still overrides the exclusion, so if one ever does carry a weakness the data wins and the list is what's wrong

### New — North Horn caught up with South Horn
- **Crescent Fool** is wind — the weather-gated wanderer that only appears during *Illusory Disturbances*, and the last North Horn field mob with no element
- Eight more unreachable mechanics dropped on tonight's evidence — Alabaster Golem, Long-dead Explorer and Pirate, Ice Pillar, Defective Lamia, Ball of Levin, and the blank halves of Crescent Onion and Crescent Tomato. Each was seen 64 to 2,422 times without ever once being targetable
- The Onion and Tomato keep their identified halves, so both still resolve — only the duplicate blank rows went
- **269 enemies, 223 identified.** North Horn now reads **82.9%**, exactly level with South Horn, and every remaining North Horn blank is a critical-encounter or FATE mechanic rather than something you can go and scan


### Jobs — Beastmaster (Artemis) is live
- Beastmaster now has a rotation. It runs the Smash Axe / Axeblade Bite / Shieldsplitter chain and
  weaves the four instinctual skills alongside it, preferring the affinity that completes an
  intentional combo on the Inner Compass.
- Instinctual skills are treated as off-global: their 5s recast is independent of the GCD, so they
  fire between combo hits instead of replacing them.
- Trick is ordered when a familiar is out. Parting Blow is available but **off by default** — it hits
  hard, but the familiar retreats afterwards, which ends Trick until you summon again.
- **Settings ▸ Beastmaster** is a real page now, with the job icon and colour, instead of a greyed-out
  "Beastmaster (7.56)" placeholder. It has toggles for instinctual skills, combo preference, Trick and
  Parting Blow — and no Role Actions group, because the job genuinely has none.
- Fixed: the job icon lookup stopped at Pictomancer, so **Beastmaster showed no icon anywhere** in the
  UI — sidebar, control window and main window all drew a bare label.
- Beastmaster and Blue Mage no longer auto-move for positionals or max-melee range keeping.
## v0.1.68 — 2026-09-06

### New — The fight gets a say in what you attack
- When **Minerva** is your mechanics engine, Daedalus now reads the two target lists a boss module publishes: enemies the fight says **never to attack**, and enemies to attack **first**
- **Never-attack** covers what no status flag can tell you: a boss that's invulnerable for *this phase only* (Alexander's Perfect Defense), a decoy, or the far half of a two-floor boss you can't actually reach — Shinryu Paradox seen from the lower floor. Those are now refused everywhere targeting resolves: current, focus, sticky and cached alike
- **Attack-first** puts the module's own kill order ahead of every automatic strategy. Alexander's adds during Perfect Defense were being found eventually — after forty seconds of swinging at an invincible boss
- **Your own pick still wins.** An explicit current-target or focus-target strategy is left alone; only the never-attack list applies there, because a target the fight has ruled out isn't a preference
- Nothing changes under BossMod Reborn, which publishes neither list

### New — Three more mechanics dropped from the weakness table
- **Accursed Orb** (Eye to Eye), **Biting Wind** (Gale-force Encounter) and **Poison Cloud** (Allure of the Occult) were each seen 72 to 187 times last night without ever once being targetable. That's the table's own evidence that Occult Libra can never reach them, so they stop occupying the "still unknown" list
- **281 enemies, 222 identified.** North Horn reads **75.7%** and South Horn 82.9% — the North figure rose because what was removed was never fillable, not because anything new was learned

## v0.1.67 — 2026-09-05

### Fix — Gap closers no longer dash you back into the AoE
- Onslaught, Intervene, Spinning Edge approaches and the rest are **held while the boss engine is steering a dodge**. A gap closer is a dash toward the target, which during a dodge is the one direction that was just ruled out
- It asks whichever engine you have selected, so **BossMod and Minerva both answer it**

### Fix — Occult Jump won't root you where you can't afford it
- Occult Jump has no cast bar but puts you **two seconds in the air**, unable to move. It was being treated as an instant, so it fired mid-dodge — a Minerva replay showed **three vulnerability stacks in a row**, each one the dodge starting the moment the jump left the ground
- Rooting actions now follow the same rule as hard casts: never while you're being walked somewhere, and never on ground the engine says won't stay safe for the whole lock
- The Duty tab names it — *"would root you for 2.0s on unsafe ground"* — rather than the action just not firing

## v0.1.66 — 2026-09-05

### New — Casters check the ground before starting a hard cast
- Every cast-time GCD — Fire IV, Glare, Broil, Verthunder, Dosis, Malefic — now asks the mechanics engine **"is this spot safe for the next three seconds?"** before committing. Until now it only checked whether you were moving and what the fight timeline predicted, and nothing at all about the ground you were standing on
- That's the same question the **raise** has always asked, now asked for ordinary casts too
- It routes through your **Boss handling** setting: BossMod answers from its forbidden zones, **Minerva** from `MaxCastTime` — which is literally *"how long may I stand here casting"*, the exact question rather than an approximation of it
- The Duty tab says **"this spot is not safe for the cast"** while it's holding, so a quiet caster reads as a decision rather than a stall
- **Nothing changes without an engine.** No BossMod and no Minerva means no opinion, and the cast goes out — a rotation that stops casting because a plugin is missing is worse than one that eats an avoidable puddle

### New — Lost on the Wind answered, and Crescent Bomb identified in the north
- **Crescent Bomb** is now recorded **ice-weak in North Horn** as well as South, scanned during *Quarried Away*
- Running **Lost on the Wind** settled its two unknowns the other way: **Abductor's Plume** and **Biting Wind** were seen 62 and 446 times without ever once being targetable, which is the table's own evidence that Occult Libra can never reach them. Both are dropped rather than left sitting on the chase list forever — and a single sighting that finds either targetable puts it straight back
- **284 enemies, 222 identified (78.2%).** North Horn is up to **74.2%**, South Horn steady at 82.9%

## v0.1.65 — 2026-09-04

### New — Two ways to bring the zone HUD back
- Closing the Occult Crescent window used to be one-way: it only opens itself **when you enter the zone**, so once shut there was nothing to press until you zoned again
- **`/dae occult`** toggles it whenever you like, and an **Occult** link now sits in the main window's footer beside Changelog, Debug and Missing
- That link only appears **while you're in the Crescent**. Everywhere else the HUD has nothing to show but "Not in Occult Crescent", so a permanent link would mostly lead to an empty window
- It works outside the Crescent too — the window just says it isn't there yet, which beats a command that silently does nothing
- The same caveat still applies to the **"Show the zone HUD"** setting: it's read on entering the zone, so ticking it while already standing in the Crescent takes effect on your next zone change. The command is the immediate way

### New — Minerva gets told where to stand, and when to stop moving you
- With **Minerva** selected as the mechanics engine, it now knows **which side your next positional wants** before the GCD lands. Without that, every dodge finished on whichever flank or rear you already stood on — **13 of 33 positionals missed** in one dodge-heavy fight, none of them under BossMod
- It's told the side the rotation *expects*, not the one it's already committed to. A Samurai's required side isn't known until after Jinpu or Shifu, and says nothing at all during Meikyo Shisui — which is how BossMod ended up parked at one arc and never alternating
- **Daedalus stops moving you itself** when Minerva is driving. Two things steering one character is the half-step-and-stall that got the arc hop benched in the first place
- **Gazes**: Minerva knows which casts are look-aways for the fight it's running — See No Evil and Sinister Sight among them, which the built-in list never had. Without it, a character Minerva had just turned away was spun back into the beam by the next action's auto-face
- **Hard casts**: raises and phantom casts now ask Minerva to stop walking you, rather than being walked out of a cast that never starts. It's narrower than the BossMod equivalent on purpose — only uptime movement yields, and the dodge still runs if the ground is about to kill you. A raiser who dies mid-cast has raised nobody

### New — Two more North Horn enemies identified
- **Crescent Geshunpest** (wind) and **Crescent Rothound** (fire), both scanned in this session. North Horn is now at **72.6%** identified, South Horn steady at 82.9%

## v0.1.64 — 2026-09-03

### New — Four Phantom Blue Mages stop firing Missile at the same mob
- Occult Missile is a **35% coin flip for 75% of the target's current HP** on a 30 second recast. A fleet shares one target and one frame, so all four toons were firing it at the same enemy at the same moment — and three of those recasts bought nothing
- Each toon now says on the party link when it spends one, and the others hold off that **specific enemy and that specific action** for a moment. Someone else's Missile is no reason to stop casting Aqua Breath at the same mob, or a Missile at the one next to it
- The hold is **short on purpose**. Missile misses about two thirds of the time, so handing one toon the enemy would waste the mechanic. It only breaks up the volley — once it lapses the ordinary health gate tells the two outcomes apart: a hit leaves the target at a quarter health and out of scope, a miss leaves it fair game for the next toon
- Works across the LAN as well as between clients on one machine, like the rest of the coordination. On a solo toon, or with party coordination off, nothing changes
- The Duty tab says **"another toon just fired one at this enemy"** while a hold is on, so a quiet Missile reads as coordination rather than as a broken button

### Fix — "Why isn't Hell Wind firing?" now has an answer
- One toggle controls **all four** Necromancer Doom actions — Deep Freeze, Hell Wind, Chaos Drive and Doomsday — and it was called *"Use Deep Freeze"*, so nothing pointed a Necromancer at the setting that was holding Hell Wind. It's now **"Use the Doom nukes"**, and the tooltip names every action it covers
- With it off, the whole family was held **silently**. The Duty tab now says so, and names all four, instead of reading as "idle — nothing eligible"
- The tab also reports **which nuke is leading and why**: either *"this enemy is recorded weak to Wind"* or *"no elemental weakness recorded for this enemy yet"*. That second one is the case that looks like a bug and isn't — the three share one 40 second recast, so whichever fires first spends it, and with nothing recorded Deep Freeze leads by default however wind-weak the enemy actually is
- The weakness table only knows what something has **revealed** — Occult Libra, from the phantom layer on Red Mage. Seeing "weak to wind" on your screen doesn't put it in the table; scanning the enemy does
- The healer refusal said *"Deep Freeze held"* whichever of the three you were waiting on. It names the family now

### New — North Horn went from a third identified to seven in ten
- The shipped weakness table now carries **288 enemies with 219 identified**, up from 158. **North Horn: 32.3% → 70.4%**; South Horn holds at 82.9%
- Enemies with no element at all fell from **45% to 24%**, and the worst bucket flipped: trash and field mobs are now the *best* covered at 6% unknown, while critical-encounter enemies are the gap at 25%
- 61 newly identified, every one of them North Horn — Crescent Medusa (fire and wind), Crescent Gazellehawk and Crescent Wamoura (ice and wind), Crescent Belladonna (fire and ice), and 57 more

### Fix — A known enemy could still read as unknown
- The game gives one creature **several NameIds** — Crescent Void Viper is 13896 *and* 13907, Animated Doll 13893 *and* 13894 — and a creature living in both Horns gets a row per zone. Learning it under one id taught the rotation nothing about the other
- There was already a rule for this, and it had **never once run**: it needed the enemy's name and every caller passed only an id, so it returned "unknown" silently. It works now, and a second rule was added for the same NameId across both Horns
- Four enemies were sitting on exactly this — Animated Doll, Crescent Onion, Crescent Tomato and Crescent Void Viper each had a known element under one id and a blank twin — plus Crescent Bomb, known ice in South Horn and blank in North
- **This is what makes the elemental nukes pick correctly.** The Necromancer trio and the Red Mage, Summoner, Black Mage and Ninja pickers all read this table; an enemy reading unknown falls back to a default element, which on the Necromancer means Deep Freeze spends the shared recast that Hell Wind wanted

### New — One button for the whole buff set, at Freelancer Lv15
- **Inquiring Mind** is now wired. At a Knowledge Crystal it grants **Enduring Fortitude, Fleetfooted, Romeo's Ballad and Quicker Step** — the entire set — to you and everyone nearby, from a single cast
- "Apply phantom buffs" uses it automatically when you qualify: **one job switch, one cast**, instead of touring four jobs with a switch and a cast each. The button says which it's about to do
- Each buff still needs its own job at its own level — Knight 2, Monk 3, Bard 2, Dancer 2 — and those are exactly the levels the cycle already tracked, so the readout is unchanged. A job that's too low is named as before, and doesn't turn the one cast back into a tour
- **Away from a crystal it still tours the jobs.** Inquiring Mind does nothing at all without one, unlike the four individual buffs, which land on the caster anywhere — so the shortcut is only taken where it actually works
- Freelancer is the odd job out: it levels by mastery count rather than phantom EXP, so its unlocks run 5 / 10 / 15 / 20 while every other job stops at 5. Inquiring Mind is the third

### New — The weakness table keeps filling in
- **286 enemies, 219 identified (76.6%).** South Horn is at 82.9%, North Horn at **71.3%**
- Two Shoreline Showdown orbs — Fulmipotent and Glacipotent — were dropped. Both have now been seen well over thirty times without ever once being targetable, which is the table's own evidence that Occult Libra can never reach them. Nothing is lost by that: a single sighting that finds one targetable puts it straight back

## v0.1.63 — 2026-08-30

### New — The pot hunt map shows which way you're facing
- The white dot at the centre now has a **direction arrow**, so a reading of *"to the northeast"* can be walked straight off the map instead of translated in your head first
- It uses the same heading maths as the scan cones, so the arrow and the wedges can never end up disagreeing about which way north is

### New — Party roles are worked out for you, not ticked by hand
- Daedalus now publishes each toon's **standard party slot** — MT, OT, H1, H2, M1, M2, R1, R2 — on the LAN roster, alongside its own role and slot labels
- This is what makes **role-based mechanics resolve**: tower soaks and tether pairs need to know who is H2 or M1, and with nothing assigned every member reads as unassigned and the mechanic is skipped. Daedalus already knows every toon's job because it runs their rotation, and knows it across machines, so it can fill this in without anyone ticking eight boxes on eight clients
- The ordering matches **BossMod's own** rules rather than inventing new ones — Warrior takes main tank over Paladin, White Mage takes H1 over Sage, Machinist takes R1 over Black Mage, and a third ranged is moved into a melee slot exactly as BossMod would
- Every box works out the same answer from the same roster, so nothing is negotiated over the network and two toons can't be sent to the same tower

### New — Choose which plugin handles boss mechanics
- **Settings → General → Boss handling** now has a dropdown: **BossMod Reborn** or **Minerva**. It defaults to BossMod, so nothing changes unless you pick otherwise
- It switches the actual plumbing, not a label. With Minerva selected Daedalus stops calling BossMod **entirely** — including the movement preset it otherwise creates and manages inside BossMod
- **Only one can drive.** Two mechanics engines steering the same character undo each other frame by frame: one walks out of a zone, the other walks back in, and you stand still in the middle of it
- With Minerva, hard casts and raises are gated on its *"can I stand here and cast for N seconds"* answer rather than on a pathfinder's leeway — the question the rotation was really asking all along
- Picking an engine you don't have installed **doesn't quietly fall back** to the other one. It reports unavailable and the rotation carries on unguarded, because a setting that lies about who's driving sends you debugging the wrong plugin

### New — Mercury FATE farming hands its kills to Daedalus
- Daedalus now watches **Mercury**'s `Mercury.IsBusy` gate, the same way it does Theseus and Odysseus: while a Mercury FATE run is driving the character, the rotation stays on and the control window names the source **Mercury** instead of a generic "Quest"
- Mercury owns picking the FATE, the teleport and the pathing, and holds the FATE-tagged target; Daedalus does the fighting, including anything that jumps you on the way between FATEs

### Fix — Phantom Monk never pressed Occult Counter
- Occult Counter was in the action list but wired to **no band at all**, so a Phantom Monk only ever had Phantom Kick. It now fires, and it goes **ahead of the Kick**: the counter window is one parry wide, while the Kick is a 30 second cooldown that loses nothing by waiting a moment
- It's only offered when the game says the window is actually open — *"can only be executed immediately after parrying an attack"* is a real gate, and pushing the button outside it just wastes the slot on a refusal
- Worth knowing: **Counterstance** is what makes this happen at all. It doubles your parry rate for 60 seconds, and without it parries are rare enough that the counter almost never comes up. The Duty tab now says *"waiting on a parry"* rather than sitting silent, so it's clear which of the two is missing

### Fix — Phantom Kick no longer leaps into pits
- Phantom Kick is a **leap**, and nothing was checking where it landed. Kicking a boss that stands over a hole took the toon in with it
- Before it fires, the navmesh is asked whether there is floor under the target — no floor, or floor a long way below your feet, and the Kick is held. A step down is not a pit, so uneven arena ground still gets kicked over
- The flight path is checked against **BossMod's own dash safety** as well, so it won't leap through a telegraph that hasn't gone off yet. That goes through whichever engine you picked under **Boss handling**
- Without vnavmesh installed the floor question has no answer, and the Kick is allowed rather than blocked — losing the Monk's damage button to a missing plugin would be the worse outcome

### New — 69 more coffer spots, both zones
- The shipped coffer map grew **166 → 235**, merged from two toons' ledgers. **North Horn** gained the most and now carries **148** spots; South Horn is up to **87**
- **189** of the 235 have been opened at least once, up from 121, so the tier read on the map is standing on far more evidence than it was
- Tiers across the map now sit at 148 bronze, 49 silver and 23 gold, with 15 spots still unopened and unknown

### New — The weakness table grew by a third, merged from four toons
- The shipped table went **254 → 287 enemies**, with **158** of them carrying an identified element (up from 148)
- It's merged from every box rather than one: a row seen as untargetable on one toon and targetable on another now reads **targetable**, which is the truth — plenty of real bosses spend part of a fight untouchable, and eleven rows that a single ledger would have thrown out as scenery were saved by another toon having actually hit them
- **South Horn is nearly done at 82.9% identified.** North Horn sits at **32.3%**, and that gap is the whole story: 45% of the table still has no element at all, worst among critical-encounter enemies at 50%
- Nine newly identified, all North Horn, most of them Forked Tower: Blue Head and Crescent Moss Fungus (fire), Necrophobia, Summoned Bomb and Tower Mantis (ice), Sword Dancer and Tower Barmuu (lightning), Light Aether (wind), and Index (fire and wind both)
- Nothing here is guessed. Elements only appear when the game reveals one, which in practice means somebody Libra'd it — so coverage moves when you scan, not when you play

## v0.1.62 — 2026-08-17

### New — 19 more coffer spots, and the first Forked Tower enemies
- The shipped coffer map grew **147 → 166**, all of it North Horn (**109** spots there now, up from 90). 121 have been opened at least once
- The weakness table has its **first Forked Tower entries** — Blue Head, Green Head, Crescent Kargas and Crescent Sand Serpent, with Green Head's element already identified
- **North Horn is moving**: 31.1% identified overall, up from 27.7%, and its FATE bosses are now **13 of 13** like South Horn's. The one critical encounter still never seen anywhere is *Many Mouths to Feed*
- 13 more untargetable mechanics were dropped as their targetability got confirmed, so the table keeps shedding things Libra could never reach

### New — Forked Tower enemies are tracked, and filed as a raid
- The Forked Tower runs **inside the Horn zones**, not on a map of its own, so the weakness table has always been able to record it — nothing was blocking it except nobody scanning in there
- Its enemies were being filed as **critical encounters**, which they aren't. They now get their own section, so 48-player raid bosses stop padding the critical encounter counts
- The Duty tab says so when a zone has nothing from the tower yet, rather than leaving an empty space that reads like it can't be tracked

### Fix — The caster limit break said it fired without spending the bar
- Skyshard, Starstorm and Meteor are **placed on the ground**, not aimed at an enemy. They were being cast the same way as the melee one, which the game accepts and then quietly ignores — so the plugin announced a successful limit break while nothing happened and the bar stayed full
- Limit breaks are now cast with a **position as well as a target**, which suits both kinds. The melee one kept working throughout precisely because it *is* aimed at an enemy, which is what hid this
- **It no longer claims success just because the game accepted the request.** It now waits for the limit break bar to actually drop before reporting anything, and if the bar never moves it says exactly that instead of congratulating itself


## v0.1.61 — 2026-08-16

### Fix — The limit break actually fires now
- It resolved the right action all along — Braver at bar 1, correctly picked for the job and tier — and then **didn't name a target when casting it**, so the game refused with *"cannot execute at this time"* every single press
- It now names one explicitly, trying your current target first and yourself second. The five limit breaks disagree about what they aim at — melee, ranged and caster are aimed at an enemy, tank and healer at yourself — so rather than hard-code that, it asks the game which one it accepts
- **The toon that acts now reports failures, not just successes.** Before, a box that heard the call and couldn't cast said nothing, so the window showed *"nobody answered"* — which reads exactly the same as the call never arriving. Those are opposite problems and it was showing the wrong one
- Every refusal now carries the game's own numbers — status, action, bar level, how many targets were tried — instead of a bare *"not available"*

### New — 14 more treasure coffer spawn points
- The shipped map grew **133 → 147**, almost all in North Horn (now 90 spots there, up from 76). 106 have been opened at least once

### New — The pot hunt measures its own distance bands now
- Every completed hunt already recorded how far the coffer turned out to be from each reading. **Only the angle was ever used** — the distances sat in the file unread, which is why the plain band stayed wrong at 30 yalms until it was spotted by eye
- Those measurements now feed the hunt directly. If a coffer is ever found **past** a band's edge, that band widens to fit it, and the cones, the overlap region and the suggested spot all move together
- **It widens and never narrows**, and it doesn't wait for a pile of samples. A find beyond the edge is proof the band reaches further — one is enough. A find close in proves nothing about where the edge is, so it's ignored
- The Duty tab shows what's been measured per band: how many finds, the furthest one, and whether it has pushed past the shipped guess

### Fix — Pot hunt: "you sense something to the…" now reaches 60 yalms
- The plain reading, the one with no *"far"* in it, was assumed to mean **within 30 yalms**. Coffers kept turning up past that, and when a reading excludes where the treasure actually is, the overlap of all your scans lands somewhere it can't be — which is why the surviving area sometimes sat outside every cone
- Widened to **60 yalms**. A band that's too generous only costs you a bigger search area; one that's too tight makes two perfectly honest readings contradict each other and leaves you with nothing
- Only the plain band moved. *Far* and *far, far* are untouched, because there's no evidence to move them and guessing a second band to tidy up the first is how the 30 got there

## v0.1.60 — 2026-08-15

### New — Treasure coffer spawn points now ship with the plugin
- **133 known spawn points** — 57 in South Horn, 76 in North Horn — so a fresh character starts with the map already filled in instead of an empty one. 97 of them have actually been opened
- The export button has always said *"collect in Debug, commit the file, Release loads it"*. **The loading half was never built**, so every seed exported until now went nowhere. It does now
- Spots you've already found are left completely alone — your own sightings always win, and the shipped list only ever fills in gaps

### Fix — Occult Slowga no longer spams itself at critical-encounter bosses
- Slowga waits for the Slow to wear off before recasting. **Critical-encounter enemies can't be slowed at all**, so the wait never started and it re-cast a zero-damage 2.5 second spell *every GCD* for the whole fight
- It now skips them, and the Duty tab says so rather than going quiet

### Fix — Occult Missile is no longer wasted on encounter bosses
- Missile's tooltip promises 75% of a target's current HP "with some exceptions" and never says what the exceptions are. They're **critical-encounter and FATE enemies**, which shrug it off entirely
- Daedalus now reads which encounter an enemy belongs to **directly from the enemy** and skips Missile there, spending the GCD on Aqua Breath or Aero instead

### New — Phantom Blue Mage settings now tell you where each spell is learned
- Blue Mage is the one phantom job that doesn't level up by earning experience — **you learn each spell by watching an enemy cast it and then killing it** — and nothing in the game tells you which enemy teaches what
- Occult settings under Blue Mage now lists all seven spells with the **enemy, the level needed, and the location or critical encounter** to find it. Spells already on your duty bar are marked, and ones above your level are dimmed
- **All seven are learned in North Horn.** South Horn teaches this job nothing
- Labelled as reference data, because that's what it is — the game files carry no link between these spells and their teachers, so this is transcribed from the community wiki rather than something Daedalus watched happen. Your elemental weakness table stays observation-only, untouched

### Fix — Pot hunt map: the scan cones pointed the wrong way
- Every cone was drawn **mirrored north-to-south**. Readings of *"to the northeast"* drew a wedge pointing south-east, and *"to the north"* pointed straight south
- The compass maths was right the whole time — so was the gold overlap region, which is worked out separately. Only the drawing was wrong, which meant the cones and the region they're supposed to bound **disagreed with each other**, and the cones were the half you look at
- The drawing now uses the same shared maths as everything else instead of its own copy, so the arrow and the answer can't drift apart again

### Fix — Phantom unlock levels now come from the game's own table
- Every phantom job's unlock levels had been transcribed by hand from tooltips. They're now checked against **the game's own data**, and four were wrong
- **Necromancer had its whole nuke trio at level 2.** They're actually Deep Freeze 2, **Hell Wind 3, Chaos Drive 4, Doomsday 5** — so a low-level Necromancer that picked the wrong element fired *nothing at all*
- **Oracle's Invulnerability is level 5, not 6** — a level 5 Oracle simply never got it
- Ninja's Image and Cannoneer's Silver Cannon really are level 6 with a trait at 5. That shape looks exactly like the Red Mage mistake and was suspected of being one; the game says it's correct, so they're untouched

### Fix — Necromancer and Summoner now offer all three nukes, not just one
- Both picked a single nuke by elemental weakness, so one refusal meant **no damage at all** — the same fault Red Mage had. They now offer the whole trio, best match first
- It bit hardest on **Summoner**: its only wind nuke, Thunderstorm, is level 4, so a level 3 Summoner facing a wind-weak enemy chose an action it didn't own and cast nothing. The trio shares one cooldown, so the extra offers cost nothing

### New — Untargetable mechanics are trimmed from the weakness table
- Encounters are full of things that read as enemies but can never be clicked — Beacons, Spheres, Pages, Plumes. **Occult Libra can never reach them**, so they can never carry an element and only made coverage look worse than it was
- Anything seen many times and **never once targetable** is now dropped, and dropped when the table loads so your own file cleans itself up
- **Only where the evidence is real.** Targetability has only been recorded since v0.1.58, so a row last seen before that reads "never targetable" simply because nothing wrote it down. Those are left alone — 129 rows would have qualified on sightings alone, and deleting them would have thrown away genuine enemies
- Nothing learned is lost: a row with a known element is never trimmed, and if one of these turns out to be a real add, the first targetable sighting brings it back for good
- South Horn now reads **89.9% identified** instead of 80.5% — the same data, minus the things that were never scannable

### Fix — An action the game refuses is no longer retried sixty times a second
- When the game refused an action outright, Daedalus tried again on the very next frame, and kept doing it. Every other failure path already waited a tenth of a second first; this one was missed
- Caught in a log where **Tomahawk was refused five times in 68 milliseconds** while the Warrior stood outside its range. Retrying at 60 frames a second cannot fix being too far away — it just buries the one useful line in the log under identical copies
- It also gives the automatic re-face a few frames to actually take effect before the next attempt, which is the case the retry was meant to help in the first place

### Fix — "Raise: None needed" no longer floods the log
- One session recorded that line **5,314 times**. Two different parts of the rotation write a resting raise state every frame — one says *"No target"*, the other says *"None needed"* — and the de-duplication stored each one before deciding to skip it, so every frame looked like a change and logged again
- Resting states are now recognised before that happens. A real raise still logs the moment it's needed, including a second time later in the fight

### Integration — Odysseus can ask Daedalus to fight
- Odysseus (the MSQ questing companion) publishes an `Odysseus.IsBusy` gate, and Daedalus now runs the rotation while it reads true — the same handshake Theseus uses for dungeons, applied to quest combat in the overworld

## v0.1.59 — 2026-08-11

### New — Bigger shipped weakness table: 273 enemies, South Horn nearly done
- The table everyone ships with grew **266 → 273 enemies**, and South Horn is now **80.5% identified** overall — its **trash is 96.7%** done, up from almost nothing a fortnight ago. **Nammu**, the FATE boss that was the last South Horn gap, is in
- North Horn is where the work is left: **26.4%**, and its critical encounters are only **22.2%**
- Remember elements only appear when something reveals them, and **Occult Libra fires from the phantom layer on Red Mage**. Coverage doesn't improve by playing — it improves by Libra-ing things, trash included

### Fix — Phantom Knight now heals itself, and Pledge finally does something
- **Occult Heal was never used.** It was in the action list and could be slotted, but nothing in the rotation ever pressed it, so a Phantom Knight simply never healed — the Duty tab just read *"idle — nothing eligible"*
- It now fires below **85% HP by default**, which is deliberately generous: it's an instant ability on a 5-second recast, so it costs you a weave slot rather than an attack. Threshold slider in Occult settings
- **Pledge was the same story, but worse** — it had a settings toggle that did nothing whichever way you set it. It's a real invulnerability (impervious to most attacks for 10s, two-minute recast), so it now fires **below 30%** and goes *before* the heal, because an invuln that lands after the heal already failed to save you is worthless
- That toggle used to promise it would cover your most-attacked ally. It never could — the phantom layer can see the party's overall health but not who's in it — so it's now honestly labelled as the self switch, on by default
- **Pray stays opt-in** and that's intentional — it's a weaponskill, so it costs a full GCD. Occult Heal is the cheap one and needs no toggle

### New — Call a limit break for the whole fleet from the coordination window
- Five buttons — **Tank, Healer, Melee, Ranged, Caster** — each broadcast a call to every box on the LAN. Only the toon whose job matches fires; everyone else ignores it
- It reads your **limit break bar** and casts the exact action for your job at the tier you've actually charged, so there's no list of Braver/Bladedance/Final Heaven to fall out of date and the tier can't be wrong
- **Retried for a few seconds** rather than fired once, because the call arrives on whatever frame it arrives on — mid-cast, mid-animation, or with the bar a hair short. One press shouldn't be wasted on bad timing
- Scoped to your **party**, so a second group on the same network can't spend your bar
- A role nobody in the roster can answer shows **disabled with the reason**, and the window reports what happened to the last call — a limit break that quietly doesn't go off looks exactly like one nobody called
- **The toon that fires reports back**, so the window says *"Melee LB fired by Romeo Delta"* even when the toon you're sitting on was never the one meant to act. If nothing answers within a few seconds it says that too, and a refusal is named — *"bar not charged"*, *"no limit break in this content"*, or the game's own status code — instead of going quiet

### New — Phantom Red Mage uses Dualcast instead of throwing it away
- Casting any phantom spell with a cast time grants **Dualcast**, which makes your next spell instant. Nothing spent it, and the trait's own rule is that **any weaponskill cancels it** — so on a melee or tank main job the very next GCD of your normal rotation destroyed it about two seconds later. Every single time
- Dualcast is now spent the moment it appears. It also **bypasses the movement pause entirely** — the spell is instant, so there is nothing to stand still for — and it ignores *"save damage for burst"*, because a 15-second buff your own rotation is about to cancel cannot wait for a burst window
- **Optional: lead the nuke with Occult Cure II.** Casting the heal earns Dualcast, so the weakness-matched nuke lands instantly on the next GCD — no pausing to cast, nothing can interrupt it, and you get a 40,000-potency heal on the way. It only does this when the target's element is **already known** (no bonus to protect otherwise) and needs the **level 6** Dualcast trait. Toggle in Occult settings
- **If it primes early in a fight and then stops, the Duty tab now says why.** Almost always it's the MP floor — Cure II is 1,500 a go, so the bar drains under the limit and it goes back to hard-casting. That floor is **now a slider** (default 5,000) instead of a fixed number: drop it to keep priming longer, raise it to hold more back for raises. The other persistent reason it names is a target whose element you've never scanned
- The Duty tab now shows **"Dualcast UP"** while it's active. The status the trait grants had to be identified by position — nothing in the game files links a trait to a status — so this line is how you confirm it's really being seen
- Also corrected: the Dualcast trait is **level 6**, not 5. Same transcription slip as Occult Thunder II, in the opposite direction

### New — Phantom Time Mage keeps Slow on the pull
- A level 1 Time Mage did **literally nothing**. Occult Comet needs level 2, and it was the only action wired, so the Duty tab just read *"holding — Occult Comet needs phantom Lv.2 (you are 1)"* and that was the whole job
- **Occult Slowga is now used.** It deals no damage — it hangs **Slow +80% for 30 seconds** on your target and everything within 5 yalms of it, which takes a real bite out of a pack's attacks and casts
- It costs a GCD, but only **one per pack per half-minute**: it stops the moment the Slow is actually on the target and picks up again when it falls off. It also ignores *"save damage for burst"*, because there's no damage in it to save
- Toggle in Occult settings under Time Mage

### New — The Duty tab tells you which critical encounters you've never seen
- The weakness table only knows what it has met, so a zone you've half-run just shows a shorter list and looks finished. There's now a **"Never seen"** line per zone naming the exact critical encounters still missing, or a green all-clear when you've cleared the set
- The roster comes from the **game's own data** rather than a wiki, so it can't drift: 15 per zone
- As of this build that's **South Horn 12 of 15** (missing From Times Bygone, Shark Attack, Cursed Concern) and **North Horn 14 of 15** (missing Many Mouths to Feed)

### Fix — Phantom Red Mage now actually casts Occult Thunder II
- Daedalus had Thunder II listed as unlocking at phantom level **6**. It unlocks at **5** — which was provable from a level 5 Red Mage having it slotted on the duty bar. So on any Lightning-weak target the rotation correctly chose Thunder, then silently discarded it for being "not learned yet", and cast **nothing at all**. Thirteen minutes of it, with the Duty tab reporting only *"idle — nothing eligible"*
- **All three nukes are now offered, best match first.** They share a cooldown, so this costs nothing and means one refusal can never again mean zero damage — if the ideal element can't be used, the next best fires
- **Being below an action's level is now stated out loud** — *"needs phantom Lv.6 (you are 5)"* — instead of the action just vanishing. That silence is the only reason this took so long to find, and a few other jobs list a level-6 fifth action that may be the same slip; they'll now say so rather than sit there quiet

### New — Phantom hard casts get a moment to land
- Phantom actions with a cast time were skipped whenever you were moving, and you count as moving the **entire** time BossMod or vNavmesh is steering — so on a melee job in a critical encounter, an all-hard-cast kit like Phantom Red Mage could go **minutes without casting anything**
- Movement now pauses briefly so the cast lands, exactly as it already did for a hardcast raise. Worth it because phantom damage scales with item level rather than job potency — measured at 75,000–120,000 a cast against 57,000 from your own skills
- **It only pauses when BossMod says the spot is safe for the whole stand, and lets go the instant the ground turns dangerous.** A mechanic always beats a nuke. Toggle in Occult settings if you'd rather never stop moving
- **It now waits for the GCD before stopping, and stays stopped through it.** The pause was originally sized to the cast alone — 2.1 seconds — while the thing it had to outlast was a full 2.5 second GCD. So it would stand still, lose the window to your normal rotation, time out, walk off, and start over: never moving *and* never casting. In the field that showed up as Occult Slowga firing exactly once in a two-mob pull, on the frame the last mob died
- One limitation worth knowing: the pause only stops **BossMod's** steering. If something else is moving you — your own keys, or a navigation path from another plugin — a hard cast still can't land while it's moving you

### Fix — Warrior's Inner Release no longer switches your phantom job off
- Inner Release was being treated as a hard lockout, so for the **15 seconds of every minute** it's up, your entire phantom job stopped — every action, not just damage. On a Warrior running Phantom Red Mage the Duty tab just read *"held — lockout status 1177"* and nothing ever fired
- Worst part: that included **Occult Libra**, which is an instant off-GCD ability costing you nothing at all. Libra is the only thing that reveals elemental weaknesses, so this was quietly starving the weakness table on the exact job that collects it — and it's why Occult Thunder wasn't going out on Lightning-weak targets
- Buffs like Inner Release now only hold phantom **GCDs**, which is the point — your free Fell Cleaves are worth more than a phantom nuke. Off-GCD abilities fire straight through. Genuine hotbar takeovers (Reawakened, Overheated, Eukrasia, mudras, Ten Chi Jin) still stop everything, as they must

### Fix — Ninja no longer opens a fresh pull with the last pull's ninjutsu
- Daedalus picks which ninjutsu to cast *before* pressing the first mudra. If the pack died in that instant, the decision was left standing — and re-pulling within seven seconds resumed it. On a chain pull that meant **Katon fired at a single mob** because the previous pack was three, or a Kassatsu ninjutsu aimed with Kassatsu already gone, which cost about three quarters of a second of dead GCD while it untangled itself
- The plan is now dropped the moment combat ends. Where nothing had actually been pressed there's also no recovery delay, so the next pull opens immediately instead of waiting out a lockout that was never needed

### Fix — Slightly wider protection for mudra timing
- The window that stops a combo attack from stealing the GCD a mudra needs was 25 milliseconds too narrow. In that sliver an attack could slip through and break the ninjutsu into Rabbit Medium

## v0.1.58 — 2026-08-10

### New — Critical encounters have bosses, FATEs have elites, and the table now says so
- The weakness table called every big enemy an "elite" regardless of where it came from. It now uses the zone's own two words: a critical encounter's named target is a **CE BOSS**, a FATE's is a **FATE ELITE**, and a big enemy with neither stamp is a **notorious** field spawn

### New — Untargetable encounter mechanics are identified and kept out of the count
- Critical encounters are full of things that read as enemies but can't be clicked — the Pages in Forbidden Folios, the Spheres in Tiny Terror, Beacons, Plumes. They can never be hit, so **Occult Libra can never reveal a weakness on them**, yet they were counted as unscanned and made coverage look far worse than it was
- Daedalus now records whether it has ever seen each enemy in a **targetable** state and marks the ones that never are. It's judged on evidence rather than a hand-written list, because several things that *look* like mechanics are real adds you kill — and because bosses genuinely go untargetable between phases (Company of Stone's Megaloknight can't be hit until eight knights fall), a single targetable sighting is enough to count as a real enemy forever
- **Existing entries start as unknown and sort themselves out** as you run each encounter once more — nothing is deleted on a guess

### Fix — The weakness table no longer lists things that aren't enemies
- The **Striking Dummy** was sitting in the table at 4.7 million HP, in with South Horn's trash mobs that all run about 700 thousand. That's not just clutter: every "is this a boss?" call is measured against the zone's own median enemy, so a fake 4.7M entry skewed the line everything else is judged by
- Also gone: the **treasure bunny**, **traps**, a nameless row, and one entry whose HP never read properly. **275 → 267 enemies**, and the eight that left were all things you can't get a weakness from anyway
- These are filtered **when the table loads**, not just removed from the shipped copy, so your own recorded table cleans itself up on next launch and they can't come back
- With those gone, **South Horn's trash is effectively complete — 36 of 37 now have a known element**. North Horn is where the gap moved: 21 of its 23 trash mobs still have none

### New — Sage spends spare Addersgall for MP instead of hoarding it
- Druochole hands back **7% of your MP** (700 at level cap) on top of the heal, and nothing ever spent a stack to collect it — a Sage could sit at 30% MP with three stacks and a healthy party and still cast nothing. It now spends **surplus** stacks below 60% MP even when nobody needs the heal
- **Your reserved stacks are never touched**, so the tank's emergency Druochole is still there. Lucid Dreaming still goes first — the threshold sits under it deliberately
- Aimed squarely at the Occult Crescent: a raise costs roughly **2,400 MP** and Lucid only returns 3,850 a minute, so raising through a critical encounter drains you to nothing while Addersgall ticks away unused. Toggle and threshold live in Sage settings

### New — Auto-drink ethers, strongest first, with a low-stock warning
- When MP drops below the threshold, Daedalus drinks the **best ether in your bag** and steps down the ladder as the good ones run out — Super → Max → X → Mega → Hi → Ether
- Ranked by what each one **actually restores**, not by name, so a **Max-Ether HQ (1,500 MP) is taken before a Super-Ether NQ (1,400)**. At equal value it burns the normal-quality one and keeps your HQ stock
- Warns in chat once your total ether count drops to five or fewer, so you restock between runs instead of finding out at 200 MP
- **Off by default** — ethers cost real gil. If the game refuses one (some duties block items) it backs off instead of retrying every second
- Worth knowing: the Occult Crescent's own *Occult Ether* is a **Chemist** action, so a Phantom White Mage carrying the instant Occult Raise has no phantom MP tool at all. Real ethers are the answer that works on any phantom job

## v0.1.57 — 2026-08-10

### New — Occult weakness table: South Horn critical encounters filled in
- **11 new enemies** recorded and **11 rows now carry an elemental weakness** that didn't before, all from South Horn critical encounters — Calamity Bound, Crawling Death, Noise Complaint, Eternal Watch and The Unbridled, including their bosses (Cloister Demon, Death Claw, Neo Garula, Repaired Lion, Crescent Berserker)
- The shipped table is now **275 enemies**. Weaknesses only appear when something reveals them, so this is collected data — half the table still has no element recorded, and critical-encounter rows remain the biggest gap

### Fix — Phantom Blue Mage now works with however much of the kit you've learned
- Blue Mage learns its phantom actions **from enemies, not levels**, but the layer picked your Aero grade off your phantom level — a level-3 Blue Mage who had only learned Aero I would never cast any Aero, because the layer only ever tried the grade it assumed you had. It now tries every grade best-first and the one actually on your bar wins
- **Occult White Wind** heals the party for **your current HP**, so a full-health caster with a dying party is exactly when it's strongest — but it was gated on *your own* HP sitting between 40% and 80%, so at full health it never fired. It now triggers off the party's average health instead, keeping only a self-HP floor so it isn't wasted while you're nearly dead

### New — Phantom White Mage casts Occult Cure III when the party is hurting
- The 15-yalm AoE heal was cataloged but never fired. It now goes out when **two or more party members are injured** and the party average has taken a real dent — one hurt person stays Occult Cure II's job, so the 3,000 MP always buys more than a single-target heal would have

## v0.1.56 — 2026-08-09

### Fix — Your character no longer keeps turning toward a corpse after an Occult Raise
- After a phantom raise went out, the layer went on believing one was still pending for the whole cooldown. On every frame with a free GCD it turned you to **face the body** — for a raise that no longer existed — so your character kept pulling away from the enemy mid-fight, costing positionals and casts
- It also made the Duty tab contradict itself, reporting *"Occult Raise on cooldown"* and *"GCD busy at check (14 in a row)"* at the same time, which cannot both be true
- The layer now tracks whether the raise **actually queued** rather than assuming it did, and when a raise is refused it says which reason — *"cannot raise Escha — Occult Raise on cooldown"*

### New — Occult enemy weaknesses: the biggest data drop yet
- **68 more enemies now have a revealed elemental weakness** and 21 new enemies were added, from a full South Horn sweep. Field mobs went from **92% unknown to 39%**, and the table overall from 76% to 52%
- South Horn is now the well-mapped zone at **24% unknown**; North Horn is the remaining gap at 75%
- Weaknesses only fill in when something reveals them, so this is collected data rather than anything that accumulates on its own

### Fix — The weakness list no longer shows the same enemy twice
- A handful of enemies appear in the game under two internal IDs with the same name, the same size and the same weakness, so they were printed as two identical rows. They now fold into one line marked **×2**
- Same-named enemies that are genuinely *different* still get their own row — the 24.7-million-HP Crescent Garula and the 634-thousand-HP one are different fights and are kept apart

### Fix — The phantom buff cycle no longer floods the screen with red text when it finishes
- Collecting the buffs worked, but switching back to the job you started on produced a wall of *"you are unable to change phantom jobs at this time"*. The game refuses a job change while you're still locked from the buff you just cast, and it answers **every** refusal with an error line — and the cycle was retrying on every frame, so a lock lasting a second or two turned into hundreds of messages
- It now retries about **once a second**, which clears the same lock in a handful of attempts instead of hundreds. The first attempt still goes out immediately, so a cycle with nothing to wait out hands your job back just as fast as before
- If it genuinely can't switch you back within its time limit it stops and says so, rather than retrying forever

## v0.1.55 — 2026-08-09

### Fix — "JOIN NOW" now tells you how long you have
- The Critical Encounter line showed the stage but no countdown, which is the one number that decides whether you can make it. The field the game normally puts the remaining time in reads **zero while registration is open** — precisely the stage where it matters
- The entry countdown is now derived from the encounter's start timestamp instead. If that ever turns out to mean something else, the timer simply doesn't appear rather than showing a wrong one

### New — One button collects every phantom buff
- Phantom self-buffs last **30 minutes and survive a job switch**, so the Occult window now has an **Apply phantom buffs** button that cycles the jobs collecting them — Pray (−10% damage taken), Romeo's Ballad (+10% phantom EXP), Counterstance (movement speed) and Quickstep (+2% damage) — and then **puts you back on the job you started on**
- **Standing beside a Knowledge Crystal, the buffs reach every party member in the zone**, at any distance. One character can buff the whole fleet in a single pass and nobody else has to stop what they're doing. Away from a crystal they still land on you alone, so the crystal is a bonus rather than a requirement
- **Missing jobs are fine.** Anything you haven't unlocked, haven't levelled enough, or turned off is skipped by name — *"Buffed 2 of 4 · Monk Lv1 (needs 3) · Dancer not unlocked"* — so a partial set works instead of failing
- It won't start in combat or outside the Occult Crescent, and says which. If combat breaks out mid-cycle it abandons the run and still switches you back — being stranded on the wrong phantom job in a fight is worse than a missing buff
- Per-buff toggles and an optional automatic refresh live in the Occult settings; auto-refresh is off by default

### New — The parser has a Healing tab
- The Parser window now has **Damage** and **Healing** tabs. The healing side shows **effective HPS** — what actually restored HP — with **overheal %** beside it, because raw healing rewards pouring casts into full health bars and would rank a tank spamming self-heals above a healer who wasted nothing. A click swaps to raw if you want it
- **HoT ticks are counted, and attributed exactly** — Regen, Aspected Benefic, Kerachole, Excogitation and the rest land per-caster with no guesswork, unlike DoTs where the game merges ticks and forces an estimate
- Everyone who heals gets a row, not just healers: tank self-heals, Second Wind, Bloodbath. Trust NPCs parse the same as players, same as the damage tab. Hovering a row breaks out direct healing, HoT, overheal and heal-crit rate
- Healing bars are teal so the two meters never read as the same thing mid-fight
- **Shields are not counted, and the tab says so.** Adloquium, Eukrasian Prognosis, Succor, Kerachole and Panhaima apply as status effects rather than heals, so the game never reports them here and Scholar and Sage will read low. A visible gap beats a number that's confidently wrong for the two jobs it matters most to

## v0.1.54 — 2026-08-08

### Fix — Bosses on stacked platforms no longer lock your target to the part you can't hit
- On a boss split across two **stacked platforms**, dropping to the lower floor left your target welded to the upper section — the rotation kept swinging at something a solid floor made unhittable, and no targeting strategy or per-fight override changed it
- Two separate faults. **"Switch off unreachable targets" only understood distance**: the upper section is barely a dozen yalms up, so it read as comfortably in range and the recovery never even started. Reachability now means in range **and** with line of sight, which is what the game itself requires
- And the recovery only ran when the targeting strategy came up **empty** — but it found the reachable lower section every time, so the whole thing was skipped and your hard target was never rewritten. It now switches whenever the enemy you're holding can't be hit and one that can is available
- Both changes sit behind the existing hold-time so a momentarily blocked line of sight can't bounce your target around, and it never re-writes the target you already have

### New — Critical Encounters now tell you whether you can still join
- "A CE is up" was never the useful part. The arena **seals** partway through, so an encounter you could still run to and one you'd already missed looked exactly the same in the window
- Each live CE now shows the stage the game itself tracks: **JOIN NOW** with the entry countdown and headcount while registration is open, **starting** once it seals, and **in progress** with a completion percentage while it's being fought. Colour follows the meaning — gold when you can make it, yellow when it's closing, dim when it's gone
- The **shard alerts** use the same signal, so an unclaimed-job CE that's already in progress no longer reads as an opportunity — it says you can't join instead of sending you sprinting at a sealed arena

## v0.1.53 — 2026-08-04

### Fix — You can target your party again (controller players especially)
- In combat, selecting **anything that isn't an enemy** — a party member to heal, an NPC, an object — was snapped straight back to the boss on the next frame. The combat auto-retarget (the "my target died, pick the next one" recovery) treats a non-enemy hard target as *invalid* and seized it back. On a **controller**, where cycling is how you select party members at all, this made it impossible to select anything but the boss during a fight, and it made manual healing effectively impossible
- Auto-retarget now only fires when the target is genuinely **empty or a dead enemy**. Holding an ally is a deliberate choice and is left alone, and it also stands down for a few seconds after **you** change target by hand or on a controller — the same grace the movement code already respected
- The rotation keeps attacking its previous enemy while you hold an ally, so healing manually no longer costs you damage

### Fix — "Allow Hardcast Raise" was being switched off behind your back in trials and raids
- With the toggle **ticked**, a Sage in a trial or raid still reported *"No Swiftcast (hardcast disabled)"* and refused to raise until Swiftcast came back. The setting really was off — just not where you could see it. The **Auto Duty Config** overlay (on by default) re-applies a zone-appropriate profile on every zone change and every settings save, and the raid/trial profile forced hardcast raise **off** while the settings window kept showing your saved "on"
- Duty profiles no longer touch **Allow Hardcast Raise** or **Raise Priority** at all. Both have a settings toggle, an overlay button and a chat command — three deliberate controls — so zone detection doesn't get to overrule them. Everything else those profiles tune (healing thresholds, co-healer awareness, AoE counts) is unchanged
- The dungeon profile was forcing the same setting **on**, which is why dungeons looked fine and hid the problem

### New — Phoenix Down safety net (off by default)
- When **every healer in the party is dead**, a toon can now hardcast a Phoenix Down on the nearest dead healer — the 8-second, 15-yalm raise item any job can use. Works in 4-player dungeons, deep dungeons, and field operations like the Occult Crescent; the game itself blocks it in 8-player trials and raids
- **Tanks hold it unless they're the last one alive** — eight planted seconds on the main tank is how a wipe finishes. With LAN coordination only one toon casts per corpse, so the fleet never burns four items on one body
- Enable it under Settings ▸ Consumables. Phoenix Downs cost 1,000 gil at gil vendors (free trial toons can buy them too — it's an NPC vendor, not the market board)

### Fix — Casts stop dying to facing while BossMod steers
- The mid-fight stall fingerprint, caught live: *"submitted but not cast: Dosis III — facing/line-of-sight"*, then a 4-second gap. While BossMod runs you out of danger your character faces the movement direction, so every cast at the boss — **instants included** — dies on the facing check, and turning you back after the failure loses to the very next movement frame
- When a cast drops for facing, the character now turns toward the target **in the instant before the retry** — the one moment movement can't overwrite it. Never during a look-away mechanic: turning into a gaze to land a cast is a death trade, so the gaze guard wins

### Debug — Combat summaries stop hiding excused downtime
- "Uptime 100%" only ever meant *no unforced idling* — a fight could contain two 12-second GCD stalls binned as movement or mechanic time and the summary wouldn't breathe a word. The combat-end line now names them: *"144s, uptime 100% — excused: movement 18s, mechanic 6s"*. The excuses may be legitimate; they must be visible
- "Stuck" reports no longer list the dup-guard's own *"already submitted"* echo — but game status 582 stays visible on purpose, since a sustained 582 streak turned out to be the only symptom those stalls had

## v0.1.52 — 2026-08-02

### New — Lines to marked mobs
- A new Draw Helper toggle draws a **magenta line to any mob the game itself has marked** — quest targets, hunt bills, and the Occult quest-drop mark — so you can see where they are within range instead of scanning nameplates. Unlike the chest and carrot lines these stay visible **in combat**, since the marked mobs are the reason you're fighting

### Debug — The object labeller now reads the game's own markers
- Mobs carrying a **client-drawn marker** — the quest gold icon, hunt-bill tags, and the rest — are now stamped with the marker's icon id. That number is how a marker you can see becomes a filter the plugin can act on, the same route the carrot and Knowledge Crystal ids took

### Fix — The Raise Priority setting now does something
- The dropdown has been wired to nothing since it shipped — all three modes behaved identically. It now controls the decision it always described: **Raise First** hardcasts the moment that's the faster path, **Balanced** keeps today's behaviour (wait up to 10s for Swiftcast), and **Heal First** never commits to an 8-second hardcast in combat — Swiftcast raises only, healing never interrupted
- All three hardcast freely once combat ends, and all keep the new safety guards

### Fix — Hardcasting a raise no longer gets the healer killed
- The 8-second hardcast plants the healer and pauses BossMod's dodging for the whole cast — so the raise finally firing revealed the next problem: the caster dying mid-cast. Two guards now apply: a hardcast **won't start** on ground that turns dangerous inside the cast window or below 40% HP, and if danger appears **under** the caster mid-cast, the movement hold releases so BossMod dodges — the cast interrupts, which beats dying with the raise half-finished
- Both checks fail open without BossMod, and neither applies out of combat

### Fix — Raises have been silently broken since late July — now actually fixed
- A safeguard added on July 28th (to stop "Invalid target." toasts on dying trash) rejected **every action aimed at a dead target** — which is every raise, everywhere, on every healer. The scheduler's own readout finally said it plainly: *"Egeiro: Target dead"* while a party member lay dead through the last 20% of a boss. Raises may now target the dead; everything else keeps the safeguard
- Second bug in the same fight: after combat ended the Sage sat at *"Waiting for Swiftcast"* forever, because Swiftcast physically cannot be cast out of combat — abilities only fire in combat. Out of combat healers now **hardcast the raise immediately**, which is free when nothing is attacking you
- And raises now momentarily hard-target the body for the instant of the cast, so the game's auto-face works with them instead of against them — same fix the phantom raise needed. Your enemy target is restored in the same frame

### Fix — The raise stopped failing its facing check
- The raise kept being refused for facing: the game's auto-face turns you toward your **hard target** — the enemy you're fighting — not toward the ally your raise is aimed at, so a corpse behind you failed the check on every attempt. Turning toward them after the failure didn't help either, because your very next weaponskill auto-faced you straight back
- The fix is a swap-fire-restore: for the instant of the submit the body becomes your hard target — the only thing the game's auto-face actually obeys — and your enemy target is put back in the same frame, before your rotation can notice. Turning the character without the target swap turned out not to be enough in the field

### New — Phantom White Mage raises strangers too
- In a 72-player Critical Encounter most bodies on the floor aren't in your party, so a party-only scan reported "nobody down" with someone lying a few yalms away. **Occult Raise** now picks up nearby players regardless of party — it's instant and costs only its own recast, which is the whole reason to carry it into a CE
- Your own party always comes first; strangers are only considered when nobody in the party needs it. Toggle in the Occult settings if you'd rather not

### Fix — Phantom raise no longer queues behind your job's abilities
- The raise was being chosen correctly and then sat waiting for a free weave slot that your own rotation kept taking first — the Duty tab read *"raising <name>"* and *"1 queued, no free slot"* at the same time
- A raise now goes ahead of a job ability. Everything else the phantom layer does still waits its turn, as before

## v0.1.51 — 2026-08-02

### Fix — Phantom White Mage raises immediately
- **Occult Raise** was waiting to see whether a living healer would do it first. That deferral makes sense for a slow hardcast, but Occult Raise is an instant ability — it costs a weave, not the cast your healer needs — so waiting bought nothing and could cost the body, since the death timer can send someone back to base before the wait was over
- It now raises as soon as it sees a body. Chemist's Revive is a hardcast, so that one still waits its turn

### Fix — One toon pulling no longer drags the whole fleet into combat
- "Start when a party member is in combat" had **no distance limit**, so a single toon pulling put every other box into combat anywhere in the zone. They'd then each engage whatever hostile happened to be within range of *them*, and healers would start firing heals, all while stood on the far side of the map
- An ally's fight now only counts as yours if they're within 50y — wide enough for a pull spread across a large arena, nowhere near a whole zone

## v0.1.50 — 2026-08-02

### Fix — Healers can raise again in Occult Crescent
- Raise worked everywhere except the Horns, and the phantom layer was the reason: it claims the GCD before your job's own rotation, and **Raise is a GCD**, so a phantom heal or nuke kept taking the window your healer needed. The layer now hands the GCD back whenever there's a body it can pick up
- Getting someone on their feet is worth far more than a phantom cast, so this yields unconditionally rather than weighing them up

### Fix — Phantom raise no longer waits forever on a healer
- Phantom raises deliberately leave a dead DPS to a living healer, since the healer's raise is better. But if that healer doesn't act — out of range, out of MP, or otherwise stuck — nobody was raising them at all
- The phantom now gives the healer **ten seconds** and then steps in. A dead *healer* is still raised immediately, as before

### New — Bigger enemy table
- **237 enemies** now ship with the plugin (up from 234), with more elemental weaknesses filled in — so element-picking actions choose correctly on more of the zone

### New — Phantom Blue Mage
- The Blue Mage kit is now played: **Occult Aqua Breath** leads (300 unaspected in a splash beats single-target Aero whenever more than one enemy is there), **Occult Missile** while the target is still healthy — it's a coin flip for 75% of *current* HP, so it's worth most early — then the best **Occult Aero** grade you've learned
- **Occult Mighty Guard** goes out as party mitigation, and **Occult White Wind** heals for your *current* HP, so it fires while you still have HP worth copying rather than being saved until it would heal for nothing
- Blue Mage learns its actions from enemies rather than by level, so anything you haven't learned simply stays unslotted and is skipped

## v0.1.49 — 2026-08-02

### New — Enemy table grows again
- The built-in Occult enemy table is up to **234 enemies** across both Horns, merged from live play. Elemental weaknesses fill in as they're revealed, so the element pickers (Necromancer trio, Ninja scrolls, Red Mage nukes) pick correctly on more of the zone

### Fix — Healers now tell you why a raise didn't happen
- A raise that never fires used to be silent. The reason now goes to the **Debug Log** the moment it changes, so you don't need a panel open to catch it
- **"No target" was hiding an out-of-range body.** The finder filters by spell range, so a corpse 200y away looked identical to nobody being dead — it now says *"Dead ally 240y away — out of 30y raise range"*
- Also detects the Occult resurrection-block statuses, for the content where ordinary raises genuinely cannot land

### Fix — A broken phantom layer no longer claims it's idle
- If the phantom layer hit an error it silently stopped doing anything while the Duty tab kept reporting "idle — nothing eligible". It now says it faulted, and what the error was

### Debug — Deaths are timed
- Every death is logged with how long it lasted and whether it ended in a **raise** or a **release**, which separates "nobody could reach me" from "something clicked the return prompt for me"

### Fix — "Save damage for burst" is now switched off for everyone
- Phantom nukes hit far harder than your own job's GCDs, so holding them for a burst window just leaves that damage unspent. The setting has defaulted **off** since the last update, but that only applied to brand-new configs — anyone who'd used Daedalus before kept it on, and their phantom jobs sat there healing and doing nothing else
- It's now turned off once, automatically, on update. Turn it back on in the Occult settings if you want the old behaviour and it will stay on

## v0.1.48 — 2026-08-01

### Fix — FATE enemies were missing from the shipped enemy table
- The built-in Occult enemy table shipped with **no FATE information at all** — it was baked before FATE tracking existed, so it carried Critical Encounter data and nothing else. Anyone who wasn't collecting their own data saw an empty FATE list
- Re-baked: **220 enemies across both Horns** (up from 71), now including 33 seen in FATEs across 16 named FATEs, all four pot FATEs among them

### Fix — North Horn phantom jobs said "nothing eligible" while holding damage
- When phantom damage is held for your burst window, the Duty tab says so — but **every North Horn job was missing from that list**, so the hold happened silently and the tab read "idle — nothing eligible" instead. A Level 4 Phantom Red Mage on an ice-weak mob, Blizzard slotted, cast nothing but Cure II for a whole fight, because healing ignores the hold and damage doesn't
- If your phantom jobs seem to do nothing but heal, check **Save damage for burst** in the Occult settings — it now defaults **off** (phantom nukes hit far harder than a job GCD, so holding them wastes them), but configs made before that change kept it on

### Fix — Sage never placed Kardia on the tank
- Kardia could decide the tank already had Kardion **without ever seeing the buff** — it assumed so whenever no one else visibly carried it, then locked that guess in and suppressed the recast for good. The tank went the whole zone with no Kardion while the Debug panel cheerfully reported "Kardion on tank". It now trusts the tank's actual buffs whenever it can read them, and only falls back to assuming when the tank genuinely can't be seen

### New — Pot FATEs say which spot they are
- Each Horn runs a **northern and a southern** pot spot, and the coffer tier looks tied to the spot rather than the zone — inside North Horn the northern spot has produced gold coffers while the southern one produced bronze. The HUD now labels them: *Daylight Pottery (north pots)*, *In a Pot of Bother (south pots)*, and the same for South Horn's pair

## v0.1.47 — 2026-08-01

### New — Phantom jobs can raise
- **Chemist's Revive** and **Phantom White Mage's Occult Raise** are now used automatically. Neither depends on Swiftcast, and Occult Raise is instant — so a phantom job can pick someone up when the healer can't, which matters when the Occult death timer is what sends you back to base
- A dead healer is always raised first; a dead DPS is left to a living healer. Raises are reserved across your party so two toons never cast on the same corpse
- Toggle in the Occult settings ("Use phantom raise", on by default)

### New — Shard Critical Encounter alerts
- The Occult window now calls out a live **Critical Encounter that drops a phantom job's Soul Shard** — Oracle, Ranger, Berserker and Necromancer have no other unlock route, and the encounters run on their own timers
- It only fires for jobs you **haven't unlocked yet**. Once the job is yours the encounter is just another CE and the banner stays quiet

### Fix — Pot FATE timer no longer resets when the plugin reloads
- The countdown is worked out from spawns the plugin has watched, and that history only lived in memory — so any plugin reload wiped it and the warning stayed silent until a pot actually popped. It now survives a reload for as long as you stay in the Horn
- Leaving the Horn still clears it deliberately: the zone is instanced, so a timer from the instance you left says nothing about the one you come back to. Re-entering waits for a fresh spawn, same as before

### Fix — Phantom party buffs were being chain-cast
- Occult party buffs are now held while the buff is up instead of fired on cooldown. **Offensive Aria** has a 5s recast but a 70s buff, so it was re-cast every few seconds and crowded out real actions — same for Mighty March, Hero's Rime, Battle Bell, Ringing Respite, Phantom Aim and Magic Shell

### New — Lines to chests and carrot spots
- Draw Helper can now draw a **line from you to every treasure coffer in range**, with a ring at its base, **coloured by tier** — bronze, silver, gold. The line drops as soon as you loot the chest (Draw Helper → Treasure Chests)
- A second toggle draws **green lines to Occult Crescent carrot spots** — the dig sites you use a Fortune Carrot on to raise a chest
- The **pot FATE's hidden Gold Coffer** gets a line too. It isn't a normal treasure chest under the hood, so chests-only detection walked straight past the most valuable coffer in the zone
- Both kinds of line **hide while you're in combat** and come back when the fight ends
- **Both Horns.** These aren't gated to a zone: chests work anywhere coffers spawn, including dungeons, and carrot lines work in North Horn as well as South
- A **Debug: label nearby world objects** toggle sits alongside them — it stamps each nearby object's kind, id and name on screen, so if something doesn't get a line you can see what it actually is

## v0.1.46 — 2026-07-30

### New — North Horn (Occult Crescent)
- The phantom layer, zone HUD, and Debug Duty tab now activate in **North Horn** — currencies show the new Silver/Gold **Obols** automatically, and phantom jobs you already know work with the existing catalog. (The six new North Horn phantom jobs get their own update once cataloged)

### New — Samurai at Level 100: Tendo
- The real cause of the "Cannot use yet." spam: at Lv100 with Meikyo up, the plain Iaijutsu are invalid — the rotation now casts **Tendo Goken / Tendo Setsugekka** (and their Kaeshi follow-ups) during the Tendo window. More damage every burst, no more rejected casts

### New — Ninja: Shukuchi return
- After a dodge parks the Ninja far from the boss, **Shukuchi teleports back** instead of walking (safety-checked destination, one charge per re-engage, toggle in Ninja settings)

### New — Split targeting: kill-together balance
- For bosses that summon a copy and nuke when either dies early: Split mode now **leaves the far-lower mob alone** until the pack converges — everyone burns the highest-HP enemy, then the group seesaws down together and dies near-simultaneously

### New — BMR Auto-Manage, fully quiet
- Auto-Manage now **claims the AI preset name itself** (the `/bmrai setpresetname Daedalus` you had to type manually) — with the name claimed, BMR AI enforces our preset and the tug-of-war disappears
- **Manual-click grace**: click any target yourself and all automated movement (positional anchor, BMR positional pushes) holds for 4 seconds — no more stutter-stepping under your hands
- No more preset pulses: nothing fights BMR AI while it's enforcing, the slot is untouched out of combat (the idle↔Daedalus flicker), and an already-active Daedalus preset is adopted instead of re-set (the "Changed preset from 'Daedalus' to 'Daedalus'" chat line)

### Fix — Toast spam cleanup
- Melee at range no longer spams "Target is not in range." — out-of-range actions now fail silently and the ranged filler (Enpi etc.) fires immediately
- Submits at dying mobs no longer toast "Invalid target."
- Queued casts (Iaijutsu, Ogi) no longer die to dodges: casts hold while BMR is steering or a zone is about to activate

### Fix — Disable really stops everything
- Party target modes (Focus/Split/Kill Adds) and Farm mode no longer keep targeting on a **disabled** toon — the master switch now stops every driver, and a farm run resumes on re-enable

### Fix — Meld optimizer on crafters/gatherers
- The optimizer no longer proposes ripping out Gathering/Perception melds for combat stats on DoH/DoL jobs — it shows the paperdoll with real stat names (Gathering, Perception, GP, CP) and a "combat jobs only" notice

### Debug — self-diagnosing refusals
- Every client error toast and every refused action now lands in the Debug Log with live job/gauge state — "it toasted something" is now a one-paste diagnosis

## v0.1.45 — 2026-07-26

### Fix — Disable now blocks automation for good
- Follow-up to v0.1.44: the "session-scoped" suppression was defeated by quest plugins that release and re-take the combat override **per mob** — the suppression expired between kills and a disabled Gunbreaker kept pulling quest mobs. Disable is now **persistent**: automation-driven combat stays blocked (across quest steps, sessions, and game restarts) until you explicitly hit Enable again. While disabled, chat says *"Daedalus is disabled — ignoring combat request"* instead of the misleading "rotation started". Toons whose toggle was never touched keep the zero-setup behavior — automation just works

### Fix — Dancer no longer dances endlessly out of combat
- An idle Dancer kept doing Standard Step + finisher out of combat: the pre-pull dance re-fired every time the 60-second buff dropped, anywhere outside a sanctuary. The pre-pull dance now only starts when a pull is actually imminent — a live enemy hard target (you've targeted the boss pre-pull, or an automation plugin has targeted the next mob). In-combat dancing is unchanged

## v0.1.44 — 2026-07-26

### Fix — Disable always stops the rotation
- Hitting **Disable** while a quest/hunt/dungeon automation plugin was driving combat did nothing — the automation override bypassed the master switch, and the toon kept fighting (field report: a Ninja mid-quest). Now an explicit Disable **always stops the rotation immediately**, suppressing the current automation session's override. The suppression is session-scoped: when that automation run ends (or you re-enable), everything resets — so automation still works with zero setup on the next quest or dungeon, exactly as before

### UI — Announced jobs on the roster
- The Settings sidebar now shows greyed placeholders for the announced jobs: **Beastmaster** (patch 7.56, limited melee — module codename *Pan*) under Melee DPS, and **Bastion** (8.0 tank, ranged/melee hybrid — codename *Argus*) under Tanks. They become real entries when the jobs ship

## v0.1.43 — 2026-07-25

### New — Variant dungeon duty actions (V&C Dungeon Finder)
- Daedalus now plays your **Variant Actions** in Variant/Criterion dungeons (Sil'dihn, Mount Rokkon, Aloalo Island, The Merchant's Tale). Detection is automatic: the two actions you picked in the Dungeon Finder are read from the instance's granted statuses, and only actions actually slotted on the duty bar are used — per-dungeon action IDs resolve on their own
- **Variant Cure** fires instantly when you drop below the HP threshold (slider, default 60%), briefly borrowing the GCD from your filler. **Variant Spirit Dart** is maintained as a proper DoT — applied on pull, refreshed just before it falls off, tracked per-source so a partner's dart never suppresses yours, and **skipped on mobs about to die** (time-to-kill gate). **Variant Eagle Eye Shot** fires on cooldown; **Variant Rampart** keeps its 20% reduction up (optional recast-on-cooldown mode); **Variant Ultimatum** is off by default (only your main tank wants an AoE provoke)
- **Variant Raise with party smarts**: a dead healer is always raised — even mid-combat (healers can't slot Variant Raise, so a DPS or tank is their lifeline). Dead DPS/tanks are left to a living healer's own raise instead of burning the 8-second cast; the variant raise only picks them up when no healer is alive. Every cast reserves the corpse through party coordination (LAN included), so two toons never double-raise the same body
- Variant weaves take the **first available weave slot** rather than waiting behind the main job's cooldowns — a 2,040-potency DoT outranks any single job weave
- Settings gains a **Variant** section (BEHAVIOR): per-action toggles and thresholds, which roles can select each action in the Finder, and live SELECTED chips in-instance. The Debug window's **Duty** tab shows granted actions, slots, and what the layer is doing

## v0.1.42 — 2026-07-25

### New — Occult Crescent phantom job automation (South Horn)
- Daedalus now plays your **phantom job** alongside your main rotation in Occult Crescent. The layer detects your active phantom job and level automatically, only ever uses actions **slotted on the duty bar**, and never stomps a burst or combo window (Reassembled, Inner Release, mudras, Reawakened and friends all hold it back)
- **Survival & utility**: Chemist Occult Potions/Elixirs (item-aware — the Ether action correctly draws from your potion stack), Monk Chakra, Freelancer Resuscitation, Knight Phantom Guard and heals, Gladiator Defend, interrupts (Mineuchi, Romeo's Ballad), and party buffs (Offensive Aria, Mighty March, Hero's Rime, Battle Bell, Ringing Respite, Phantom Aim, Magic Shell) — all woven into slots your main job leaves free
- **Damage**: Cannoneer's full cannon kit (Silver → your preferred Dark/Shock → Holy → Phantom Fire), Mystic Knight spellblades, Gladiator Finisher/Long Reach/Bladeblitz, Berserker Rage + Deadly Blow, Samurai Zeninage (coffer-aware) + Iainuki, Monk Phantom Kick with a dash-distance cap, Time Mage Occult Comet, Thief Steal as an execute. Big phantom cooldowns briefly borrow the GCD from your filler — roughly one GCD per half-minute for much bigger hits. An optional **save-for-burst** mode holds damage actions for your burst window when burst data exists
- **State machines**: the Oracle prediction deck (cards tracked across each Predict window, Blessing held for real heal needs, Starfall only at safe HP or under a pre-cast Invulnerability — and a card is **always** played before the prophecy can rot into the lethal False Prediction), Dancer's full proc chain, and Geomancer's weather-matched buffs

### New — Occult settings & zone HUD
- Settings gains an **Occult Crescent** section: per-phantom-job option groups with live level/locked chips, every action's unlock level, and — for jobs you haven't unlocked — exactly **where to get them** (quest, Expedition Antiquarian shard prices in silver/gold, or which Critical Encounter drops the soul shard)
- A compact **zone HUD** auto-opens in South Horn: phantom job + level, knowledge level with exp, silver/gold, consumable counts — and a ★ banner the moment you can afford a locked job's soul shard, with the vendor's map location. Closes itself when you leave; toggleable in settings
- The Debug window's new **Occult tab** shows live detection state and what the phantom layer is doing (or exactly why it's holding)

## v0.1.41 — 2026-07-23

### Fix — Healer heals under level sync (the real "CNJ isn't healing" root cause)
- Follow-up field report nailed it: the level-34 Conjurer was **level-synced into a low-level dungeon**, where Cure II is synced out of the kit — but the heal picker chose spells by raw level requirement, so it kept selecting Cure II, the dispatcher rejected the uncastable spell every frame, and the toon "just cast nukes" while the tank sat at 19%. Spell selection is now **sync-aware**: every heal candidate is checked against the game's own learned/usable state (synced-out actions report not-learned), and the Cure II choice explicitly falls back to **Cure I under sync**. All heal tiers (lilies, Regen, AoE) inherit the same gate, so any synced-out heal now degrades to the next available one instead of blocking the queue

## v0.1.40 — 2026-07-23

### Fix — Low-level WHM/CNJ actually heals now (the overheal veto had no fallback)
- A level-34 Conjurer never healed in dungeons: the "don't overheal" rule rejects any GCD heal bigger than the missing HP, assuming lilies and oGCD heals cover small deficits — but below level 50 **no such tools exist**, and at low levels Cure II restores a huge fraction of a tiny HP pool, so *every* heal was rejected as overheal and the healer just kept casting Stone while the tank dropped. New rule: once a target falls below **65% HP**, an overhealing GCD heal fires anyway — an overheal beats no heal at any level. The endgame contract is untouched (topping off a 90% tank is still not the GCD's job)
- Companion fix for the all-hardcast low-level kit: if the healer is **moving** with only a cast-time heal available and the target is below the emergency threshold, it now burns **Swiftcast** so the heal goes out instantly instead of waiting for the party to stop walking
- Trust/Duty Support allies confirmed healable: the target pickers run through the trust-aware party enumeration (NPC allies are found via the object table since the party list is empty in that content), with new regression tests covering the "hurt support-NPC tank, empty party list" shape — and enemies can never be mistaken for heal targets

## v0.1.39 — 2026-07-23

### Fix — Melding: materia grade requirements read from the game sheets
- Materia carries a base-item-level requirement (grade XII won't meld into low-ilvl gear — grade XI needs ilvl 690, etc.). The optimizer now reads the per-grade requirement table from the game sheets and sweeps each piece at the **best grade its ilvl can actually hold** — leveling or synced pieces are planned with +18s (or lower) instead of impossible +54s, and high-grade pieces soak the priority stats first. Each piece's tooltip shows its max materia grade, with a yellow note when the ilvl locks it below XII

## v0.1.38 — 2026-07-22

### New — Meld Optimizer (Analytics → Melding)
- A full gear and melding assistant, parked in the **Analytics window's new Melding tab** (also `/daedalus meld` for a standalone window — same panel, shared state). Top to bottom: your job's **Balance meld priority** as a banner (with the job emblem); a **paperdoll** of your equipped set — silhouette matches your character's gender, twelve slot boxes with hover tooltips showing base stats, every meld (grade, fixed-XI overmelds, overcap waste in red), and per-piece stat caps; **GCD breakpoint tiers** with your live value highlighted and an honest "is the next tier worth it" verdict; and an **aggregate stat table** showing character totals with the derived percentages (crit chance/damage, DH rate, det bonus, GCD + speed, MP/tick) exactly as the Character window computes them
- **Optimize Melds** sweeps every grade-XII socket across your job's priority stats — respecting each piece's per-stat caps and treating the two grade-XI overmeld sockets on pentamelded pieces as fixed — and returns ranked plans with a DPS delta vs your current melds. Plan #1 overlays the paperdoll: pieces needing changes get a gold outline and a "meld ↺" chip, and their tooltips list exactly which sockets to change (current → recommended). Speed stats are deliberately valued at zero for non-speed jobs (Balance rule: hold base tier — BLM is the exception and is treated speed-first)
- The gear snapshot refreshes every 2 seconds while the panel is visible, so re-melding updates everything live

## v0.1.37 — 2026-07-22

### Fix — Bard: buffed Iron Jaws re-snapshot actually fires now (top-parse audit)
- Checked the rotations against rank-1 FFLogs parses from the current savage tier (patch 7.3, M5S): the one code-level gap found was Bard's buffed DoT re-snapshot. The rule "re-snapshot when Raging Strikes is up and DoTs are under 20s" **never triggered in openers** — DoTs applied at the pull still have ~30s left when Raging Strikes expires, so the buffed window came and went. It now re-snapshots in the **last seconds of Raging Strikes** (top-parse behavior: Iron Jaws ~17s into the fight with the full buff stack), carrying the +15% snapshot through ~40 more seconds of DoT ticks every burst window

### New — Casts no longer die to BossMod micro-steps (all jobs)
- The walk-in loop is fixed: a toon inside spell range but outside BossMod's stand distance would start a cast, BMR would take a step, the cast died — repeating the whole way in. Daedalus now **pauses BMR's AI movement while a cast bar is up** and releases it the instant the cast ends, so casts complete and BMR steps between them. Universal: every cast bar counts (caster/healer hardcasts, PCT motifs, SAM Iaijutsu, PLD Clemency) — jobs without cast bars are unaffected. **Dodging always wins**: if BMR expects damage or a zone activation before the cast would finish (plus a reaction buffer), the hold releases immediately and the cast is sacrificed. Guard rails: a watchdog force-releases any hold older than 8 seconds, the hold is released on plugin unload, and a "Hold BMR movement while casting" toggle (ON by default) plus a live status line sit in Nav Control under Movement Cadence

### Fix — Pictomancer: Smudge is a dash, and it now knows it
- Smudge turned out to be a **15-yalm forward dash**, not a sprint — and the old "weave it whenever moving" rule fired on every little BossMod position adjustment, dashing the toon past its destination (BMR then walked it back — much of the micro-stepping and cast-interruption churn) and, twice reported, straight off arena ledges. New dash guard: Smudge only fires on a **real navigation leg** (vnavmesh path running — BMR micro-steps and strafing can never trigger it), only when the toon is **moving the way it's facing** (no dashing at the boss while strafing under auto-face), and only after checking the **navmesh floor at the dash midpoint and landing** (off-mesh or a ledge drop = no dash — abysses are out) plus BossMod's hazard flags at both points. Without vnavmesh loaded, Smudge simply never auto-fires

### Fix — Paladin: Clemency no longer casts into movement (all-jobs cast-gate audit)
- A full audit of every job's cast-time actions against the shared move/cast gate (the same class of bug as the Samurai Midare fix) found exactly one hole: **Clemency** — a 1.5-second hard cast with no instant proc — had no gate, so a moving Paladin below the emergency threshold would start the cast, get it cancelled by movement, and retry every GCD. It now holds while moving (and before predicted raidwides/busters) like every other hard cast. Everything else checked clean: all caster/healer damage and heal casts, RPR's Communio/Harpe fallbacks, PCT's motifs and subtractive combo, and Smudge is confirmed wired (weaves automatically while moving, with the Swiftcast movement weave alongside)

## v0.1.36 — 2026-07-20

### Fix — Quest/hunt kill loops: one deliberate pull at a time
- The Questionable kill bridge already pulled a single mob and finished everything aggroed before pulling fresh — but the moment the last mob died, the very next poll hard-targeted the next flagged mob with zero breathing room, which could snowball tightly packed camps. Fresh objective pulls now wait for a **3-second calm window** after the last combat contact: kill → clear all aggro → brief pause → next pull. Mobs already aggroed on you are never delayed — leftovers and wanderers still get finished immediately

## v0.1.35 — 2026-07-20

### Fix — Positional anchor: hazard fallback (mirror anchor instead of parking at the edge)
- When an arena hazard covered the anchor point, the toon walked as close as it could and then just parked — the safety veto refused the spot but nothing tried an alternative. The required arc has more than one valid camping spot: the anchor now falls back to the **mirror-side boundary anchor**, then the **arc center**, and only holds position when every same-arc spot is hazarded (the Nav Control movement line then says so). A toon settled on the mirror anchor counts as "home" — it won't keep re-drifting toward the hazard side

### Fix — Samurai: no more cancelled Midare/Ogi casts while the anchor moves
- Second field report from the live anchor run: SAM started its 1.3s Iaijutsu/Ogi Namikiri cast bars mid-step and the movement cancelled them. Two-sided fix: **movement now hard-stops the instant any cast bar starts** (the run-to-completion hold never carries a path into a cast), and **the SAM rotation holds its cast-time GCDs while moving** — including during Daedalus's own anchor hops — casting the moment the toon plants, with combo/filler GCDs keeping the GCD rolling meanwhile (same rule RSR uses)

### Fix — Positional anchor: no more stutter-stepping
- First live anchor run stutter-stepped, for three compounding reasons, all fixed: **(1)** a drift-back move was stopped mid-hop every time the GCD timer ran down and resumed after the GCD fired (move-stop-move every cycle) — an in-flight anchor move now always runs to completion (mechanic dodges still abort it instantly); **(2)** a target turning ~6° was enough to cancel-and-reissue the running path, which the movement rate-limiter could then suppress, halting the toon mid-hop — the hold tolerance is widened past the rate-limiter's threshold; **(3)** every twitch of a turning mob drags the anchor point along the ring, and the toon chased it step-by-step — drift-back now has a one-GCD cooldown (real flank/rear hops are not delayed by it)

### Fix — Auto movement now works in Trust parties (the anchor's invisible blocker)
- Field-tested the SAM anchor in a Trust party and nothing moved: the auto-movement party gate checked the party list, but **the party list is empty in Trust/Duty Support content** — trust allies only exist in the object table, so every Trust run counted as "solo" and all auto movement (positional anchor, burst approach) was silently blocked. The gate now also scans for trust NPC allies, the same way party-wide healing already does. Genuinely solo play still never auto-moves (by design)

### New — Positional anchor diagnostics in Nav Control (why isn't it moving?)
- Field report: boundary camping switched on, nothing moved, and nothing said why. The Nav Control window (under the Boundary Camping toggle) now shows the **live anchor gate chain**: green "Anchor LIVE" or red "Anchor BLOCKED: {first failing gate}" — the gates being the camping switch, the job's rollout status, the job's positional toggle, the auto-movement master toggle, **the party requirement (solo never auto-moves, by design — this was the invisible blocker)**, the single-target check, and target presence. Below it: the next anticipated positional and the movement service's live verdict ("Moving", "Skipped — at anchor", "would clip GCD"...)

### New — Positional anchor rollout: Samurai joins Ninja
- SAM is the second job cleared for the boundary-camping positional anchor (its Gekko/Kasha anticipation is verified to match the dispatcher exactly, including Meikyo Sen routing). Still behind the Nav Control **boundary camping** switch (off by default) — turn it on for the SAM toon to field-test: expect the toon to park at the flank/rear border ±10°, hop ~1.7y across for Gekko/Kasha, and drift back to the border after knockbacks

### Fix — Viper: coil anticipation + finisher positionals restored
- Third live-sheet correction of the day: the **Flanksting/Hindsting finisher family has positionals on live** (Flanksting Strike + Flanksbane Fang = flank, Hindsting Strike + Hindsbane Fang = rear, 340→400) — the "removed in 7.05" note was stale reference data. The next-positional anticipation also never covered the twinblade chain; it now anticipates **Hunter's Coil (flank) → Swiftskin's Coil (rear)** during Vicewinder chains, outranking the finisher step exactly as the rotation casts them. The whole six-job positional bank (NIN/SAM/RPR/VPR/MNK/DRG) is now verified arc-by-arc against the live game sheets

### New — Positional anchor: drift-back to the boundary (groundwork, off by default)
- First piece of the new positional system (Daedalus owns the angle, BossMod owns dodging): when boundary camping is active, a melee toon inside the correct arc but knocked off its anchor point (the flank/rear border ± the bias angle) now **drifts back to the border during filler GCDs** — movement-budget-clamped, never clipping a GCD, always behind the BossMod safety veto. This keeps every flank↔rear swap a ~1.7-yalm hop instead of an arc-center round trip. Inert until boundary camping is enabled per job (validation rollout comes next)

### Fix — Dragoon: current-patch positionals restored (combo steps)
- Same stale-data correction as Monk, caught by another live tooltip: **Chaotic Spring is rear** (140→180, combo 300→340) — and the live sheet confirms **Chaos Thrust rear, Fang and Claw flank, Wheeling Thrust rear** too (Drakesbane/Heavens'/Spiral Blow have none). The next-positional anticipation was still keying on proc statuses that died in 7.0 and missed the Spiral Blow upgrade id; it's now combo-position based with both base and upgrade ids per step. Combo steps are still never held — this feeds the overlay and the upcoming positional anchor. Hunter's Coil (flank) and Swiftskin's Coil (rear) were sheet-confirmed as already correct

### Fix — Monk: current-patch positionals restored (coeurl form only)
- A live tooltip disproved the earlier "Dawntrail removed all Monk positionals" conclusion (based on outdated reference data) — a later patch re-added them to the **coeurl form**: Demolish is **rear**, Snap Punch and Pouncing Coeurl are **flank** (310→370, Fury 460→520); opo-opo and raptor GCDs have none. The positional overlay/anticipation now reflects this: no more phantom flank/rear prompts on opo-opo and raptor GCDs, the raptor→coeurl step anticipates the correct arc (Fury → flank, Demolish due → rear), and Pouncing Coeurl's arc label is corrected from rear to flank. GCDs remain ungated — this fixes what the overlay and upcoming positional anchor aim at, not when things cast

## v0.1.34 — 2026-07-20

### Fix — Rotation audit batch 2 (fleet jobs): SAM buff gates
- **Samurai**: Ogi Namikiri and Higanbana now require BOTH Fugetsu and Fuka before firing (RSR parity) — previously a post-downtime Ogi could cast without Fugetsu's +13%, and a badly timed Higanbana snapshot locked in a full minute of unbuffed DoT ticks
- NIN, SMN, and AST's damage side audited clean against RSR in the same pass (Ninki pooling, demi-phase chains, and Oracle/Lord burst handling already match)

### Fix — Rotation audit vs The Balance/RSR, batch 1: WAR and BRD damage fixes
- **Warrior**: the Surging Tempest refresh guard now also covers Inner Chaos/Chaotic Cyclone and the Primal Rend/Ruination chain (burning a 660-700 potency cast while the +10% buff lapses lost twice — the unbuffed hit AND the delayed refresh); and Inner Release no longer waits for 50 Beast Gauge (its stacks are free Fell Cleaves — the hold just drifted the 60s cooldown, costing IR windows over a fight)
- **Bard**: Iron Jaws is now the top GCD priority (was below every proc and Apex Arrow) — during Raging Strikes/Battle Voice the continuous proc parade could starve a due refresh past expiry, dropping both DoTs mid-burst
- PLD and SGE audited clean against RSR in the same pass (FoF-keyed burst logic and Phlegma/Toxikon/DoT ordering already match)

### Fix — Pictomancer: burst windows no longer wasted on hardcast Rainbow Drips (major damage fix)
- **The big one**: inside every Starry Muse window, the rotation hardcast ~4-second Rainbow Drips at a priority above the hammer combo, Comet, and the subtractive spells — and re-cast it on every recast, so the entire 20s buffed window drained into slow unbuffed-tier casts. In combat, Rainbow Drip now fires **only as the instant Rainbow Bright proc** (hardcasting is a pre-pull thing), matching The Balance and RSR
- **Comet in Black is now the first GCD priority under Starry Muse** (above Star Prism and the hammer combo), instead of waiting behind the hammers
- **Holy in White no longer spams over stronger spells**: when standing still it fires only as paint-cap protection (5 paint, outside Starry) instead of outranking the subtractive combo as generic filler; while moving it remains the instant of choice at any paint count. The old palette-gauge gate on Holy is gone (Holy consumes paint, not palette — wrong resource)

### Fix — Burst readiness pips actually light up now (and bursts can auto-fire)
- The readiness pips in the Party Coordination window were **always red** because only Blue Mage's Moon Flute sync ever announced readiness — no other job reported, so pips stayed red and the "fire when everyone is ready" auto-burst could never trigger. Every toon now announces readiness on the heartbeat: jobs with a party raid buff (PCT Starry Muse, AST Divination, SCH Chain Stratagem, DRG/BRD/SMN/RDM/DNC/RPR/MNK/SAM/NIN/VPR/MCH) report ready **in combat when that buff is off cooldown**; jobs without one (tanks, WHM/SGE, BLM...) report ready whenever they're in combat — they have nothing to align
- With readiness flowing, the **auto-fire works**: once every toon in the party reports ready, the group's burst window opens by itself (the alert feed logs it like a forced burst). Guard rails: auto-fire needs at least one raid-buff job in the group (an all-tank/healer group would just cycle the window forever — Force burst still works there) and won't re-fire within 30 seconds of the last window
- BLU is unchanged — its readiness still comes from the Moon Flute coordination path

## v0.1.33 — 2026-07-19

### New — Plugin checklist in Settings → General
- A collapsible **Plugins** section now shows the companion plugins Daedalus works with, with live install/enable state and version: **Required** — vnavmesh (movement/navigation) and BossMod Reborn (mechanic safety; VBM also detected); **Optional integrations** — AutoDuty, Questionable, Henchman, Charon, and Caduceus. Green check = enabled (with version), yellow = installed but not enabled, red X = not installed; hover any row for what the plugin is used for. A summary line confirms "All required plugins are installed" or warns when one is missing

## v0.1.32 — 2026-07-19

### Fix — All healers: group heals are forced when the whole party is critical (1-HP mechanics)
- After abilities that drop everyone to 1 HP, recovery was serialized: the cross-healer AoE dedup let one healer group-heal while continuously vetoing the other's every AoE heal (it re-reserved each frame), and single-target triage outranked AoE in the weave order — so the party crept back up one heal at a time. Now, when several party members are critically low at once (2+ below the GCD Emergency threshold, measured on raw HP), an **AoE emergency** kicks in for **all four healers**: group heals bypass their min-target/average-HP gates, co-healer deferral, and the cross-healer reservation — both healers dump AoE heals simultaneously — and AoE recovery outranks single-target triage for weave slots
- Per healer: **SGE** Ixochole/Physis II/Holos/Pneuma/Prognosis; **WHM** the Medica/Cure III line (no more waiting on Thin Air in an emergency); **AST** the Helios line + Celestial Opposition; **SCH** Succor and Indomitability — Scholar will also spend Aetherflow through its configured reserve for the emergency Indomitability (a stack is still required)
- Debug panels show "AoE EMERGENCY" on the firing handlers. New shared toggle: Sage settings → "Force Group Heals in Emergency" (on by default, applies to every healer); normal chip-damage behavior is unchanged

## v0.1.31 — 2026-07-19

### New — Burst signals are visible in the alert feed (field-test check)
- The Party Coordination alert feed now logs every burst signal so you can verify scoping in-game: gold **"burst window open — {toon} (party A)"** when a window opens (shows who pressed it and which party it reached; "(fleet-wide)" for ungrouped), and grey **"burst ignored (other party) — {toon}"** when the group gate drops another party's signal — the proof the scoping works. The BURST WINDOW OPEN banner also shows its remaining seconds

### Fix — Roster no longer shows a permanent "BURST" on tanks and healers
- WAR/SGE stayed gold "BURST" forever while the PCT correctly aged to "burst 120s ago": a party member's raid buff (e.g. Starry Muse) opened the burst window on every toon via the cast event, but only DPS jobs (and AST) run the code that ever closes it. Burst windows now expire on their own when the buff duration runs out, so the last-burst column ages honestly on every job — and tank/healer burst-timing reads (cooldown pooling gates) no longer see a stuck "in burst" state either

## v0.1.30 — 2026-07-19

### Change — LAN coordination: bursts and tank swaps are now scoped to the issuing party
- **Force burst (and the automatic all-ready burst) now only touches the party that issued it** — previously the signal hit every Daedalus toon on the LAN, so two groups running at once would trip each other's burst windows. Signals are stamped with the sender's in-game party; toons in a different party ignore them. The Force burst button's tooltip shows which reach applies
- **Automatic burst readiness is per-party too**: a group fires when *its own* members are ready instead of waiting on every toon on the LAN — two parties burst independently
- **Manual tank swap is party-scoped the same way**
- Ungrouped toons (solo, or mid-zone-in) keep the old everyone behavior in both directions, so nothing breaks while parties are forming
- **Burst readiness strip fixed and now per-party**: the "=" boxes were a lightning-bolt character the game font can't draw — pips now use real icons (gold bolt = ready, red circle = not ready, hover a pip for the toon's name). With two or more parties on the LAN the strip shows one readiness row per party (letter-matched to the roster's group dots), so each group's own count is visible at a glance

## v0.1.29 — 2026-07-19

### Fix — Party members loading late are no longer invisible (Kardia on the wrong ally)
- **A toon that zoned in slower than the rest could stay invisible to a healer for the whole instance** — the party scanner cached member ids by party size, and with staggered multibox zone-ins a still-loading member's placeholder id got latched forever. Field symptom: one of two Sages saw no tank at all (tank id 0), put Kardion on the Pictomancer, and never moved it home. The cache now revalidates against the live party list every frame, so the tank is picked up the moment their client finishes loading — this fixes tank resolution, heal targeting, and every party scan on all healers
- **Kardia no longer falls back to a DPS while the tank is still loading**: pre-pull, a tank listed in the party that isn't loaded on this client yet shows "Waiting (tank loading)" instead of parking Kardion on a DPS. In combat the fallback stays (any bearer beats none), and genuinely tankless parties behave as before

## v0.1.28 — 2026-07-19

### New — Resurrection audit for raids: Summoner raises, BLU raises, raid triage order
- **Summoner never raised at all** — the classic battle-rez third had no resurrection handling. It now Swiftcast→Resurrections like the healers (hardcast per the same global Resurrection settings), with the cross-box raise reservation so two toons never rez the same corpse
- **Blue Mage now actually casts Angel Whisper** (healer role): the fleet-sting design always reserved a healer-mimic "for cleanup raises", but nothing ever cast it. Swiftcast when up, 10-second hardcast per the hardcast setting, own 5-minute cooldown respected
- **Everyone raises in raid triage order** — healers first (they raise everyone else), then tanks, then DPS — instead of raw party-list order, which could raise a DPS while the other healer stayed on the floor. Applies to WHM/SCH/AST/SGE/RDM/SMN/BLU alike; corpses already carrying a pending Raise (from anyone, Daedalus or not) are always skipped

### Fix — Hardcast raises now STOP the toon to cast (the real alliance-raid culprit)
- With hardcast raise enabled and Swiftcast down, the raise still never happened — because BMR AI micro-moves the toon near-constantly (follow/dodge), the "not moving" gate never opened, and the 8-second cast could never start. A hardcast raise now requests a **movement hold**: BMR AI steering pauses, the toon stops, the cast goes out, and movement resumes automatically (the hold is expiry-driven, so it can never stick). Applies to every raiser's hardcast path — WHM/SCH/AST/SGE/SMN and BLU's 10-second Angel Whisper

### Fix — Raises actually fire on your own LAN boxes: Swiftcast theft + reservation squatting
- The real reasons a dead multibox toon stayed on the floor: the Sage's **emergency-heal Swiftcast** didn't know a raise was pending — under raid healing pressure it burned Swiftcast on saves the instant it came up, and with hardcast raise off the raise waited for a Swiftcast that never survived to its turn. A pending raise now owns Swiftcast (a corpse outranks a low-HP save)
- **Reservation squatting between boxes fixed**: raisers reserved the corpse the moment a raise became a *candidate*, before the cast ever dispatched — so a box whose raise kept failing to go out re-reserved every frame and locked every other box out of the corpse indefinitely. Reservations now go out at actual dispatch, when the cast is real

### New — Alliance-raid raises + last-burst on the roster
- **Raises now reach the whole alliance**: the finder only scanned your own 8-man party, so a corpse in another alliance party was invisible even though raise spells can target any alliance member — the reason a Sage stood over a dead alliance toon doing nothing. When nobody in YOUR party needs a raise, the scan now falls back to dead alliance players (triage-ordered, instanced duties only, toggleable under Settings → General → Resurrection). Reminder: "Allow hardcast Raise" is OFF by default — with Swiftcast down, a raise waits for it unless you enable hardcasting
- **The Party Coordination roster now shows each toon's last burst** where "synced" used to sit: gold **BURST** while the window runs, "burst 34s ago" after, plain "synced" until a toon's first window — drift between boxes is visible at a glance

### Fix — Sage: Kardia works with two Sages in the party
- With a second Sage in the group, your Sage saw the co-Sage's Kardion on the tank, decided its own was already placed, and never put its Kardia up at all — the tank should carry BOTH (each Sage's Kardion heals independently). With a co-Sage present every Kardion check is now source-aware (only YOUR buff counts) and the trust-NPC inference shortcut is disabled (it can't tell whose invisible buff it's guessing about). Solo and single-Sage behavior is completely unchanged

## v0.1.27 — 2026-07-18

### Fix — All melee DPS: automation engagement + positional audit (the Monk lesson, generalized)
- **Every melee job now opens on automation hunt marks**: SAM, NIN, DRG, RPR, and VPR had the same dead-end the Pugilist did — beyond melee range a passive hard-targeted mark produced "No target" and nothing was ever queued, leaving the driver waiting forever. All five now keep their combo starter queued on the mark and fire the instant they're walked into reach. Manual play is untouched
- **Dead positional rules removed**: Dragoon's enforce-holds (all DRG positionals were removed in 7.0) and Viper's finisher hold (the Flanksting/Hindsting family lost its positionals in 7.05) could stall combos waiting for a position that no longer matters — both gone, verified against RSR's action data
- **Reaper keeps its real positionals (Gibbet flank / Gallows rear) but never deadlocks solo**: enforcement now only holds in a party, where positional movement can actually act — solo play (where the mover is disabled by design) casts through instead of burning time-limited Soul Reaver stacks waiting for nobody
- SAM and NIN came through the audit clean: real positionals, no holds, correct behavior

## v0.1.26 — 2026-07-18

### Fix — Monk/Pugilist: engages with automation drivers, positional hold removed
- A Pugilist on the Henchman bridge stood at its hunt mark doing nothing: beyond melee the module had no candidate for a PASSIVE mark (the engaged-enemy scan can't see it, and sub-15 there's no ranged tool or Meditation), and in melee an old positional rule could hold the opener with "Moving to rear" forever. The opener now stays queued on the automation hard target (it fires the instant you're walked into reach) — and the positional hold is gone entirely: **Dawntrail removed every Monk positional**, so nothing is lost and True North/positional settings no longer gate Monk GCDs

## v0.1.25 — 2026-07-18

### Fix — Black Mage: low-level ice phase now exits at full MP
- Round three from live testing: fire→ice via Transpose worked, but the ice phase then chain-cast Blizzard forever at full MP. Cause: the phase insisted on building to Umbral Ice III before anything else — and at low level Blizzard I only ever REFRESHES Umbral Ice I, so the exit could never be reached. The full-MP exit now comes first: MP restored = Transpose back to fire (sub-35) or Fire III as before at 35+. The complete low-level loop is confirmed working through the fire side; this closes the ice side

## v0.1.24 — 2026-07-18

### Fix — Black Mage: low-level fire↔ice ping-pong
- Round two from live testing: at low MP the toon alternated Fire-Ice-Fire-Ice forever. The game rule at fault: a plain Blizzard cast in Astral Fire only STRIPS the fire stacks — it does not grant Umbral Ice (only Blizzard III hard-swaps) — so the "transition" landed on neutral and the rotation opened with Fire again on a drained tank. Two fixes: the sub-35 fire→ice swap is now an instant Transpose (Blizzard-strip only as fallback while Transpose's recast rolls), and from neutral with under 7,200 MP the rotation now opens with ICE, never Fire. The loop is now: Fire ×N → Transpose → Blizzard refill ×N → Transpose → Fire ×N

## v0.1.23 — 2026-07-18

### New — Black Mage: Transpose in the low-level loop
- Leaving Umbral Ice by hardcasting Fire only REMOVES the ice stacks without granting Astral Fire — a dead 2.5-second cast and wasted MP, then a second Fire to actually start the phase. Below Fire III the ice→fire swap is now an **instant Transpose weave** that rides the refill Blizzard's cast tail (zero added latency), with the hardcast kept as fallback only while Transpose's 5-second recast is rolling. Fire III transitions at 35+ are untouched. Completes the sub-60 loop from v0.1.22: Fire ×N → Blizzard (refill) → Transpose → Fire ×N

## v0.1.22 — 2026-07-17

### New — Blue Mage: fleet Final Sting (v3.4 — the Coil finisher)
- **The Party Coordination window gains a FLEET STING button** (Ctrl-gated — it kills the stingers): plans how many toons need to sting from the boss's live HP and your Final Sting Calculator calibration (over-provisioned by a configurable safety factor; an uncalibrated fleet sends everyone), broadcasts the order, and shows you exactly who stings in what sequence before you press it
- **Staggered, not simultaneous**: stingers execute 3 seconds apart in a deterministic order, each one re-checks the boss first, and the moment the boss dies every later slot aborts and resumes its rotation — no wasted corpses. If a queued stinger dies, the order shifts up automatically
- **Safety rules**: participation is a per-toon opt-in ("Join fleet Final Sting orders", default OFF), the tank-role toon never stings, and one healer-mimic is always held back so Angel Whisper can raise the fallen. **Auto-trigger** in Coil T5 (25%) and T9 (15%) when opted in; T13 is manual-only (phase-dependent)
- **Fleet mimicry buttons** in the same window: Mimic Tank / DPS / Healer / Remove — one press, every BLU box applies it to itself

### Fix — Black Mage: sub-60 leveling actually casts Blizzard
- A low-level Black Mage (anything under Fire IV at 60 — including the whole sub-30 Thaumaturge band) spammed Fire until its MP ran dry and then just stood there: the low-level branch never checked MP and the ice transition was unreachable, so Blizzard never cast. Now it fires while MP lasts (RSR-matched floor: doubled Astral Fire cost + buffer) and Blizzards into Umbral Ice to refill, exactly like the high-level loop

### Fix — Blue Mage: manual mimicry actually casts with Auto Mimicry off
- A manual/fleet mimicry request with the Auto Mimicry toggle OFF found its target (another BLU works fine as a DPS source) but never cast — the dispatcher was re-checking the AUTO toggle and silently rejecting the cast, then the 4-second retry window blacklisted the innocent target. Manual requests now ride a toggle-free path, as the window always promised

### New — Blue Mage: co-op freeze→shatter (v3.6)
- With 2+ BLU on the bus, exactly ONE toon freezes (simultaneous Ram's Voices are wasted GCDs and Deep Freeze re-application builds resistance) and exactly ONE shatters — everyone else holds damage while a fresh freeze is on the pack, so nobody breaks it early. No shatter-capable toon in the fleet = nobody freezes at all
- **Pick the shatter toon yourself**: the Party Coordination window's BLU fleet section gains a "Shatter" dropdown — your pick outranks the automatic (alphabetical) election on every box within ~2 seconds, and "Auto" hands it back. Toons without Ram's Voice/Ultravibration slotted can't be picked
- The hold is time-bounded: if the shatter hasn't come within 5 seconds (owner's Ultravibration on cooldown, owner died), the fleet resumes damage instead of idling out the full 12-second freeze. A dead freeze-lead or shatter-owner re-elects within a second

### New — Countdown-synced pre-pull tinctures (LAN Phase 2)
- **Start an in-game countdown and every toon pots itself before the pull**: casters and healers at T-2s, everyone else at T-1.2s — one pot per countdown, cancelled countdowns never pot. Works fleet-wide: partied toons read the countdown directly; unpartied fleet members get the shared T0 over the LAN (with a clock-sanity guard)
- **Tinctures now work outside high-end content (opt-in)**: the auto-pot system silently required a savage/extreme/ultimate zone — in Coil clears, dungeons, and farm runs it never fired and never said why. A new Consumables toggle ("Allow outside high-end content") opens it up; the burst-window and pull-intent triggers are unchanged. This was the answer to "I have use-tincture on but never saw it pot"

### Polish — UI theme sweep
- The remaining windows moved onto the Daedalus gold/dark identity: Nav Control, Control, Missing, Training, Fight Summary, and the Action Feed now use the shared status palette (no more per-window greens and reds), section headers got the gold treatment, and fight grades run gold-S through red-D

## v0.1.21 — 2026-07-16

### New — Blue Mage: manually-cast Missiles now teach the Death Ledger
- The ledger only learned from casts Daedalus dispatched itself — hand-played Missiles taught it nothing. It now also observes YOUR manual Missile casts through the action-effect hook, which fires even on a full resist ("Gilgamesh takes no damage" = zero damage events, so watching damage alone would have missed exactly the Immune verdict). A cast the rotation dispatched is never double-counted
- **A missed Missile can't create a false Immune**: the packet's effect type is read directly — damage landed = Weak instantly, full resist/invulnerable = Immune, and a whiffed accuracy roll = no verdict at all (previously the untouched HP bar after a miss could brand a vulnerable species Immune, and the rotation would never probe it again). Field-verified against real log lines: a roll failure prints "The attack misses", true immunity prints "Full resist!" — the ledger tells them apart on the wire
- Once a species lands as Weak it stays **Weak forever** — later resists and misses can't flip it. The ledger display is now just the verdict (Weak/Immune), no confirm counter

### Fix — Nav Control: BMR AI on/off is now tracked
- The Nav Control panel showed the preset and config-push status but had no idea whether BMR AI mode itself was running — you could stare at all-green lines with /bmrai off (or wonder why it says nothing when it's on). BossMod exposes no query for this, so Daedalus now reads BMR's own "AI: On/Off" server-info-bar entry: the panel shows **BMR AI mode: ON** in green, a red "nothing moves until /bmrai on" when it's off, and an honest "unknown — enable Show DTR in BMR's AI settings" when the status-bar entry is hidden

## v0.1.20 — 2026-07-16

### New — Blue Mage: Missile cheese + the Death-Immunity Ledger
- **Missile chain**: in duties, big targets that aren't death-immune get Missile spam (50% of CURRENT HP per cast) down to a configurable HP floor, then the normal rotation finishes. Four Missiles = 94% of a boss gone
- **The ledger nobody published**: no public list exists of which bosses the death-family spells (Missile, Tail Screw, Launcher, Level 5 Death, Ultravibration — one shared immunity flag) actually work on. Daedalus now builds yours automatically: every Missile cast is a recorded probe — the target's HP tells the truth — and the verdict persists forever. Unknown bosses cost exactly one probe cast; known-immune bosses are never wasted on again. Clear old dungeons on BLU and watch the list grow in the BLU window (✓ vulnerable / ✗ immune, per zone)
- The intended loop: Missile-chain the vulnerable bosses, **Final Sting** the immune ones (the Solo execute pairs with this), with an invuln-phase safeguard — one later successful hit permanently corrects a false "immune"
- **The ledger lives in the Raid window** (it's per-duty aware): inside a duty you see that duty's verdicts inline — "Blue Mage — Death: Weak/Immune" per boss — and the full learned list sits below, grouped by zone, with the clear button

### New — Blue Mage: multi-BLU fleet coordination (v3)
- **Every BLU toon now advertises its capabilities on the LAN** — which coordination-relevant spells are slotted (DoTs, Moon Flute, Gobskin, Cactguard, Level 5 Death, Sticky Tongue, Avail…) ride the roster heartbeat, and every box deterministically elects the same owners with zero negotiation. A toon whose loadout lacks a spell can never be assigned it; solo or single-BLU play is completely unchanged
- **One owner per DoT**: with 2+ BLU on the bus, exactly one toon owns the bleed (Song of Torment — the status is shared, so a second caster was silently clobbering snapshots), one owns Mortal Flame (any recast REPLACES the permanent snapshot), one owns Breath of Magic. Non-owners skip those casts entirely; the bleed owner refreshes with a Bristle snapshot only when the DoT would otherwise drop, never overwriting a buffed snapshot with a plain one
- **Synced Moon Flute windows**: each toon announces when its burst pieces are ready, and the shared burst signal starts every window on the same tick. In T13 the fleet auto-splits into two groups 30 seconds apart, so half the party is never locked in Waning when a Gigaflare push needs Mighty Guard back up. Toggleable; solo Flute timing untouched
- **One Gobskin per fleet**: the barrier doesn't stack — the healer-mimic (250 vs 100 potency) wins the election, everyone else suppresses, and even the owner yields when a real SCH/SGE shield is already on the party
- **Cactguard the tank**: when BossMod forecasts a tankbuster within 5 seconds, one designated non-tank casts Cactguard on the tank (5% damage down — 15% if the caster runs tank mimicry). Works with a real tank or the tank-mimic BLU
- **Coil pre-pull checklist in the Party Coordination window**: inside T5/T9/T13 the window shows each utility slot's assigned carrier — Level 5 Death (T5 ×1, T13 ×2), Sticky Tongue (T9 ×2), Avail (T13 ×2) — green when covered, **red when the fleet can't cover it** so you fix loadouts before the pull, plus the T13 Flute stagger groups. The mechanics themselves stay manual by design
- Debug window (Blue Mage tab) shows the live owner election ("2×BLU bleed:me MF:Sierra India BoM:me …")

## v0.1.19 — 2026-07-12

### New — Blue Mage: SOLO role
- The Role dropdown gains **Solo** — the overworld/farm mode: **Basic Instinct first, then Mighty Guard on top** (Basic Instinct cancels the stance's damage penalty, so you tank AND hit at +100%), DPS mimicry, White Wind and Diamondback self-sustain, Goblin Punch as the 400-potency melee filler under the stance
- Picking Solo casts Basic Instinct + Mighty Guard **immediately, out of combat, on zone-in to a duty** — no first-pull GCDs wasted on setup. Basic Instinct is duty-only (the game refuses it in the open world), so overworld Solo runs at full damage without the stance; unsynced dungeon farming is where the BI+MG combo shines. The Solo option is **locked while you're in a party**, with a clear warning instead of a silently broken mode
- New **Solo reference loadout** for the Apply/auto-load buttons: the DPS kit with Basic Instinct, Mighty Guard (in place of Revenge Blast), White Wind (in place of Off-guard), Final Sting, and the freeze→shatter pair
- **Final Sting execute** (off by default): on the last engaged enemy at/below a configurable HP%, Solo role only — it kills your character and locks itself out for 10 minutes, so it's for finishing tough solo targets, never farm loops

### New — Blue Mage: Mimicry window (manual role control + REAL removal)
- A **BLU Mimicry window** pops up when you switch to Blue Mage (toggleable): **Mimic Tank / Mimic DPS / Mimic Healer** buttons that scan the area for a player of that role and cast on them — a fresh cast overwrites the current role buff, so switching roles never needs a removal. Works even with Auto Mimicry turned off, and (unlike auto) works inside duties with real players
- **Remove mimicry actually works now**: casting Aetheric Mimicry with NO target strips the buff (it can't target self) — the window's Remove button uses that trick, and the loadout Apply flow now removes the buff BY ITSELF instead of asking you to job-swap: press Apply, mimicry drops, the set swaps, auto-mimicry re-buffs you
- Auto-mimicry pauses 15s after a manual removal so it doesn't instantly re-buff you

### New — Blue Mage: Final Sting damage calculator
- The BLU window gains a **Final Sting Calculator**: calibrate it with one observed non-crit hit (an unbuffed Sonic Boom, or a real Final Sting test), then toggle buffs — Moon Flute ×1.5, Whistle ×1.8 (the sting is physical, so Bristle does NOT apply), Off-guard, Basic Instinct, Mighty Guard — and see the estimated sting damage as a guaranteed non-crit floor
- Enter a target's HP and a safety factor and it tells you **how many simultaneous stings the kill needs** — the planning math for Coil-style multi-BLU sting finishes. The calibration persists for the future fleet-sting automation

### Fix — All jobs: a toon left facing the wrong way now turns itself back
- When something external turns the character (BossMod dodging an attack, a movement tool), every targeted cast gets refused with "not facing target" and — with client auto-face unable to help — nothing ever rotated the toon back: one BLU run sat 27 seconds casting nothing. Facing rejections now trigger an immediate recovery that physically turns the character toward the target (throttled, never mid-cast), on top of the existing hard-target nudge
- Interrupted buffs already self-heal (the rotation re-casts anything whose status didn't appear — that part was working)

### Fix — All jobs: spamming the same spell no longer loses the queue window
- Re-queuing the SAME spell for the next GCD (Sonic Boom→Sonic Boom, Glare→Glare — every single-filler rotation) was rejected by an overzealous duplicate guard, wasting the early-queue window every time. On BLU it was visible as Sonic Boom and Water Cannon alternating every other GCD; on other jobs it just shaved reaction time off every repeat cast. Same-spell re-queue is now allowed inside the queue window only — the double-submit protection everywhere else is unchanged

### Fix — Blue Mage: third/fourth-field-run corrections
- **Self-buffs no longer double-cast** (Toad Oil went up twice back-to-back): a 2-second cast's buff appears a beat after the cast ends, and the very next decision still read "missing" — each self-buff now waits 5s after a cast before retrying (a genuinely interrupted cast still retries after that)
- **A movement-interrupted Mortal Flame no longer locks the spell out for a minute** — its safety latch (built when the DoT's status id was unverified) shrank from 60s to a 5s latency guard now that detection is field-proven
- **Recast-cooldown spells can't double-fire in the queue window** (Matra Magic cast twice back-to-back, burning the 120s cooldown for one hit of value): the same-spell requeue exemption now applies to plain fillers only
- **Breath of Magic actively turns you toward the target**: after a dodge left the toon mis-faced, the self-cast cone just waited (nothing rejects a self-cast, so nothing triggered the turn-around) — 8 dead seconds. Wanting to cast it while mis-faced now physically rotates the character at the target first
- **Surpanakha never presses at GCD-idle anymore** — a press with no GCD rolling just delayed the next cast (a clip for 200 potency); it now weaves only inside real weave slots
- **Action log names the right cast**: a queued next-spell submit could overwrite the previous cast's pending log entry before it flushed, labeling it with the wrong name (a Toad Oil showed as "Bristle", then as "Mighty Guard"). Committed casts now flush both on the in-window path AND at GCD-idle, and dropped queue submits are discarded instead of logging phantom casts — all jobs

### Fix — Blue Mage: second-field-run corrections
- **Bristle's boost now always lands on the DoT it was cast for**: while the boost is armed, every other damage cast — including oGCD weaves, which are spells too — holds until the snapshot fires (a run showed three Bristles and zero Breath of Magic, the boosts dying on Glass Dance and Rose)
- **Surpanakha can actually chain now**: charge-based abilities are exempt from the 1-second same-action repeat guard, so back-to-back presses go through (the game's own charge count is the real limit)
- **Toad Oil** no longer pre-buffs in the open world — it casts in combat/duties only

### Fix — Blue Mage: first-field-run corrections
- **Breath of Magic and Bad Breath now check that you're actually FACING the target** — they're self-anchored cones the game never auto-turns for, and a wrongly-faced toon spammed Breath of Magic twelve times into empty air. A per-target latch also caps it at one cast per 10s no matter what
- **Cold Fog** no longer burns its 90s cooldown on a pack that's about to die
- The Debug tab now says **why Basic Instinct/Toad Oil are holding** ("held — party present") instead of silently skipping

## v0.1.18 — 2026-07-13

### Changed — Party invites moved to Charon
- The invite buttons are gone from the LAN party window — party invites now live in the companion [Charon](https://github.com/ofnature/Charon) plugin (Group Management), which can invite the whole fleet in one click. The LAN window is now a pure status/coordination display; all its other tools (HP bars, roles, burst, tank swap, target modes, scramble) are unchanged. The roster Daedalus shares with Charon now carries the addressing its native invites need.

## v0.1.17 — 2026-07-11

### New — Farm mode: mounted travel
- Farm toons now mount up for long legs (spot-to-spot and back-to-spot travel): Mount Roulette by default or a specific mount of your choice, flying where the zone allows it, with clean dismount-before-engage. New Travel section in the Farm window (mount mode, distance thresholds, acquisition scan radius, fly toggle)

### Improved — Auto tank swap: real buster stacks only
- The stack-count auto-swap trigger now recognizes actual "damage taken increased" stacking debuffs (the Vulnerability Up family, built from game data) instead of counting any stacked status on the co-tank — no more swaps armed by unrelated stacking effects. Fight-specific exceptions can be registered per territory

### New — Blue Mage: full support for the standard solo/farm loadout
- The rotation now actually uses the whole 24-slot kit: **Bristle-snapshotted DoTs** (Breath of Magic upkeep, Mortal Flame cast exactly once per target), **Matra Magic** on cooldown, **Cold Fog → White Death** (armed when something is about to hit you; getting hit unlocks 15s of instant 400-potency spam), **Bad Breath** once per pack, and off-cooldown weaves of **Feather Rain, Glass Dance and Both Ends**
- **Surpanakha** dumps all 4 charges strictly back-to-back — the rotation refuses to weave anything else mid-dump, since any other action drops the stacking buff
- **Freeze → Shatter**: The Ram's Voice freezes the pack, Ultravibration instantly KILLS everything frozen around you. All other damage is held between freeze and shatter (damage breaks the freeze), freeze-immune packs are detected once and skipped for the rest of the fight. Min-target slider in Settings → Blue Mage → AoE
- **Basic Instinct** (+100% damage while solo — the farm multiplier) and **Toad Oil** (+20% evasion) are kept up automatically in solo/tank play
- Healer role rounds out: **Pom Cure** on the most injured ally (only with the healer mimicry — it's a 100-potency joke without), **Gobskin** barrier upkeep, **Exuviation** cleanse
- Moon Flute's Waning Nocturne lockout is now understood everywhere — the rotation idles through it instead of pushing casts into a locked-out player

### New — Blue Mage: Moon Flute burst window (opt-in)
- With **Moon Flute burst window** enabled (Settings → Blue Mage → Damage, OFF by default), the rotation fires Moon Flute when every slotted big cooldown is ready — Matra Magic, Rose, Both Ends, Glass Dance, Feather Rain, Surpanakha at 4 charges — then runs the buffed burst through the normal priority chain
- Inside the window, Breath of Magic and Mortal Flame are deliberately re-snapshotted (a Flute-buffed DoT beats an unbuffed one), utility casts like Cold Fog are suppressed, and the 15s Waning Nocturne lockout afterwards is waited out cleanly
- A time-to-kill gate holds the Flute when the pack is about to die (configurable, the "don't Trick a dying pack" rule at 10× the cost)

### New — Blue Mage: one-click role loadouts
- The Missing window's role checklists grew an **Apply learned spells** button — it replaces the active 24-slot set with that role's Blue Academy reference loadout, skipping spells you haven't learned (uses the game's own spellbook Load machinery; disabled in combat and inside duties)
- The game refuses spell-set changes while **Aetheric Mimicry** is active, and the buff genuinely cannot be cancelled (not by right-click, /statusoff, or any plugin — only a job change drops it). So a blocked apply now waits up to 30 seconds and tells you exactly what to do: swap jobs for a second to drop mimicry, and the set applies the instant you're back — then auto-mimicry re-buffs you
- Optional **Auto-load role loadout** setting (off by default): changing the Role dropdown swaps the spell set automatically once you're out of combat and outside a duty. Leave it off if you run hand-built loadouts — it replaces the whole set

### New — Companion-plugin bridge grows vitals and a cross-machine relay (for Charon)
- The LAN roster IPC now includes each toon's **HP and entity id**, so a companion healer plugin can watch fleet vitals across machines (Charon's Heal Watch)
- New **generic plugin relay**: companion plugins can publish messages to their siblings on every game client — including two clients on the same PC — via `Daedalus.Relay.Publish` / `Daedalus.Relay.Message`, ferried over Daedalus's LAN transport (Dalamud's own IPC can't cross game clients)

### Fix — Settings checkboxes now apply immediately (all jobs)
- Every checkbox in Settings saved BEFORE writing your change: the running rotation kept the old value (and so did the settings file — a plugin reload could even revert the click) until some other setting was changed. Found via Blue Mage's Auto Mimicry ignoring its toggle; the fix applies to every checkbox in every job section

## v0.1.16 — 2026-07-10

### Fix — Healers anchor on the MAIN tank in two-tank parties
- With two tanks in the party, Kardia (and every other tank-anchored healer behavior — Sage tank oGCDs, Kerachole/Haima anchoring, Earthly Star placement, defensive targeting) picked whichever tank sat first in the party list, which could be the off-tank. "The tank" now resolves to the main tank: the one the biggest engaged enemy is targeting (so a trash mob on the off-tank can't outvote the boss), with the Party Coordination window's off-tank designation breaking the tie before the pull
- Bonus: because aggro reality wins, Kardia automatically follows coordinated tank swaps — after a swap it re-homes to the new boss holder within a few seconds

## v0.1.15 — 2026-07-09

### Maintenance — Backend maintenance
- Internal coordination-layer cleanup; no gameplay changes

## v0.1.14 — 2026-07-08

### New — Coordinated tank swaps (all four tanks)
- Two Daedalus tanks now hand the boss off cleanly: the incoming tank pops a personal mitigation, announces the swap, and Provokes only after the current tank confirms; the current tank Shirks the moment the boss turns. No cross-Provoking — the tank that just gave aggro away is barred from snatching it back, and the designated off-tank never grabs the boss outside a coordinated swap
- Trigger it from the **Swap tanks** button in the Party Coordination window (works pressed on any box, reverses direction automatically on repeat presses), or opt into **auto-swap on buster stacks** with a configurable stack count. Everything is opt-in: Settings → Tanks → Shared → Tank Coordination, on both tank boxes
- New per-toon **tank role** setting (Main tank / Off-tank / Auto) — the tank analog of the healer role preference; Auto follows the Party Coordination window's off-tank picker
- The new shared tank settings page also surfaces previously hidden knobs: Auto Provoke + delay, Auto Shirk, and the defensive/invulnerability stagger windows

### New — One-click multibox grouping
- An **invite button** appears next to any roster toon not in your party — it uses the game's native invite (multi-word names and cross-world within your data center both work, unlike the /invite text command)
- **Party-group dots**: a colored dot between name and job shows which toons share an actual in-game party — same color, same party
- Companion-plugin bridge: Daedalus now exposes its LAN roster over IPC (`Daedalus.Party.GetRosterJson` / `GetTrustListJson`) for helpers like Charon

### Fix — Same-machine coordination actually connects
- Coordination messages (tank swaps, heal/raise reservations, defensive staggering) never worked between two game clients on the SAME PC — the LAN layer assumed local delivery happened elsewhere and dropped its own machine's traffic. Multiboxing on one machine now coordinates identically to cross-machine setups. (This is what made the tank-swap button look dead on first try)

### Fix — Blue Mage pre-flight hardening
- Spells missing from the active set are now skipped cleanly everywhere (previously an unslotted Aetheric Mimicry could burn the retry logic through every party member), Diamondback no longer start-cancels its cast while moving at panic HP, and Aetheric Mimicry is never cast inside a duty — the buff is permanent until recast, so grab it in town before queuing; the Missing window says exactly that when you forget
- The Missing window's spellbook checklist now renders real check/dot/cross icons (the old glyphs showed as "=" boxes) and labels partially-ready spells "learned, not slotted"

## v0.1.13 — 2026-07-08

### Fix — Settings: job validation chips match reality, update checker reads fresh and shows your version
- The per-job validation chips in Settings had fallen behind: Scholar, Dragoon, Black Mage, and Summoner all completed their full in-game validation passes but still showed "untested"/"pending" — now marked **validated**. Bard moves to **pending** (real mid-level pass done, higher-level milestones remain) and Sage moves to **pending** until the new Kardia behavior gets its live run
- "Check for Updates" could read a cached copy of the version manifest for up to ~5 minutes after a release, and its "Up to date" label printed the *remote* version — so right after an update it could claim "up to date (v0.1.11.0)" while you were already running v0.1.12. Every check now fetches fresh, and "Up to date" shows the version you're actually running

## v0.1.12 — 2026-07-07

### Improved — Party Coordination window: mock-parity layout, scrambled machine names, sturdier mode sync
- The burst readiness strip is now a proper bordered panel with per-toon lightning pips and a gold **Force burst now** button; the status summary line is mode-aware (e.g. `Focus: 2/3 DPS on Gate Sentry · Romeo Delta down · MT holds boss`), rows show a gold `→ focus` marker for DPS actually on the party focus target, dead toons get a dark DEAD bar with a red role chip, and latency sits flush right
- **Scramble Names** now also covers machine names (hostnames become Greek places like `Olympus`, `Delphi`) and the alert feed — alerts substitute toon aliases at display time, so even alerts that fired *before* you flipped the toggle are covered in screenshots
- Two sync robustness fixes: switching the target mode back to **None** is re-announced for a few seconds so a single lost network packet can't leave other PCs enforcing a dead mode, and the targeting override now applies/clears immediately on job changes or login instead of waiting for a zone change

### Fix — Sage: Kardia no longer chain-casts when the tank leaves, and actually moves to hurt allies
- When the tank left the zone mid-session (left party, disconnected, teleported away), the Sage would re-cast Kardia every couple of seconds forever instead of settling on a fallback target. The internal "Kardia is on the tank" lock was only ever cleared on a zone change — never when the tank itself disappeared — so the rotation kept asserting a placement that no longer existed while churning targets underneath. The lock now drops when its bearer dies (instantly — the buff strips on death) or has been gone for a few seconds, and every new placement locks onto its actual target so one cast settles it
- Kardia's smart swap now really works: with "Kardia swap" enabled, Kardion moves to the most injured party member below your swap threshold during combat, then returns to the tank once they've recovered — respecting the 5s swap cooldown so it never thrashes. This logic existed as a setting but was never wired into the rotation; Kardia was tank-or-nothing in practice
- New fallback order when there is no tank at all: the hardest-hitting DPS ally (ranked by the built-in parser mid-fight — they're holding the aggro), then yourself. Previously it churned on whoever was lowest HP at that moment

## v0.1.11 — 2026-07-07

### New — Party Coordination window: party-wide target modes, alerts, and burst control
- The LAN Party Coordination window is now a control surface, not just a roster. **Target modes** steer the whole party's targeting from one place: **Focus** (everyone burns one enemy you pick — click it in the window or use your in-game target — and ignores adds), **Split** (DPS spread across the pack, balanced by time-to-kill so everything dies together), and **Kill Adds** (DPS and a designated off-tank peel to adds). The Main Tank is never pulled off the boss — that's a hard guarantee; nominate an off-tank explicitly if you want one moving to adds
- New at-a-glance signals in the window: an **alert feed** (all-healers-down, tank swap, add spawn, raise incoming), a **DEAD** flag with a raise marker, per-toon **burst-ready pips** plus a **Force Burst** button to align a burst on demand, and a **target-agreement** line showing whether your DPS are focused or split and who's off-target

### Fix — Samurai: throws Enpi when knocked out of melee instead of idling
- When Samurai was pushed out of melee range (knockback, a mechanic, or repositioning) it just stood there doing nothing until it walked back in, dropping GCDs the whole time. It now throws Enpi to keep the GCD rolling until it's back in melee — the same ranged-filler behavior Ninja already has with Throwing Dagger, and it uses the enhanced Enpi proc (from Hissatsu: Yaten) when that's up. In melee nothing changes: the check is position-based so it never diverts a real combo to Enpi while you're in range

## v0.1.10 — 2026-07-07

### Fix — Sage: Kardia now lands on a real-player tank (multibox/party)
- Kardia would get stuck on the Sage and never move onto a live party tank — it worked in Trust but silently failed with a real tank. The two status IDs Kardia uses to tell "is Kardia on me" apart from "is Kardion on my target" were swapped, so when Kardia sat on the Sage the rotation wrongly concluded it was already on the tank and suppressed every placement. Corrected the IDs; Kardia now tracks and places on the tank the same way in parties as it does in Trust

## v0.1.9 — 2026-07-05

### New — low-level Gladiator/Marauder: walk to mobs you can't reach (pre-Lv15)
- Below level 15 a tank has no ranged attack (Shield Lob/Tomahawk unlock at 15) and no gap closer — so a Gladiator facing a parked ranged or caster mob just stood there with no way to gather it. Tanks now walk into melee on the engage target when they have no ranged tool, using the same range-keeping movement melee jobs use (walk-in only, yields to BossMod, respects the vNav flex dead-band). At 15+ nothing changes — the ranged attack gathers as before. Toggle in Control → Tank ("Walk To Target (pre-Lv15)", on by default); Why Stuck names the state while walking

### Fix — Summoner: Crimson Strike was never used (Lv86+)
- Crimson Cyclone's melee follow-up was missing from the rotation entirely — every Ifrit phase dashed in with Cyclone and walked away leaving the free instant unspent (caught in the first SMN validation run). Crimson Strike now follows Cyclone whenever the Crimson Strike Ready buff is up and the target is in melee reach; if a knockback throws you out after the dash, the follow-up waits until you're back in range instead of jamming the rotation. It also fires the very GCD after the dash (the only one guaranteed in melee) instead of letting a Ruby Rite cut in line

### Fix — Summoner: demi summon no longer fires mid-primal, and Phoenix is never mistaken for Bahamut
- Right after summoning a primal there's a 1–3 second gap before the pet lands where the gauge reads "nothing to do" — the demi summon fired into that gap, burying Phoenix inside the Garuda window it had just opened (Brand of Purgatory interleaving Emerald Rites in the validation logs). The demi entry now waits out the pet arrival
- The demi-type detection latched once at summon start and a wrong read never corrected itself — one window submitted Enkindle Bahamut and Deathflare while the game was actually in Phoenix, losing the Rekindle heal. Detection now re-checks the Astral Flow button live every frame and corrects itself the moment it names a phase

### Fix — Ninja: Rabbit Medium at pull open + honest uptime numbers
- Two Rabbit Mediums in three level-60 pulls, both at pull start: a hand sign could submit 0.3 seconds after the previous one (the 0.5s mudra recast sits inside the queue window, so the "GCD ready" check passes almost immediately), racing the game's combo tracking into an invalid sign. Signs now pace at the real mudra recast — clean sequences were already spacing 0.7–0.8s, so nothing slows down
- Kassatsu could weave in *between* hand signs, which flips the state the sign resolver reads mid-sequence and derails the remaining signs (the second Rabbit's cause). It now waits for the sequence to finish — the next window picks it up and the enhanced ninjutsu follows as intended
- The uptime counter credited each mudra sign only its 0.5s recast, though signs physically can't chain faster than ~0.75s — frame-tight Ninja play read as 75–83% "uptime" and sent people bug-hunting. Sub-second GCDs now credit their real achievable cadence, so Ninja percentages finally mean what they say

### Fix — Ninja: Trick Attack no longer burned on dying packs
- Trick Attack / Kunai's Bane kept landing on mobs seconds from death at the end of a pull — a +10% window on a dying pack wastes the 60-second cooldown. The rotation now estimates the pack's time-to-kill from the recent damage rate (the same logic that holds the Machinist Queen) and holds the burst when the pack is about to melt; Shadow Walker lasts 20 seconds, so the buff rides through the transit and Trick opens the **next** pack at full value instead. Tunable in Ninja config ("Trick Min Pack TTK", default 6s, 0 disables)
- A second guard covers what the damage-rate estimate can't see: after a boss add-phase (boss untargetable, damage flat) the estimate resets, and Trick landed on a boss at 0.25% HP one second before the kill — Trick now also holds when the target itself is nearly dead ("Trick Hold Target HP", default 5%, 0 disables)

### Fix — Dragoon: combo died at step 2 from level 96 (whole dungeons of True Thrust → Disembowel)
- At level 96 the second combo hits upgrade — Disembowel becomes Spiral Blow and Vorpal Thrust becomes Lance Barrage — and the game reports the upgraded id in the combo state. The combo tracking didn't know the new ids, so from 96 on every combo reset after the second hit: no Chaotic Spring, no Heavens' Thrust, no positionals, no Drakesbane, entire dungeons of two-hit combos (caught at Lv100, 46–74% uptime). Both upgraded ids now drive the combo everywhere they're read, including Life Surge's "big hit next" timing. Same class of bug as the earlier 4th/5th-hit fix, one step earlier in the chain

## v0.1.8 — 2026-07-05

### New — Boundary camping: melee positionals become a short hop (experimental, OFF by default)
- Opt-in via Nav Control → "Boundary Camping (experimental)": melee stands just inside the required flank/rear zone, right next to the 135° boundary between them — so when the rotation swaps from a flank positional to a rear one (Armor Crush ↔ Aeolian Edge), the character hops ~2 yalms across the line instead of running a quarter circle around the target. A bias slider (0–30°, default 10°) tunes how far inside the zone to stand
- With Auto-Manage BMR AI on, BossMod is told "any positional" for melee while camping is active — BossMod keeps range and dodges, Daedalus owns the standing angle. The hop may run while BossMod's AI is merely follow-steering, never during live danger
- Ninja is the pilot job; other melee stay on their current movement until validated. Ships OFF while the movement cadence is field-tested — leave it off if you see any movement misbehavior

### Fix — Dropped GCDs recover ~3× faster (knockback-heavy bosses)
- When the game accepts a queued weaponskill but then drops it at fire time — a knockback or the boss strafing out of reach at the exact rollover instant — the rotation used to sit on the dead queue for up to 0.6 seconds before retrying. It now detects the drop within a tenth of a second of the GCD reading Ready and resubmits. On knockback-heavy bosses this was worth several percent of uptime ("submitted but not cast" entries in the debug log are this event)

### Fix — Smoother chasing of moving packs
- While chasing a pack that's running to its camp, movement re-pathed up to three times a second toward destinations centimeters apart — visible micro-jerks. The arbiter now remembers where it last sent you for a second and skips near-identical re-paths; genuine direction changes still go through instantly

### Fix — Movement no longer fights BossMod (screen stutter during dodges)
- Daedalus pathing and BossMod's AI dodging were steering the character at the same time: BossMod pauses itself whenever a vnavmesh path runs, so every short Daedalus move interrupted the dodge mid-step, then BossMod snapped back the moment the path ended — a visible tug-of-war stutter near AoE telegraphs. A new movement arbiter now yields the character to BossMod whenever it's dodging or danger zones are up (plus a short cooldown after they clear), and rate-limits Daedalus's own path submissions so no movement source can machine-gun vnavmesh. Kill-switch in Nav Control ("Yield movement to BossMod", on by default), with a live status line showing who owns movement and why pathing is held
- Casters now also hold hard-casts while BossMod's AI is actively steering — its input-injection movement was invisible to the "am I moving" check, so casts could start mid-dodge and get interrupted

### Fix — Ninja: removed the special burst movement (the worst stutter case)
- Ninja was the only job with a second movement driver — a dedicated "burst approach" that walked into melee during Suiton prep and canceled the regular positioning path to do it. At the melee boundary the two drivers flip-flopped every frame (cancel, re-path, cancel), the exact stutter loop players saw. The burst approach is gone; Ninja now uses the same max-melee range keeping as every other melee job, which already walks into range for Kunai's Bane (requires "Maintain max melee", on by default). The "Burst Melee Approach" toggle is removed

### Fix — Black Mage: rotation idled for a minute+ "Waiting for MP"
- Umbral Ice no longer restores MP over time on the current patch — the refill happens when you **cast** an ice spell (a Blizzard or Blizzard IV at Umbral Ice III refills the whole bar). The ice phase still waited passively, so a pull entered with 3 leftover Umbral Hearts (Blizzard IV skipped) and a Despair-emptied bar just stood there while natural regen crawled — 60–90 second freezes in Origenics, one pull at 21% uptime. The ice phase now casts Blizzard IV (Blizzard below Lv58, Freeze in AoE) to trigger the refill instead of waiting
- The "go back to fire" gate also demanded a 99% bar — one regen tick more than a stalled bar ever reaches ("Waiting for MP (98%)" for 24s+). It now transitions at 9600 MP, matching RSR

### Fix — abilities no longer starve while the rotation is stalled (all jobs)
- Off-GCD abilities only fire in the weave window during a rolling GCD — so whenever the GCD chain stalled (like the Black Mage MP freeze), every ability starved with it: Lucid Dreaming couldn't fire to fix the very MP shortage causing the stall, and defensives sat idle too. If the GCD sits unused for 1.5 seconds, the weave window now opens so abilities keep flowing during a stall

## v0.1.7 — 2026-07-04

### Fix — Bard: DoTs no longer allowed to fall off before Iron Jaws (below Lv56)
- Windbite and Venomous Bite were only recast after the DoT fully dropped, which in practice meant 3–8 seconds of DoT downtime every 45-second cycle (detection lag plus queue position). Below Iron Jaws the recast IS the refresh — it now fires when 3 seconds remain, keeping both DoTs rolling continuously through the leveling range. Caught in a Lv49 Aurum Vale log

### Fix — Melee sometimes refused to walk into range (all melee jobs)
- The walk-into-melee movement resolved its target through checks that ask the game "can I attack this?" — a probe that falsely says no while the mob is still out of range, which is exactly when you need to walk in. When it misfired, the character just stood there (with BossMod AI enabled its movement masked the gap, which made it look intermittent). Movement now falls back to your actual hard target with a probe-free check — a live, targetable, hostile mob is enough to walk toward. Applies to max-melee range keeping on every melee job, plus Ninja's burst approach. Combat targeting keeps the probe (it's what stops attacks on story allies)

### Fix — Black Mage: rotation froze trying to hard-cast Thunder without its proc
- Every Thunder spell now requires the Thunderhead proc, but the ice phase kept an old "hard cast Thunder" fallback for when the DoT lapsed without a proc — the game refused every attempt ("Cannot use yet") and the rotation sat on it, freezing the GCD until the next phase swap granted a proc. Caught live in The Aitiascope ("Stuck — Thunder IV: ActionStatus 572"). The fallback is gone; the DoT now waits for the next Thunderhead and fillers carry the rotation. All six Thunder variants also gained a dispatch-level proc gate so nothing similar can slip through again, and refusal code 572 now shows a plain-word label in Why Stuck

### Fix — Debug window: opening it mid-duty showed frozen "Idle" state
- The flag that turns on per-frame debug-state reporting lived on the saved settings object, but rotations run on a snapshot copy that only refreshes on zone or settings changes — so opening the Debug window mid-dungeon showed factory defaults (DPS State "Idle", Target "None", Engaged 0) for every job until something happened to refresh the snapshot. Same root cause as the v0.1.3 automation on-switch fix; the flag is now process-wide and the window reports live state the moment it opens

### Fix — Dragoon: Rise of the Dragon watched the wrong buff (Lv92+)
- The Dragonfire Dive follow-up was gated on Draconian Fire — the combo buff from your 5th combo hit — instead of Dragon's Flight, the buff Dragonfire Dive actually grants. The follow-up only fired when your combo position happened to line up with the dive, wasting part of every 2-minute window. Found during the Lv90 validation run, fixed before it ever went live at 92. The stale Life of the Dragon status id was corrected in the same pass (RSR-verified)

## v0.1.6 — 2026-07-04

### Fix — Parser: DoT damage was invisible (the game moved the tick channel)
- DoT ticks never reached the parser — the packet category the whole community documents for them (and that parsers like ACT read off the network) now only carries out-of-combat regen inside the game client. A live packet-capture session found the real channel, and it's better than the old one: the game reports each tick **per caster**, so your Biolysis/Dia/Thunder damage lands on your row exactly — no estimating. In the validation run, a quarter of Scholar's damage had been missing from the meter
- Row tooltips show the DoT share explicitly ("· DoT 132.1k"), and the parser's (?) tooltip now reports the tick pipeline's health — if a future game patch moves the channel again, it says so right there instead of silently undercounting
- For the curious (or the next patch): a "Raw packets" toggle in the Debug window's Debug Log tab dumps the raw combat packet stream — off by default, it's a firehose

### Fix — Scholar: stop hoarding an Aetherflow stack in dungeons
- Scholar always held one Aetherflow stack back "for emergencies", which is trial/raid tuning — in dungeon content it just meant one fewer Energy Drain per cycle, every cycle. Dungeons now spend every stack (Energy Drain damage beats a hypothetical emergency Lustrate that trash packs never need); trials keep 1 in reserve and high-end keeps 2, and your own saved value still wins if you've set one

### Fix — melee no longer freezes staring at a story ally
- Duty NPCs that walk with you through story dungeons (and quest-battle allies) could be picked as melee targets — the rotation would path to them, face them, and stall for 10+ seconds until a real enemy wandered close, because the game refuses every attack on them. All enemy scans now run the same attackability probe the targeting service already used elsewhere. Caught as repeated 14-second Dragoon idle windows in Trust runs

### Diagnostics — "why is it stuck" now names the exact refusal
- When an action can't fire, the Why Stuck tab shows the game's raw refusal code with a plain-word label (out of range, line of sight, not facing, not unlocked, GCD rolling…) instead of the bare word "ActionStatus"

## v0.1.5 — 2026-07-04

### New — Farm mode (work in progress)
- Grind an item from specific mobs, hands-free: pick the item (search by name), a target count, the mobs, and one or more farm spots — then Start. Daedalus kills your mobs around the spots, roams between them while waiting for respawns, and stops with a chat summary the moment the target count is in your bag. Everything stays in one zone — no teleporting
- **Pulls like a player**: walks to ranged tag distance, stands still, tags the mob, and kills it while it runs in — melee finishes on arrival, and anything that aggroed you gets cleared before the next pull. Kits with no ranged attack walk to melee after a short tag window
- **"Find droppers"**: after picking the item, one click looks up which mobs drop it (GarlandTools — the same data Monster Loot Hunter shows) with level and zone. Clicking a dropper adds it to your kill list, **flags its spawn on your map** (any zone), and adds a farm spot automatically when it lives in your current zone. Manual setup still works: target a mob → "Add current target", stand at the spawns → "Add spot (my position)"
- Enable the Farm button under Settings → General → Farm ("Show Farm button on main window"); a green dot marks an active run. Requires vnavmesh for movement
- The mob/spot list is session-only for now (not saved on logout) — saved farm profiles are planned next (see docs/farm-mode.md)

### Fix — Scholar: Energy Drain finally flows (gauge was read from the wrong memory)
- The Aetherflow stack reader (and the Fairy Gauge reader) read raw bytes at the wrong offset of the job gauge — the count was garbage, so Energy Drain never fired and Aetherflow/Fey Union decisions ran on wrong numbers. Both now read the proper gauge fields. In a dungeon run this alone is roughly 9-10 Energy Drains per minute of Aetherflow cycle that Scholar was leaving on the table
- Dungeon tuning: Art of War now requires 3 enemies (2 hits = 280 potency vs Broil's 310 — a pure loss with no utility rider), and Sage's Dyskrasia likewise stays at 3 (340 vs 380). Astrologian keeps its 2-target AoE (Gravity actually beats Fall Malefic there) and White Mage keeps 2 for Holy's stun

### Fix — Bard: Quick Nock / Ladonsbite were fired at yourself
- The AoE filler was dispatched at the player, but Quick Nock and Ladonsbite are targeted 12y cones (they require an enemy target) — the game refused every attempt ("invalid target" spam) and packs fell back to single-target shots. The cone now fires at the current enemy like Wide Volley/Shadowbite already did. This was costing Bard its entire AoE filler in every pack since the AoE rotation shipped

## v0.1.4 — 2026-07-04

### New — Questionable kill quests work without any combat module
- Questionable only targets kill-quest mobs when one of its combat modules (RSR/Wrath/BossMod) is configured — without one it walks to the objective and waits forever. Daedalus now reads Questionable's quest-step data directly: while a kill step is active it starts the rotation AND picks the targets itself — enemies already attacking you first, then **only mobs the game has flagged with the gold quest icon** (the same marker you see over objective mobs), so unrelated camps never get aggroed. Next mob when one dies, stopping the moment the step completes. Zero Questionable configuration needed; if you do set its combat module to "Rotation Solver Reborn", its exact quest-mob targeting takes over seamlessly
- **Aggro cleanup**: leftovers that are still hitting you after the kill objective completes — or mobs that aggro while Questionable walks you through a camp — get killed before the rotation releases, instead of following you across the map as a train
- **Flagged mobs are a standing kill order**: kill objectives don't always line up with the quest step Questionable reports (it can sit at "step completed" with 4/8 mobs still marked). While Questionable is running, any gold-icon mob in range now gets killed, one at a time, until no icons remain

### Fix — no more wasted DoTs on dying enemies (all jobs)
- Caught in a Scholar log: Biolysis applied to a mob at 4,550 HP that died two casts later — the DoT never ticks enough to beat just casting filler. DoT application now checks the target's estimated time-to-kill (RSR parity) and skips enemies about to die; fresh pulls are never skipped since their time-to-kill is unknown. Applies to every DoT that uses smart target selection — healer DoTs, Bard's Iron Jaws spread, Blue Mage bleeds. New toggle + threshold under Settings → General → Targeting ("Skip DoTs on dying enemies", default on, 10s)

### Fix — Scholar: Summon Seraph no longer burned at full health
- The default Seraph strategy was "on cooldown", so it fired seconds into a pull with nobody hurt. New default is "save for damage" (fires when average party HP drops below the Seraph threshold), and existing configs are migrated automatically — if you deliberately want on-cooldown Seraph, re-pick it once under Scholar settings and it sticks

### Fix — AoE spells no longer flicker to single-target mid-pack (all jobs)
- Caught in a Scholar log: Art of War hitting 5 enemies, then a lone hardcast Broil, then Art of War again — repeating. The AoE enemy count ran a line-of-sight raycast against every mob, which flickers at pack edges over uneven dungeon terrain, momentarily dropping the count below the AoE threshold. Point-blank AoE isn't blocked by bodies or props, so the hit count no longer raycasts (targeted-AoE counting already worked this way) — mid-pack AoE stays AoE

## v0.1.3 — 2026-07-04

### New — Automation bridges, round two: AutoDuty + auto-engage
- **AutoDuty** runs now auto-start the rotation — no more manually enabling Daedalus before a farming session. This also covers Henchman's duty hunt-log marks ("Solo Unsync Duty" / duty-support dungeons): Henchman hands those dungeons to AutoDuty, so Daedalus follows AutoDuty's running state and fights inside the instance
- **Automation now opens on passive marks**: hunt-log and quest mobs usually won't attack first, and Daedalus previously waited for combat to start — so Henchman would target a mark and both plugins would stare at it forever. While automation is driving, a live attackable hard target now counts as "engage": Daedalus fires the opener the moment the driver targets the mob (and waits politely while you're mounted). Manual play is unchanged — Daedalus still never pulls on its own
- The main window and overlay now show **who's driving** in gold next to the duty label — "Dungeon · Henchman" (or AutoDuty / Quest) — and the Debug window's Why Stuck tab gained an "Automation" line (override held? engaged? waiting on what?) plus a build stamp in the header

### Fix — the v0.1.2 bridges could switch Daedalus on but not make it act
- Rotations read an internal snapshot of the settings (the duty-tuning overlay), and the automation on-switch never reached that snapshot — so Questionable/Henchman would report the rotation "started" while every module still saw itself as off. The switch is now visible to the rotation the same frame it flips. Validated end-to-end on overworld hunt-log farming: marks get targeted, opened on, and killed, and the task advances on its own

## v0.1.2 — 2026-07-04

### New — Questionable & Henchman automation bridges
- Daedalus can now be driven by the **Questionable** quest plugin for kill quests. Set Questionable's combat module to "Rotation Solver Reborn" — Daedalus answers the same plugin-to-plugin calls, so Questionable targets the quest mobs and starts/stops the rotation around each fight automatically. No setup in Daedalus needed; your Enable switch and saved settings are untouched (automation-driven combat shows as "Enabled (Auto)" on the main window)
- **Henchman** hunt farming works too: while a Henchman task is running (BumpOnALog hunt logs, OnYourMark hunt bills, Bring Your A/B Game rank farming), Daedalus runs the rotation automatically — Henchman targets each mark and handles the travel, Daedalus does the killing. Rotation starts when the task starts and stops when it finishes; no Henchman configuration needed (its "Auto Rotation Plugin" setting can stay on anything)
- Safety: if automated combat somehow lands on a striking dummy, Daedalus drops the target and stops the automation-driven rotation instead of hitting the dummy forever (manual dummy practice is unaffected)
- If the real Rotation Solver Reborn plugin is loaded, Daedalus steps aside and leaves the quest integration to it

### Fix — Scholar: Fey Union guard checked a boss status
- The "is a tether already running" check read status 1224 on the scholar — which is **Earthly Dominance**, a boss status that never appears on a player — so it never fired and Aetherpact could be re-pushed while a tether was live. The guard now checks the real Fey Union status on the scholar plus the RSR-style scan of party members for the tether

### Fix — Dragoon: the missing 4th and 5th combo hits (Lv56+)
- Fang and Claw, Wheeling Thrust, and Drakesbane **never fired at any level** — every combo restarted after 3 hits (caught in a Lv68 boss log where the toon clearly had them). They were gated on the Fang-and-Claw-Bared / Wheel-in-Motion proc buffs, which Dawntrail removed when it turned these into plain combo continuations. The steps are now driven by the game's combo state: Full/Heavens' Thrust → Fang and Claw (flank), Chaos Thrust/Chaotic Spring → Wheeling Thrust (rear), either → Drakesbane at 64+ (which was also mislabeled as a "Lv92 replacement" — it's the Lv64 fifth hit). Both positionals are job-quest locked, so unlearned skills fall through to a combo restart instead of stalling. This is a large DPS gain at every level from 56 to 100
- Life Surge's "big hit next" detection updated to match: it now correctly saves the guaranteed crit for Drakesbane or Heavens' Thrust

## v0.1.1 — 2026-07-03

### New — Built-in DPS parser
- Daedalus now has its own parser — a **Parser** button on the main window opens an ACT-style damage meter that tracks **everyone**: your toons, other players (tagged HUMAN), and Trust/duty-support allies (tagged TRUST), with pet and summon damage merged into their owner's row. Rows show job, name, DPS, and damage share on a proportional bar; your own toon is highlighted in gold. Hover any row for total damage, crit%, and direct-hit%; the header shows the boss, fight timer, and party DPS, and a dropdown keeps your recent fights (configurable history)
- **Borderless mode** (Settings → General → Parser) turns it into a compact semi-transparent overlay — bars, first names, and share % only — with optional click-through. A hide-out-of-combat toggle applies to both window modes, and a name scramble toggle swaps character names for mythological aliases for streaming
- **DoT ticks now count** — the parser hooks the game's tick packet stream (ticks never appear in the normal damage events, which is why every hook-based meter undercounts DoT jobs by default) and attributes each tick to whoever applied the effect: directly when the packet names the source, otherwise via the ticking debuff on the target. Ticks that can't be attributed are dropped, never guessed, and tick damage doesn't dilute crit/direct-hit rates. Chaos Thrust, Dia, Higanbana and friends finally show up in the numbers
- **Cross-toon exact numbers over IPC/LAN**: every Daedalus toon now broadcasts its own parse (which is exact — you always see your own hits) every 2 seconds in combat, plus a final report when the fight ends. Toons receiving a report flip that row to a green dot, drop the HUMAN tag, and use the reported damage, crit%, and direct-hit% instead of the locally-observed numbers — so an 8-toon party shows everyone's real parse even when someone was out of packet range. Reports only merge from toons **in your party and zone** — a toon grinding a different duty broadcasts too, but its numbers can't bleed into your fight. Phase cutscenes that drop the combat flag (Porta Decumana's transition) no longer split one fight into two encounters, and every displayed number (row DPS, damage share, party DPS) runs on one clock so they always reconcile. On by default when the LAN coordinator is enabled; toggle under Settings → General → Parser ("Share my DPS over IPC/LAN")
- Accuracy fix along the way: damage and heal values over 65,535 were being truncated in the damage tracking hook (they're split across fields in the game's wire format). Big hits — routine at level 100 — now decode fully, which also corrects the personal DPS figure in Analytics

### Fix — Bard: leveling-range audit (Archer through 83)
- **Wide Volley was never used**: the Lv25 AoE Hawk's Eye spender (the pre-72 Shadowbite) existed in the data but nothing referenced it, so on packs from 25–71 every proc was spent on the single-target shot. Packs now use Wide Volley, upgrading to Shadowbite at 72
- **Bloodletter charges wasted below 84**: the overcap dump was hardcoded to 3 charges, but the cap is 2 until the Lv84 trait — outside Mage's Ballad and Raging Strikes the charges just sat full for the entire leveling range. The dump now uses the real charge cap for your level
- Resilience: the AoE filler no longer suppresses the single-target filler fallback, so a rejected Quick Nock/Ladonsbite can never stall the GCD

### Fix — Dragoon: Life Surge no longer wasted on Piercing Talon
- Caught in a Porta Decumana log: Life Surge was weaved after Vorpal Thrust while the boss was out of melee reach, so the guaranteed crit landed on Piercing Talon — the weakest hit in the kit — instead of the combo finisher. Life Surge now holds until the target is back in melee range

### Fix — Dancer: dance partner no longer flaps mid-pack
- Closed Position randomly dropped for a GCD then re-applied — sometimes swapping from the RDM avatar to the tank and back — with nobody dead. Root cause: the ally scan's "hostile" filter was actually testing the **is-casting** flag, so any trust ally mid-hardcast (the RDM casts constantly in packs) vanished from the party for a moment, the Dancer concluded her partner had left, and re-partnering while partnered executes Ending (that's the drop). Follow-up field test showed the real hostile flag is no better — the game sets it on trust allies **while they fight**, which made in-combat avatars vanish and the parser merge their damage into the player's row. The ally scan no longer trusts NPC status flags at all (the game's Trust role marker is the reliable test), and as insurance, automatic re-partnering now requires the "better partner available" condition to hold for 3 full seconds before acting — a scan hiccup can never cost an Ending again

### Fix — Dancer: Closed Position finally works with Trusts
- In Trust and Duty Support content the game reports an empty party, so the Dancer concluded she was solo and never applied Closed Position — a straight damage loss in every trust dungeon. Partner selection now finds Trust allies the same way the healers do, so a dance partner is applied on zone-in; avatars that don't report a job are still taken as last-resort partners (Standard Finish buffs you regardless of who holds it)

### New — Overlay: mechanic forecast everywhere BossMod goes
- The overlay's RAIDWIDE / TANKBUSTER countdown previously appeared only in the handful of savage and ultimate fights with a bundled timeline. It now falls back to BossMod Reborn's live timeline whenever BMR has a module for the current duty — trials, raids, dungeons — showing the boss name plus urgency-colored countdowns to the next raidwide and tank buster. Fully automatic: bundled timelines (with mechanic names) still take priority, and nothing changes if BMR isn't installed
- The overlay status pill now matches the intended design — a rounded chip reading "● Running" / "● Paused" (was a plain ACTIVE/INACTIVE button); still click-to-toggle

### New — The Daedalus look: UI overhaul (goodbye Olympus grey)
- Every core window now wears the Daedalus identity — dark layered panels with gold accents, status colors reserved for actual status. Design system lives in the repo (`docs/ui-mockups/` has browser-viewable mockups of every window)
- **Main window**: status row with live GCD uptime from the last fight, rotation codename in gold with the current duty underneath, and the Enable/Disable master switch as the one gold-filled button in the plugin. The LAN Party button shows a green presence dot while peers are connected; version moved to the footer
- **Overlay**: semi-transparent, status pill toggle (Running/Paused), next action in gold, HP and injured-party on one line, and the mechanics forecast now uses full severity tags (RAIDWIDE / TANKBUSTER / ENRAGE) with urgency-colored countdowns — the nearest mechanic stays bright, later rows dim
- **Party Coordination**: machine headers show the actual hostname; each toon's role icon (T/H/D chip) doubles as sync health — filled green when synced, yellow when the heartbeat runs late, red when the connection drops, hollow while negotiating — with the reason spelled out beside the HP bar and a (?) legend tooltip
- **Settings**: the sidebar's old blue selection is replaced by a gold accent bar over a soft gold wash, group headers are dimmed for hierarchy, and every job section opens with its name, Greek codename, and an honest validation chip (validated / pending / untested)

### New — LAN Coordinator: cross-machine party coordination
- Daedalus instances on **different PCs** can now coordinate over the local network (UDP broadcast, same VLAN — no router setup). Same-machine toons keep using the existing low-latency IPC; a new coordination bus mirrors all party-coordination traffic across both transports and deduplicates automatically, so nothing double-processes. Opt-in under Party Coordination settings: enable toggle, port (default 47200), machine ID display and a live status indicator — remember to allow the UDP port through Windows Firewall on every machine
- **New Party Coordination window** (appears while LAN is enabled): every toon across all machines grouped per machine with online dot, name, job, HP bar and assigned role slot — fed by 2-second heartbeats (grey after 5s silence, dropped after 30s), with peer count and latency in the status bar. **Scramble Names** swaps character names for mythological aliases (stream/screenshot safe, display-only), plus HP-bar, remote-only and compact toggles, and a Copy Party Data button
- Zone-in **role negotiation** (tanks/healers/DPS slotted identically on every machine), **coordinated burst** plumbing (BurstReady/BurstFire opens the existing burst window on all toons simultaneously), and a **healer-down detector** that broadcasts when every healer in the party is dead — the Phoenix Down carrier hook listens on the bus (item execution lands in a follow-up)

### New — Blue Mage: loadout awareness + role checklist
- Proteus now reads your **active 24-slot spell set**, so availability is truly "learned AND slotted": the rotation skips spells you own but didn't slot instead of pushing casts the game rejects (falls back safely to learned-only if the read is unavailable). The Blue Mage debug tab shows the live count ("22/24 slotted")
- The Missing window gains **role loadout checklists** (Blue Academy reference sets, patch 7.5): collapsible Tank / DPS / Healer headers with a per-spell verdict — ✔ slotted, ● learned but not slotted, ✗ not learned with its farm source — split into Core (the role doesn't function without it) and Flex (content-dependent alternates), plus a summary per role so you can see at a glance what to slot or farm before queueing

### New — Blue Mage support (Proteus)
- Daedalus now plays Blue Mage. Because BLU has no fixed role, a **Role dropdown** (DPS / Tank / Healer) in the new Blue Mage config section drives everything: **Aetheric Mimicry is applied automatically** by scanning your party (players and Trust NPCs) for someone matching your chosen role — reapplied after death or a role change; Tank role maintains **Mighty Guard** (dropped automatically when you switch roles) and fires **Diamondback** below a configurable HP threshold; Healer role handles **White Wind** thresholds. The damage rotation covers Song of Torment DoT upkeep, The Rose of Destruction on cooldown, Plaincracker AoE (counted around *you*, never a distant pack), Sonic Boom filler with Goblin Punch as the tank/movement filler — and spells missing from your loadout simply fall through to the next choice instead of stalling
- The **Missing window doubles as a spell-hunting planner** on BLU: all 124 spells are tracked, and every unlearned spell shows exactly where it's learned (duty, open-world zone, or Whalaqee Totem) — data pulled from the game's own Blue Magic spellbook sheets

### Fix — LAN: same-machine toons no longer show as separate "machines"
- The Party Coordination window listed a second toon on the same PC as "Machine 2 (Remote)" — each game instance was generating its own random machine identity. The identity is now the computer's hostname, so all toons on one PC group under the local machine and the peer count only counts actual other machines
- The latency figure was inflated by up to a full heartbeat interval (2s) of queueing time on the echoing side — 981 ms shown on the same PC. Heartbeats now report how long the echo was held so the displayed number is actual round-trip time

### New — Physical ranged defensives: Second Wind, Shield Samba / Troubadour / Tactician
- Bard, Machinist and Dancer never used their defensives at all. All three now fire Second Wind below 50% HP, and their party mitigation (Shield Samba / Troubadour / Tactician) on big pulls (3+ engaged enemies, configurable) — skipped automatically when another ranged toon's mitigation is already up, since the three buffs don't stack. Dancer also gets Curing Waltz below 60% HP. Toggles under the shared ranged settings

### Fix — Low-level rotation audit (all jobs): no more dead ends while leveling
- **Quest-locked skills count too:** a level 41 Dragoon with the Doom Spike job quest undone stalled completely on any 3+ pack — the skill was level-met, so the rotation pushed it forever while the game refused it. AoE gates on DRG/NIN/MNK/WAR now require the skill to be actually unlocked, not just level-met (the Missing window tells you which quests to finish)
- After the Dragoon find, every job was audited for the same low-level traps. Three more found and fixed:
- **Ninja (30-37):** an AoE pack pushed Death Blossom — which unlocks at 38 — forever, and nothing else. Packs below 38 now run the single-target combo
- **Monk (below 26):** the Opo-opo form in AoE pushed Arm of the Destroyer before it's learned; it now falls back to Bootshine like the other forms already did
- **Warrior (below 26):** every completed Maim tried to push a combo finisher that doesn't exist yet (caught by the Heavy Swing fallback, but pure rejection noise every chain) — the finisher branch now knows there is no step 3 below Storm's Path

### Fix — Dragoon combo can always restart (low-level stalls fixed)
- Dragoon gains its ranged filler: Piercing Talon now fires when you're genuinely out of melee reach (forced disengages, mechanics), keeping the GCD rolling instead of dropping to nothing — and never in melee, since it resets the combo. Toggle in the Dragoon config (on by default)
- From level 18 to 49, every combo went into Disembowel: the "DoT needs refreshing" check didn't know the DoT only exists once Chaos Thrust unlocks at 50, so it always demanded the Disembowel line. Now Disembowel fires only when Power Surge actually needs refreshing at those levels, and the rest of the combos run the harder-hitting Vorpal Thrust line
- A low-level Lancer whose combo state said "finisher next" (easy to carry between quick open-world kills — the combo timer is 30 seconds) pushed a finisher it doesn't have yet, forever — the rotation sat dead until the target died (20-45% uptime pulls). Combo steps are now backed by a True Thrust restart whenever the step can't actually fire, finishers are properly gated below their level, and below Doom Spike a 3+ pack runs the single-target combo instead of nothing

### Fix — Dancer actually dances now
- …but not in town: the pre-pull dance and partner buff no longer fire inside sanctuaries (Limsa, Ul'dah, aetheryte camps) — only Peloton remains active out of combat there
- Standard Step and Technical Step never fired — at all, ever. They're weaponskills (they roll the GCD) but were being dispatched as abilities into weave slots, where the game always refuses them. Both now dispatch as the GCDs they are: Standard Step on cooldown for the damage buff, Technical Step for the raid burst window
- While mid-dance, the rotation no longer tries to fire Fan Dances and cooldowns the game locks out during steps
- Dance partner: an unrecognized job could never be picked at all (rather than being picked last) — the dancer sat partnerless in some parties. Anyone is better than no one, since your own Standard Finish buff doesn't depend on who the partner is

### Fix — Red Mage burst chain no longer deadlocks in dungeons
- Manafication never fired in solo/dungeon play: Embolden went out on its own, and Manafication then waited for an Embolden cooldown that couldn't come back in time — every pull, all pull. Worse, the melee combo was parked through the live Embolden window waiting for that missing Manafication, so Riposte → Zwerchhau → Redoublement and all three finishers landed *after* the buff expired, and Prefulgence (which needs Manafication) never fired at all. The chain now fires in order — Manafication first, Embolden right behind it, combo inside both — and every hold has an escape: if one cooldown is desynced or disabled, the other fires on its own instead of drifting
- The AoE melee chain (Enchanted Moulinet ×3) was interrupted by a weak, uncombo'd Zwerchhau after the first swing: Moulinet grants a Mana Stack while keeping the combo timer alive, which the combo tracker misread as the single-target chain being in progress. Moulinet chains now run clean through to the Verflare/Verholy finisher
- Once Manafication fires, Embolden now always follows it (and vice versa) — previously the follower re-checked pack size, so if a mob died in the one GCD between them, Embolden was held back "for the pack" for the rest of the fight and Manafication burned alone
- Single-target pulls (and bosses) now burst: the solo burst gate required 2+ enemies near the target, so a lone big mob or a boss never saw Manafication or Embolden at all. A lone target now qualifies whenever it's projected to outlive the burst window at the current kill rate (configurable, default 10s)
- Embolden no longer trails Manafication by 15+ seconds during hardcast-heavy stretches: Fleche, Contre Sixte and Prefulgence now leave the scarce weave slots free while Embolden is queued to follow — which also means Prefulgence lands *inside* Embolden instead of before it
- The Moulinet AoE chain now actually chains (Moulinet → Deux → Trois): the combo-progress probe was aimed at the Enchanted Moulinet id, which never morphs — only the base hotbar button does. Every AoE melee GCD was restarting the chain at hit 1
- The action log no longer shows phantom duplicate casts at impossible sub-GCD spacing (e.g. three Verstones inside 1.8 seconds): the "new GCD fired" detector now requires the recast timer to actually restart, which also stops recast jitter from spuriously resetting the weave counter
- Prefulgence now outranks Fleche and Contre Sixte for the weave slot — after a burst there are only a couple of weave openings, and the 900-potency Embolden-window nuke was losing them to filler oGCDs and timing out with the pull
- Engagement no longer fires phantom casts from caster range: the 3-yalm melee oGCD was being pressed while standing at spell range (Manafication extends the sword swings to 25 yalms, but not Engagement) — the game quietly accepted and dropped each press without spending a charge, so it repeated every weave slot, hitting nothing and crowding out real abilities. It now only fires from actual melee range
- Manafication's free melee combo now actually happens: Magicked Swordplay (3 cost-free enchanted melee GCDs) wasn't modeled, so when Manafication fired below 50|50 mana the combo entry stayed locked and the whole buff window ran out on hardcasts. Combo entry now opens whenever Magicked Swordplay is up, and the gap-closer dash is skipped during Manafication since the enchanted swings reach 25 yalms on their own

### Fix — AoE mode no longer sticks on spread packs (all jobs)
- The "how many enemies would this AoE hit" count around a target was inflated by the target's own hitbox — on large mobs that made two enemies standing well apart look like a stacked pack, so casters kept pushing AoE spells that only ever hit one target (seen as 27 straight seconds of single-target Impact hits on Red Mage in The Vanguard). The count now matches how the game actually resolves target-circle AoEs, so spread packs correctly fall back to the single-target rotation

### Fix — White Mage no longer casts Cure I past level 30
- Cure I was sneaking into high-level play through two holes: an MP-conservation mode that picked it to "fish for Freecure" (a proc that was removed from the game in patch 7.0), and a fallback that dropped to Cure I whenever Cure II would overheal. Now Cure I is only used before Cure II unlocks at 30 — and when a target is barely scratched (Cure II would overheal), the GCD goes to damage instead of a weak top-up; Regen, lilies and abilities cover small deficits

### Fix — Wrong action ids found by a full data audit (SAM, SGE, SMN)
- All 831 action ids were verified against the game sheets after the Dark Knight Unmend discovery. Three more jobs had wrong ids: **Samurai's Tengentsu** pointed at a Red Mage spell (the defensive never fired), **Sage's Psyche and Eukrasian Prognosis II ids were swapped** (Psyche — a damage cooldown — never fired), and **Summoner's Ifrit/Titan/Garuda summons** pointed at their level-90 upgrades (broken below 90). All corrected

### Fix — Ninja froze mid-Ten Chi Jin when Doton was already down
- The AoE Ten Chi Jin sequence's third cast can only be Doton, but the logic refused to recast Doton while one was already ticking — so the sequence hung until the buff expired (~5 seconds of nothing, every burst with a Doton down). Now: if Doton is already active, TCJ takes the single-target sequence instead; and once a sequence is started, it always completes

### Fix — Dark Knight's Unmend was a monster ability
- Unmend's action id pointed at "Boulder Clap" — a mob skill — so the game rejected every Unmend the plugin ever tried (wrong-job error): ranged pulls, add tagging, and out-of-range filler were all silently dead on Dark Knight. Corrected to the real Unmend

### New — Tanks: ranged filler during wall-to-wall transit + stance on duty pop
- All four tanks now fire their ranged GCD (Tomahawk / Lightning Shot / Unmend / Shield Lob) at the chasing pack while running between walls, instead of idling — the no-target pause during transit was a 12-14% uptime hole on wall-to-wall pulls. Only enemies already in combat with you are targeted, so nothing new ever gets pulled; toggle in the tank controls ("Transit Ranged Filler", default on)
- Tank stance (Iron Will / Defiance / Grit / Royal Guard) now enables as soon as you're in an instanced duty, instead of a few seconds into the first pull — no more early-pull enmity gaps
- Gap closers (Onslaught / Trajectory / Shadowstride / Intervene) are no longer used as travel tools: dashing at far targets mid-pull fought the movement plan. They now fire out-of-melee only to snap back a mob that's peeled onto someone else; in-melee damage weaves are unchanged (except Shadowstride, which deals no damage and is no longer weaved at all)

### Fix — Sage no longer casts Dyskrasia while out of range
- Dyskrasia only hits enemies within 5 yalms of the Sage, but the AoE decision was counting enemies around the *target* — so standing at casting range with a pack clustered ahead, Sage would cast Dyskrasia into empty air (zero damage) instead of Dosis. The count is now always centered on the player, so Dyskrasia fires only when enemies are actually in its radius

### Fix — Machinist no longer wastes the Automaton Queen on dying packs
- The Queen could deploy onto a mob at 4% HP moments before combat ended — she needs several seconds of Arm Punches before Pile Bunker, so that's pure Battery down the drain. She's now held on two signals: when even the healthiest enemy in range is nearly dead (default 5% HP), and when the pack's estimated time-to-kill from the recent damage rate is too short (default 8s) — trash packs don't get low, they melt, so a mob at 45% HP dying in 3 seconds is caught by the second check. Both thresholds are sliders in the Automaton Queen section; the Battery simply carries into the next pull

### New — Action log shows AoE target counts
- AoE actions in the debug action log now show how many enemies were inside the ability's radius when it fired (e.g. `[Scattergun ×3]`) — makes it easy to verify AoE-vs-single-target choices matched the pack size

### Fix — Machinist never used Full Metal Field
- Full Metal Field — the big 900-potency hit granted by Barrel Stabilizer — never fired. Its readiness check read the global GCD cooldown, which is always rolling mid-fight, so the check never passed: it locked out both the skill itself and the logic that holds Hypercharge until it's spent, and the proc quietly expired every burst. The burst now sequences properly (tools → Full Metal Field → Hypercharge + Wildfire), and Reassemble is no longer wasted on it (it already always crits)

### Fix — Casters can now weave abilities after hard casts
- Ability (oGCD) weaving only ever happened after instant spells — the slot math reserved the whole end of the GCD for the next cast, which ate the ~0.9s gap a hard cast leaves. When a caster had no instants available, cooldowns just piled up unused (Pictomancer muses, Striking/Starry Muse could sit ready for a whole fight). One ability now weaves into the post-cast gap, the same way experienced casters (and RSR) play it — burst tools come out noticeably earlier on every casting job

### Fix — Pictomancer Comet in Black never fired (and locked everything behind it)
- "Black paint" was read from a wrong gauge bit, so it always registered as missing and **Comet in Black never cast**. That one stuck flag cascaded: Monochrome Tones never got spent, so Holy in White (whose button morphs into Comet) was silently rejected every GCD, Subtractive Palette couldn't be pressed again, and with no instant spells left there were no weave windows — Striking Muse, Starry Muse and the muses all sat unused for entire fights. Black paint is now derived correctly (paint + Monochrome Tones, matching the game), Holy correctly steps aside while Comet is up, and the whole loop — Holy ↔ Comet, Subtractive re-press, hammer and muse weaves — flows again

### Fix — Pictomancer never used Subtractive spells or the Hammer combo
- Two whole Pictomancer subsystems were dormant. **Subtractive:** the gates were inverted — the free Subtractive Spectrum proc from Starry Muse *blocked* the Subtractive Palette press instead of triggering it, and a "save for Comet" hold waited on black paint that only exists *after* pressing — so Blizzard/Stone/Thunder in Cyan/Yellow/Magenta and Comet in Black never fired at all. Subtractive Palette now presses on the free proc and at 75+ gauge (pooled for burst), matching how the job is meant to play. **Hammer:** motif repainting was blocked whenever a cast was in progress — which for a caster is nearly always — so the weapon canvas never got painted mid-fight and Striking Muse + the Hammer Stamp/Brush/Polish combo never happened. Repainting now slots into the cast-queue window like every other spell. Also stops motifs being painted twice back-to-back during burst

### Fix — Samurai stopped mid-combo and spammed Jinpu after a target swap
- On the second mob of a pack (right after the previous target died), Samurai could get stuck casting Jinpu every GCD — never advancing to Gekko, so it built no Sen and lost Midare, Gekko, Kasha and all the burst that follows. The finisher step relied solely on the combo gauge, which can briefly desync after a target swap; the combo-continuation now also keys off the action just cast (the same resilience the combo opener already had), so Gekko/Kasha reliably follow Jinpu/Shifu and the combo never loops

### Fix — Action log now shows real casts, not queue submissions
- The debug action log (and GCD-uptime stat) recorded an entry every time the rotation *submitted* a GCD to the game's queue — but the game only casts the last one queued per GCD window, so fast rotations showed several actions crammed into one 2.5s window that never really happened. It now logs a GCD when it actually fires, so the timeline is one entry per real cast. Purely a logging/diagnostic fix — it doesn't change how any rotation plays

### Fix — Monk never reached Phantom Rush
- Solar Nadi was read from the wrong gauge bit, so it always registered as missing. Monk kept rebuilding Solar (Rising Phoenix) every Perfect Balance and never advanced to Lunar (Elixir Burst), so it never held both Nadi and **Phantom Rush** — its strongest GCD — never fired. Solar Nadi is now read correctly, restoring the full Rising Phoenix → Elixir Burst → Phantom Rush progression

### Fix — Monk Six-sided Star spam
- Six-sided Star was firing constantly (its gate wrongly assumed it consumes Chakra, which it doesn't), grabbing gaps in the form combo. It's now a movement-only filler — used only while moving and unable to continue the melee combo — so it no longer interrupts the normal rotation. Also cleaned up the raptor GCD selection to stop depending on a buff the game no longer applies

### Fix — Monk Perfect Balance / Masterful Blitz never fired
- Perfect Balance was being queued but never actually went off, so Monk never built Beast Chakra and never got a Masterful Blitz (Phantom Rush / Rising Phoenix / Elixir Burst) — a huge chunk of its damage. Two causes: the chakra spender was set to the highest weave priority and, with Chakra capped, ate every weave slot ahead of Perfect Balance; and PB's timing depended on a Disciplined Fist check that never reads active on current patch, so it could only ever fire inside Riddle of Fire. The spender now yields to the burst cooldowns, and PB is timed off Riddle of Fire like the rest of the burst — so it fires in the window and spends its spare charge between windows instead of overcapping

### Fix — Monk Riddle of Fire never fired
- Riddle of Fire was held indefinitely behind a "wait for Disciplined Fist" check that never released, so Monk's core damage buff (and its Fire's Reply follow-up) never went off. It now fires on cooldown like every other burst cooldown (RSR parity), with the burst/phase holds still respected

### New — Short command /dae

- Added `/dae` as a shorter alias for `/daedalus` — same window and subcommands (`toggle`, `debug`, `hardcast`). The full `/daedalus` still works

### Fix — Missing window no longer flags upgraded abilities

- The Missing window could list a base ability as "not unlocked" even when its trait upgrade was on your bar and being used (e.g. Monk's Howling Fist shown as missing while Enlightenment — its level-74 upgrade — was firing). It now recognizes that a castable upgrade means the ability is available, so only genuinely locked abilities (uncompleted job quests) are listed

### Fix — Viper combo could lock up

- Fixed a rare Viper stall where the rotation would freeze on its combo (Why Stuck showing the finisher rejected, nothing else firing): if the game's combo state briefly desynced, the finisher was rejected and nothing fell back to the basic combo. Viper now keeps the basic starter (Steel/Reaving Fangs, or Steel/Reaving Maw in AoE) ready as a fallback, so a rejected finisher restarts the combo instead of stalling — without disturbing positional holds

### Fix — Esuna now cleanses "esuna check" debuffs by default (all healers)
- Unrecognized dispellable debuffs were treated as low priority and skipped at the default Esuna setting. Many dungeon/trial/raid "cleanse or wipe" mechanics use a unique debuff the bot doesn't have hardcoded, so they could be missed. These now default to medium priority and get cleansed at the default threshold. Known harmless movement debuffs (Bind/Heavy/Blind) are unaffected. Applies to all four healers

### New — Auto-Manage BossMod AI by role (group content)
- New opt-in option (Nav Control → "Auto-Manage BMR AI by role") for group content, where AutoDuty's BMR management isn't running. When on and BossMod Reborn is loaded, Daedalus feeds BMR a role-based stand distance (healers/ranged hold at range — default 15y, melee hug) plus the **live next-GCD positional** (so RPR/MNK/NIN get flank↔rear correctly, not a single static positional), in movement-only mode so BMR handles the pathfinding/safety while Daedalus keeps the rotation and targeting. You still enable BMR AI yourself (`/bmrai`). Off by default; does nothing if BMR isn't loaded

### Improved — White Mage
- Lily cap prevention is now proactive: it spends a Lily at 2/3 when the next one is about to tick (not only at 3/3), so a Lily regen is never wasted — which also feeds Blood Lily → Afflatus Misery faster
- Co-healer GCD gating: with a co-healer present, a White Mage set to the **Co** role now leaves non-critical GCD heals to the Main healer and oGCDs to keep up DPS (parity with AST/SGE). Critical targets still get healed, and it has no effect when solo-healing. New "GCD Heals Only When Solo Healer" toggle under Co-Healer Coordination

### New — Debug Log tab + file
- Added a **Debug Log** tab to the Debug window that surfaces meaningful failures only — actions the game refused to cast (not facing / line of sight / etc.) and failed BossMod config pushes — without the per-frame rotation chatter. Repeated identical events are collapsed into one line with a running ×count and how long the condition has persisted (e.g. "×42 over 11.9s"), so a stall reads as one self-timing entry instead of a flood
- Refused-cast lines name the target and flag whether it matches your hard target ("hard target MISMATCH — auto-face turns elsewhere"), which pinpoints the common "stuck, won't cast" cause at a glance
- Also catches **no-dispatch stalls** — being stuck in combat with enemies engaged but nothing firing (no castable target in range), even when no cast was ever attempted. Travel between packs and intentional safety pauses (Pyretic / look-away) are excluded, so only real stalls log
- The same events are mirrored to `daedalus-debug.log` in the plugin config folder for after-the-fact inspection. Toggle file writing with "Write to file" in the tab (on by default); filter by category, copy, or clear from the same tab

### Fix — Casters no longer jam or stall while moving
- Fixed a rotation deadlock that could freeze a job for many seconds (seen on White Mage in AutoDuty): once a cast was interrupted in a certain way the rotation got stuck on "already submitted this GCD cycle" with the GCD sitting ready and nothing firing. It now recovers within a fraction of a second. This is a dispatcher-level fix, so it hardens every job
- While the character is moving — e.g. AutoDuty pathing you to the next mob or out of an AoE — casters and healers no longer keep trying to start hard-cast GCDs (Stone IV, Glare, Fire/Blizzard, etc.) that get interrupted before they finish, which previously left the rotation spinning. Hard-casts are now held while moving (this also tracks the plugin's own pathing, not just raw position) and instant GCDs — DoT refreshes, Swiftcast'd casts — carry the rotation until you stop

### Improved — Dancer dance partner
- Auto-partner now upgrades mid-fight: if a higher-priority partner becomes available (e.g. a better DPS revives or joins), Dancer switches Closed Position to them instead of only re-partnering when the current one dies. It only ever moves to a strictly better job, so it never flip-flops between equal partners (requires "auto re-partner")
- Refreshed the partner priority for the current patch — Pictomancer is now picked first, ahead of the melee, matching its top-tier value as a dance partner

### Fix — Dragoon combo broke after level 76
- Once Raiden Thrust (Lv.76) or Draconian Fury (Lv.82) replaced True Thrust / Doom Spike as the combo starter, the rotation no longer recognized the combo had started, so it kept re-pressing the starter instead of advancing to step 2 — stalling the whole 1-2-3. The combo now treats Raiden Thrust and Draconian Fury as valid starters, so the chain flows correctly at all levels

### Fix — Monk never reached Phantom Rush
- Perfect Balance was rebuilding the Nadi you already had instead of the one you were missing, so Monk would make Lunar (or Solar) over and over and never assemble both — meaning Phantom Rush, its strongest GCD (1500 potency), never fired. Perfect Balance now builds the missing Nadi each time (Solar = one of each form, Lunar = three Opo-opo GCDs), opening Solar first for the safest sequence, so the Lunar → Solar → Phantom Rush cycle works

### Fix — Viper Reawaken blocked in packs
- Reawaken required Noxious Gnash to be active for 10+ seconds on the current target. Because Noxious Gnash is a per-target debuff, swapping targets in a pack reset it to zero and silently blocked the entire Reawaken burst — overcapping Serpent's Offering. Reawaken now only checks that Hunter's Instinct and Swiftscaled (the buffs that must last through the burst) have enough duration, and Noxious Gnash is kept up separately by the Vicewinder path (same fix pattern as Reaper's Enshroud)

### Improved — Reaper ranged filler & smarter Enshroud
- Reaper now uses **Harpe** as a ranged filler when an AoE mechanic forces you out of melee range, so the GCD keeps rolling instead of dropping to auto-attacks (Harvest Moon is still preferred when Soulsow is up). Only used while standing at range — it won't waste a cast trying to fire while you're moving (unless Enhanced Harpe makes it instant)
- Enshroud no longer gets blown on a dying target in dungeons: if every enemy in range is about to die, it holds the burst. Never applies in trials/raids (boss HP makes it pointless). Tunable via "Skip Enshroud on dying target" under the Reaper Enshroud settings (default 5%, 0 to disable)

### New — Missing window (unlocked-ability check)
- Added a **Missing** window (button in the main window footer, next to Debug) that scans your current job's abilities and flags any that are high enough level but **not actually unlocked** — almost always an uncompleted job quest. Updates automatically for whatever job you're on. Handy when leveling via AutoDuty: if a key ability silently never fires (like Reaper's Enshroud before its Lv80 quest), this tells you exactly which quest you're missing. Expand "All expected abilities" to see the full unlocked/locked list

### New — Raid window (per-fight strategies)
- Added a **Raid** window (button on the main window) that shows the duty you're currently in and lets you set a per-fight targeting strategy for it. Turn on "Use a custom strategy for this fight" to override the enemy strategy, "switch off unreachable targets", strict explicit-target, and skip-invulnerable just for that duty — handy for split-boss fights where you want different targeting than your global default
- Overrides are saved per fight and applied automatically when you zone into that duty. Your global targeting settings are never changed, and a saved-strategies list lets you review or remove them

### New — Switch off unreachable targets (split bosses)
- When the enemy you're following is alive but out of reach — e.g. a boss split into an elevated "upper" part melee can't hit and a grounded "lower" part — Daedalus now switches to the reachable enemy and keeps doing damage instead of standing idle. It only fires when another enemy is actually in range, so chasing a single far-away target is never interrupted. New "Switch off unreachable targets" toggle under General → Targeting (on by default)

### Fix — No longer targets friendly NPCs
- Hardened targeting so Daedalus never locks onto friendly NPCs (Trust allies, escort/protect objectives, pets, chocobos) — only attackable hostiles can be auto-targeted or auto-faced

### Fix — Reaper Gluttony & Enshroud never firing
- Gluttony was effectively never used — its gate checked Enshroud's cooldown, but Enshroud is gauge-gated (its cooldown is almost always up), so the check was permanently false. Gluttony now fires on cooldown as the premium Soul spender (and at Lv.96 actually grants the Executioner stacks the previous fix added)
- Enshroud was being held in solo/AutoDuty: it required Arcane Circle active or Death's Design above 15s, so once the DoT ticked down with no party buff it never triggered. It now enters on cooldown once you have the Shroud gauge and Death's Design is up, which restores the whole Void/Cross Reaping → Communio burst
- Enshroud no longer waits on Death's Design and now fires as soon as you have 50 Shroud (outside burst pooling). Tying Enshroud to the DoT meant it never fired in packs when the current target briefly lacked Death's Design after a target swap
- Fixed slow Shroud generation: Death's Design was re-applying about twice as often as needed in packs (each target swap re-triggered it), stealing the Soul Reaver casts that build Shroud. It's now applied promptly when missing but no longer outranks your Shroud-building GCDs, so Shroud fills at full speed and Enshroud comes up on time

### Fix — Reaper Executioner finishers + Enshroud polish
- Fixed Executioner's Gibbet/Gallows/Guillotine (the Lv.96+ Gluttony upgrade) never being used — at 96+ Gluttony grants the Executioner buff, but the rotation only handled Soul Reaver, so the two high-potency stacks were wasted every Gluttony. They now fire with the correct flank/rear positionals, and a fresh Gluttony/Blood Stalk/Enshroud won't override pending Executioner stacks
- Ideal Host (free Enshroud) now triggers Enshroud even at low Shroud instead of being ignored
- Death's Design is now refreshed during a long Enshroud (so it doesn't drop mid-burst), Communio falls back to an instant Shadow of Death while moving (holding the last orb for Communio when you stop), and the basic combo is rushed to its finisher if the combo timer is about to lapse

### New — Tank wall-to-wall pulling
- While moving in a dungeon/trial, tanks now ranged-pull the nearest mob within 25y that isn't on them yet — including packs you're walking toward — so wall-to-wall pulls gather for AoE and nothing gets left behind. Works on all four tanks (PLD Shield Lob, WAR Tomahawk, DRK Unmend, GNB Lightning Shot)
- New "Tag Adds While Moving" toggle in the Control window (on by default). Only fires while moving, in an instanced duty, and never interrupts a combo

### New — Smarter tank add control
- "Don't Chase Lost Mobs": when a mob slips to another player, the tank no longer dashes after it — Provoke and a ranged attack reclaim it in place so you stay on the pack
- Paladin Holy Sheltron now spends Oath Gauge at cap for near-permanent physical mitigation uptime (toggle + threshold under the PLD Mitigation section)

### Fix — Paladin AoE
- Total Eclipse no longer loops forever without Prominence — the AoE combo now advances correctly
- AoE now triggers off enemies around you (the actual PBAoE radius), so spread packs no longer get treated as single-target
- A real pack breaks an in-progress single-target combo to AoE immediately instead of finishing the 1-2-3 first

### Fix — Samurai mid-rotation lockups
- Fixed stalls that dropped you into auto-attacks after Fuko/Gyofu and after weaving Kenki spenders
- Kaeshi: Namikiri and Tsubame-gaeshi follow-ups no longer get skipped after their Iaijutsu, and double Ogi Namikiri is prevented

### Fix — Rotation deadlock (all jobs)
- Fixed a stall where the rotation could sit idle for 10+ seconds doing nothing (e.g. Machinist after a combo GCD, or any job during AutoDuty). The internal "don't double-cast the same GCD" guard could get stuck and never release if nothing fired to reset it; it now clears as soon as the GCD recast finishes

### New — Auto-face target
- Daedalus now keeps the game's "Auto-face Target when using an action" setting on while it's running, so facing-required weaponskills no longer get refused while you're moving (e.g. AutoDuty running you around). Your original setting is restored when you disable or unload the plugin
- Look-away safety: while a gaze mechanic is being cast, auto-face is automatically suppressed so the bot's casts don't turn you into the boss (gaze action list is curated as mechanics are encountered)

### New — Auto-Peloton for ranged DPS
- Bard/Machinist/Dancer auto-cast Peloton while out of combat and moving (travel speed between pulls). Toggle under Shared Ranged Settings → Utility (on by default)

### Improved — Warrior
- Surging Tempest no longer drops during long Fell Cleave stretches — the rotation refreshes it (Storm's Eye) before it falls off
- Onslaught now weaves in burst (Inner Release) instead of on cooldown, and won't dash you while moving
- Bloodwhetting / Raw Intuition now reliably fires when you take damage: it has its own "Bloodwhetting HP Threshold" slider (default 70%) and, at or below that HP, weaves ahead of damage oGCDs so it's no longer starved out of the weave slot during burst (previously it could be skipped even down at ~17% HP). Set the slider to 100% to use it on cooldown as sustain
- Fixed Vengeance / Damnation never firing: at level 92+ the cooldown was queued but silently rejected by the dispatcher (it targeted the un-upgraded action id), so it sat unused all fight. Damnation now actually goes off
- Vengeance / Damnation now also fires on cooldown for big pulls: new "Vengeance Pull Size" slider (default 3) pops it when you're tanking that many or more engaged enemies (wall-to-wall), on top of the existing HP-based trigger
- New "Pre-pull Tomahawk" toggle (off by default): with an enemy targeted out of combat, opens the pull with Tomahawk

### Fix — Dark Knight
- The level-96 Delirium combo now completes: Comeuppance and Torcleaver fire after Scarlet Delirium instead of the combo stalling on the first hit — recovering the two biggest burst GCDs and the Disesteem proc. AoE Impalement under Delirium also fires reliably now
- Edge/Flood MP usage is smarter: Darkside refreshes before it lapses, MP dumps near cap outside burst, and during burst it spends down while keeping enough banked for The Blackest Night (closer to the 5/2 plan)
- The Blackest Night now also banks Dark Arts for damage: while you're actively tanking with MP to spare, TBN is used so the shield breaks and grants a free Edge/Flood (MP-neutral, plus a free shield). New "TBN Dark Arts banking" toggle (on by default); the HP-threshold slider still controls reactive shielding
- Dark Arts is now actually detected (it was being read as permanently off), so the free Edge/Flood from a broken TBN shield is recognized and the banking logic above works correctly
- Shadowstride no longer darts you around the pack: it's no longer woven as filler damage by default (only used to close the gap to an out-of-range target). New "Auto-weave Shadowstride" toggle (off) to opt back in
- Salted Earth (and its Salt and Darkness follow-up) now actually fire — they were blocked by a wrong action ID and never went off. Added a "Salted Earth Min Targets" slider (default 1 = on cooldown) so you can hold it for big wall-to-wall packs

### Fix — Pictomancer Hammer combo / Striking Muse never firing
- Fixed Striking Muse (and therefore the Hammer combo) never triggering, and Starry Muse firing late: their readiness was reading the cooldown off the wrong action (the morphed button instead of the base Steel/Scenic Muse gauge action). Now consistent with Living Muse, so the weapon/Hammer line and Starry burst come up on time
- Striking Muse and the Hammer combo now fire on cooldown in solo/Trust/dungeon content instead of being pooled to align with Starry Muse — short back-to-back pulls never reached that Starry window, so Hammer was being wasted. The Starry alignment still applies when coordinating burst with a party

### Fix — Pictomancer canvas/muse system dormant in pulls
- Fixed Pictomancer never using its motifs, muses, Hammer combo, portraits (Mog/Madeen), or Starry Muse during back-to-back pulls — it was stuck spamming only color spells. Motif painting was being out-prioritized by the basic combo and never fired in combat, so the canvases the whole system depends on were never created. Motifs are now painted in combat, timed to each muse's cooldown, so Living/Steel/Scenic Muse (and everything they enable) come online

### Fix — Pictomancer subtractive combo stall
- Fixed the subtractive AoE/single-target combo (Blizzard → Stone → Thunder) getting stuck after Stone, refusing to fire Thunder in Magenta and stalling the rotation. The combo-step detection was checking the wrong action for the final step, so it kept trying to recast the combo starter

### Fix — Stuck / spamming when not facing the target (all jobs)
- Fixed a case where the rotation would either stall or rapidly re-cast the same GCD (e.g. Pictomancer spamming Fire in Red during multi-mob pulls) when the auto-targeted enemy wasn't being faced. The game's auto-face only turns you on a *successful* cast, so a refused cast couldn't self-correct. Now, when a GCD is refused for facing, the target is re-faced (hard-targeted) so the next cast lands; submits that don't commit are throttled instead of re-firing every frame
- The "Why Stuck?" reason is now accurate for this case — it reads the real refusal (not facing / line of sight / out of range) instead of guessing

### Fix — Gunbreaker
- Bloodfest now actually fires: it was being cast on yourself, but the game requires it on an enemy target, so it sat "ready" and never went off (which also meant the Lv100 Reign of Beasts → Noble Blood → Lion Heart combo never triggered). Bloodfest now lands once per cooldown and the Reign combo fires inside No Mercy
- Royal Guard (tank stance) now auto-enables in combat like the other tanks — Gunbreaker previously never turned its stance on
- Fixed a mid-pull lockup where the rotation could freeze for ~10+ seconds after Bloodfest: the basic combo could desync and stop dispatching, starving cartridges and stalling No Mercy. The combo now always falls back to its starter and self-corrects

### New — Gunbreaker proactive mitigation
- Sustain cooldowns (Camouflage, Rampart, Nebula) now fire proactively on wall-to-wall pulls instead of waiting for your HP to drop — so you're mitigated before the damage lands, not after. New "Proactive Mit Pull Size" slider (default 3) under the GNB Mitigation section

### New — Main / co-healer roles
- New "My Healer Role" setting under Shared Healer Settings → Co-Healer Coordination (Auto / Main / Co). In a two-healer party, set one healer to Main (owns GCD heals) and the other to Co (defers non-critical GCD heals to the Main, sticking to oGCDs, shields, and DPS). This fixes the case where two auto-detecting healers would both defer to each other and neither would proactively GCD-heal. Applies to Astrologian and Sage; solo healing is unaffected

### Fix — Astrologian
- Divination now actually fires in solo, Trust, and AutoDuty content. It was being held for a party burst-alignment signal that only exists with multibox IPC coordination, so in uncoordinated content it sat unused the entire fight (a large DPS loss). It now falls back to using it on cooldown (~8s into combat) when no burst coordination is present, and still aligns to the party window when coordinating

### Improved — Astrologian
- Essential Dignity now uses per-charge thresholds instead of sitting on charges: a spare charge is spent proactively (new "spare charge" threshold, default 70%) while the final charge is banked for emergencies ("last charge" threshold, default 60%) — more healing throughput without losing the safety net
- New "GCD Heals Only When Solo Healer" toggle (on by default): with a co-healer in the party, non-critical Benefic/Helios casts are left to oGCDs and the co-healer to keep damage uptime. Critical targets still get a GCD heal, and solo healing is unaffected

### Improved — "Why Stuck" diagnostics (all jobs)
- Live "Last action: Ns ago" idle timer, a PAUSED banner that names why the whole rotation is idle (including "no action in combat"), and per-ability reasons for why a GCD won't fire (cooldown, proc, combo, out of range, line-of-sight/facing). The tank tab also shows enemy counts (in PBAoE range vs aggroed within 25y)
- Added a vNav movement state (Idle / Pathing / Finding path) and a live "In LoS / facing" enemy counter, so it's clear whether an idle is the character moving vs. no enemy actually being castable-at (line of sight / facing)
- The "why a GCD won't fire" reason is now accurate for internal holds too (repeat-GCD guard, submit latch, submit backoff) instead of mislabeling them as line-of-sight/facing

## v0.0.3 — 2026-06-26

### Fix — Melee and ranged accuracy
- Ninja, Machinist, and Monk: filled burst-window gaps, fixed GCD dispatch and Monk form handling, and tightened always-be-casting so there are fewer idle gaps
- Improved AoE target selection and combat detection across jobs (RSR parity)

## v0.0.2 — 2026-06-24

### Fix — Healers
- Sage and the other healers: better Phlegma pacing, DoT uptime, AoE healing thresholds, and overall heal stability

### New — Navigation and movement
- Added the global Nav Control window (vNav flex deadband, solo position lock, debug rings) and melee auto-movement with solo gating

## v0.0.1 — 2026-06-24

### New — Initial Daedalus build
- Renamed from Olympus to Daedalus (v0.1.0 line) and brought the first wave of job rotations online: tanks (PLD/WAR/GNB), healers (SGE/AST/SCH/WHM scope), and melee/caster DPS with proc-gate parity, combo fallbacks, and BossMod/vNav integration
