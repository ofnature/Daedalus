using Daedalus.Config;
using System.Linq;
using Daedalus.Services.Occult;
using Daedalus.Data;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

public class PhantomBandRulesTests
{
    private static PhantomConfig DefaultConfig() => new();

    [Fact]
    public void Potion_FiresOnlyInCombat_WithItems_BelowThreshold()
    {
        var cfg = DefaultConfig(); // potion at 0.50

        Assert.True(PhantomBandRules.ShouldUsePotion(cfg, 0.40f, potionCount: 5, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUsePotion(cfg, 0.40f, potionCount: 0, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUsePotion(cfg, 0.40f, potionCount: 5, inCombat: false));
        Assert.False(PhantomBandRules.ShouldUsePotion(cfg, 0.60f, potionCount: 5, inCombat: true));
    }

    [Fact]
    public void Elixir_UsesItsOwnLowerThreshold()
    {
        var cfg = DefaultConfig(); // elixir 0.30 vs potion 0.50

        Assert.False(PhantomBandRules.ShouldUseElixir(cfg, 0.40f, elixirCount: 2, inCombat: true));
        Assert.True(PhantomBandRules.ShouldUseElixir(cfg, 0.25f, elixirCount: 2, inCombat: true));
    }

    [Fact]
    public void Ether_GatesOnPotionInventory_BecauseEtherConsumesPotions()
    {
        var cfg = DefaultConfig(); // 2000 MP

        Assert.True(PhantomBandRules.ShouldUseEther(cfg, currentMp: 1500, maxMp: 10000, potionCount: 3, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUseEther(cfg, currentMp: 1500, maxMp: 10000, potionCount: 0, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUseEther(cfg, currentMp: 5000, maxMp: 10000, potionCount: 3, inCombat: true));
        // maxMp 0 is a job without an MP pool.
        Assert.False(PhantomBandRules.ShouldUseEther(cfg, currentMp: 0, maxMp: 0, potionCount: 3, inCombat: true));
    }

    [Fact]
    public void Chakra_SplitsHpAndMpTriggers()
    {
        var cfg = DefaultConfig(); // HP 0.30, MP 3000

        Assert.True(PhantomBandRules.ShouldUseChakraForHp(cfg, 0.20f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUseChakraForHp(cfg, 0.50f, inCombat: true));
        Assert.True(PhantomBandRules.ShouldUseChakraForMp(cfg, currentMp: 2000, maxMp: 10000, inCombat: true));
        Assert.False(PhantomBandRules.ShouldUseChakraForMp(cfg, currentMp: 2000, maxMp: 0, inCombat: true));
    }

    // Occult Cure III is a 15y AoE for 3,000 MP. "Injured" starts at 95% HP, so it also needs a low
    // party average.
    [Fact]
    public void CureIII_FiresOnTwoInjured_WithHurtPartyAverage()
    {
        Assert.True(PhantomBandRules.ShouldOccultCureIII(partyAvgHpPct: 0.60f, injuredCount: 2, inCombat: true));
        Assert.True(PhantomBandRules.ShouldOccultCureIII(partyAvgHpPct: 0.60f, injuredCount: 4, inCombat: true));
    }

    [Fact]
    public void CureIII_OneInjured_IsCureIIsJob()
    {
        Assert.False(PhantomBandRules.ShouldOccultCureIII(partyAvgHpPct: 0.60f, injuredCount: 1, inCombat: true));
    }

    [Fact]
    public void CureIII_TwoScratchedMembers_DoNotBurnTheMp()
    {
        // Two members at 94%: injuredCount is 2 but the average stays high.
        Assert.False(PhantomBandRules.ShouldOccultCureIII(partyAvgHpPct: 0.93f, injuredCount: 2, inCombat: true));
    }

    [Fact]
    public void CureIII_OutOfCombat_Holds()
    {
        Assert.False(PhantomBandRules.ShouldOccultCureIII(partyAvgHpPct: 0.60f, injuredCount: 2, inCombat: false));
    }

    [Fact]
    public void SelfMit_RequiresCombatAndLowHp()
    {
        Assert.True(PhantomBandRules.ShouldSelfMit(0.40f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldSelfMit(0.40f, inCombat: false));
        Assert.False(PhantomBandRules.ShouldSelfMit(0.60f, inCombat: true));
    }

    [Fact]
    public void Interrupt_RequiresInterruptibleCastInRange()
    {
        Assert.True(PhantomBandRules.ShouldInterrupt(targetIsCasting: true, castInterruptible: true, distanceYalms: 3f, maxRangeYalms: 5f));
        Assert.False(PhantomBandRules.ShouldInterrupt(targetIsCasting: false, castInterruptible: true, distanceYalms: 3f, maxRangeYalms: 5f));
        Assert.False(PhantomBandRules.ShouldInterrupt(targetIsCasting: true, castInterruptible: false, distanceYalms: 3f, maxRangeYalms: 5f));
        Assert.False(PhantomBandRules.ShouldInterrupt(targetIsCasting: true, castInterruptible: true, distanceYalms: 8f, maxRangeYalms: 5f));
    }

    [Fact]
    public void Resuscitation_AndPray_UseConfigThresholds()
    {
        var cfg = DefaultConfig(); // resus 0.70; Pray off by default

        Assert.True(PhantomBandRules.ShouldResuscitate(cfg, 0.60f));
        Assert.False(PhantomBandRules.ShouldResuscitate(cfg, 0.80f));

        Assert.False(PhantomBandRules.ShouldPray(cfg, 0.50f));
        cfg.KnightPrayAsHeal = true;
        Assert.True(PhantomBandRules.ShouldPray(cfg, 0.50f));
        Assert.False(PhantomBandRules.ShouldPray(cfg, 0.95f));
    }

    [Fact]
    public void DamageHold_OnlyHoldsWhenBurstDataExists()
    {
        // -1 means no burst window has ever been seen.
        Assert.False(PhantomBandRules.ShouldHoldDamage(saveForBurst: true, inBurstWindow: false, secondsSinceLastBurstStart: -1f));
        Assert.True(PhantomBandRules.ShouldHoldDamage(saveForBurst: true, inBurstWindow: false, secondsSinceLastBurstStart: 45f));
        Assert.False(PhantomBandRules.ShouldHoldDamage(saveForBurst: true, inBurstWindow: true, secondsSinceLastBurstStart: 0f));
        Assert.False(PhantomBandRules.ShouldHoldDamage(saveForBurst: false, inBurstWindow: false, secondsSinceLastBurstStart: 45f));
    }

    [Fact]
    public void Steal_IsAnExecute_Below25Percent()
    {
        Assert.True(PhantomBandRules.ShouldSteal(0.20f));
        Assert.False(PhantomBandRules.ShouldSteal(0.30f));
    }

    [Fact]
    public void PhantomKick_RespectsConfiguredDashCap()
    {
        Assert.True(PhantomBandRules.ShouldPhantomKick(distanceYalms: 4f, maxRangeYalms: 5f));
        Assert.False(PhantomBandRules.ShouldPhantomKick(distanceYalms: 9f, maxRangeYalms: 5f));
    }

    // RSR's lockout set, split between hard lockouts and GCD holds.
    [Fact]
    public void LockoutStatusList_CoversTheRsrParitySet()
    {
        var all = PhantomActions.LockoutStatusIds.Concat(PhantomActions.GcdHoldStatusIds).ToList();

        Assert.Equal(8, all.Count);
        Assert.Contains(3670u, all); // Reawakened
        Assert.Contains(2688u, all); // Overheated
        Assert.Contains(1177u, all); // Inner Release
        Assert.Contains(2606u, all); // Eukrasia
        Assert.Contains(496u, all);  // Mudra
        Assert.Contains(1186u, all); // Ten Chi Jin
        Assert.Contains(851u, all);  // Reassembled
        Assert.Contains(3866u, all); // Full Metal Field ready
    }

    // Deep Freeze costs 10% max HP and Dooms the caster for 10s; only a heal to full clears the Doom.
    private static PhantomConfig DeepFreezeOptedIn() => new()
    {
        NecromancerUseDeepFreeze = true,
        NecromancerDeepFreezeRequireDrainTouch = true,
        NecromancerDeepFreezeMinHpPercent = 0.95f,
    };

    [Fact]
    public void DeepFreeze_OffByDefault_NeverFires()
    {
        var cfg = new PhantomConfig();
        Assert.False(cfg.NecromancerUseDeepFreeze);
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(cfg, selfHpPct: 1f, hasDoom: false, hasDrainTouchBuff: true));
    }

    [Fact]
    public void DeepFreeze_AllConditionsMet_Fires()
    {
        Assert.True(PhantomBandRules.ShouldFireDoomNuke(
            DeepFreezeOptedIn(), selfHpPct: 1f, hasDoom: false, hasDrainTouchBuff: true));
    }

    [Fact]
    public void DeepFreeze_NeverStacksASecondDeathTimer()
    {
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(
            DeepFreezeOptedIn(), selfHpPct: 1f, hasDoom: true, hasDrainTouchBuff: true));
    }

    [Fact]
    public void DeepFreeze_HeldBelowTheHpFloor()
    {
        // 94% with a 95% floor.
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(
            DeepFreezeOptedIn(), selfHpPct: 0.94f, hasDoom: false, hasDrainTouchBuff: true));
    }

    [Fact]
    public void DeepFreeze_HeldWithoutDrainTouch_WhenRequired()
    {
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(
            DeepFreezeOptedIn(), selfHpPct: 1f, hasDoom: false, hasDrainTouchBuff: false));
    }

    [Fact]
    public void DeepFreeze_DrainTouchRequirementCanBeWaived_ButOtherGatesHold()
    {
        var cfg = DeepFreezeOptedIn();
        cfg.NecromancerDeepFreezeRequireDrainTouch = false;

        Assert.True(PhantomBandRules.ShouldFireDoomNuke(cfg, 1f, hasDoom: false, hasDrainTouchBuff: false));
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(cfg, 1f, hasDoom: true, hasDrainTouchBuff: false));
        Assert.False(PhantomBandRules.ShouldFireDoomNuke(cfg, 0.5f, hasDoom: false, hasDrainTouchBuff: false));
    }

    [Fact]
    public void DeepFreeze_HpFloorIsClampedToSaneRange()
    {
        var cfg = new PhantomConfig { NecromancerDeepFreezeMinHpPercent = 0.1f };
        Assert.Equal(0.5f, cfg.NecromancerDeepFreezeMinHpPercent);
        cfg.NecromancerDeepFreezeMinHpPercent = 2f;
        Assert.Equal(1f, cfg.NecromancerDeepFreezeMinHpPercent);
    }

    [Fact]
    public void NecromancerTrio_FiresTheElementTheTargetIsWeakTo()
    {
        // The trio share one 40s recast; the weakness match is 520 potency instead of 400 under Drain Touch.
        Assert.Equal(PhantomBandRules.DeepFreezeId,
            PhantomBandRules.SelectElementalNuke(Daedalus.Services.Occult.OccultElement.Ice));
        Assert.Equal(PhantomBandRules.HellWindId,
            PhantomBandRules.SelectElementalNuke(Daedalus.Services.Occult.OccultElement.Wind));
        Assert.Equal(PhantomBandRules.ChaosDriveId,
            PhantomBandRules.SelectElementalNuke(Daedalus.Services.Occult.OccultElement.Lightning));
    }

    [Fact]
    public void NecromancerTrio_UnknownOrUnmatchedWeakness_FallsBackNotBlocks()
    {
        // Fire has no nuke in this kit.
        Assert.Equal(PhantomBandRules.DeepFreezeId, PhantomBandRules.SelectElementalNuke(null));
        Assert.Equal(PhantomBandRules.DeepFreezeId,
            PhantomBandRules.SelectElementalNuke(Daedalus.Services.Occult.OccultElement.Fire));
    }

    [Fact]
    public void BlackMageOrder_PutsEveryMatchedElementFirst()
    {
        var E = typeof(Daedalus.Services.Occult.OccultElement);
        // Some enemies have two weaknesses at once.
        var order = PhantomBandRules.BlackMageNukeOrder(
            Daedalus.Services.Occult.OccultElement.Ice | Daedalus.Services.Occult.OccultElement.Lightning);

        Assert.Equal(3, order.Length);
        Assert.Equal(PhantomBandRules.OccultFireIIIId, order[2]);
        Assert.Contains(PhantomBandRules.OccultBlizzardIIIId, order[..2].ToArray());
        Assert.Contains(PhantomBandRules.OccultThunderIIIId, order[..2].ToArray());
    }

    [Fact]
    public void BlackMageOrder_AlwaysFiresAllThree()
    {
        // Each has its own 40s recast, so the weakness only reorders.
        foreach (var w in new Daedalus.Services.Occult.OccultElement?[]
                 { null, Daedalus.Services.Occult.OccultElement.Fire, Daedalus.Services.Occult.OccultElement.Wind })
        {
            Assert.Equal(3, PhantomBandRules.BlackMageNukeOrder(w).Distinct().Count());
        }
    }

    [Fact]
    public void NinjaScrolls_LeadWithTheMatchingElement_ButBothStayUsable()
    {
        // Each has its own 60s recast; a match is 195 potency instead of 150.
        Assert.Equal(PhantomBandRules.FlameScrollId,
            PhantomBandRules.PreferredScroll(Daedalus.Services.Occult.OccultElement.Fire));
        Assert.Equal(PhantomBandRules.LightningScrollId,
            PhantomBandRules.PreferredScroll(Daedalus.Services.Occult.OccultElement.Lightning));
        Assert.Equal(PhantomBandRules.LightningScrollId, PhantomBandRules.PreferredScroll(null));
    }

    [Fact]
    public void PhantomNinja_KitIsCataloged()
    {
        var nin = PhantomActions.ForJob(PhantomJob.PhantomNinja);
        Assert.Contains(nin, a => a.ActionId == 49062 && a.RequiredLevel == 1); // Fuma Shuriken
        Assert.Contains(nin, a => a.ActionId == 49063 && a.RequiredLevel == 2); // Smoke
        Assert.Contains(nin, a => a.ActionId == 49064 && a.RequiredLevel == 3); // Lightning Scroll
        Assert.Contains(nin, a => a.ActionId == 49065 && a.RequiredLevel == 4); // Flame Scroll
        Assert.Contains(nin, a => a.ActionId == 49066 && a.RequiredLevel == 6); // Image
        // Lv5 is the First Strike trait, not an action.
        Assert.DoesNotContain(nin, a => a.RequiredLevel == 5);
    }

    [Fact]
    public void Necromancer_StatusIds_MatchTheSheets()
    {
        // From XIVAPI: 1769 is the Doom that "dissipates once fully healed"; 5323 Ice Weakness is the
        // Deep Freeze bonus.
        Assert.Equal(5326u, PhantomActions.StatusIds.DrainTouch);
        Assert.Equal(1769u, PhantomActions.StatusIds.DoomDispelledByFullHeal);
        Assert.Equal(5323u, PhantomActions.StatusIds.IceWeakness);
    }

    // Inner Release (1177) is a WAR damage buff that replaces no hotbar, so it only holds GCDs.
    [Fact]
    public void InnerRelease_IsAGcdHold_NotAHardLockout()
    {
        Assert.DoesNotContain(1177u, PhantomActions.LockoutStatusIds);
        Assert.Contains(1177u, PhantomActions.GcdHoldStatusIds);
    }

    [Fact]
    public void LockoutAndGcdHoldLists_AreDisjoint()
    {
        Assert.Empty(PhantomActions.LockoutStatusIds.Intersect(PhantomActions.GcdHoldStatusIds));
    }

    [Theory]
    [InlineData(3670u)] // Reawakened (VPR)
    [InlineData(2688u)] // Overheated (MCH)
    [InlineData(2606u)] // Eukrasia (SGE)
    [InlineData(496u)]  // Mudra (NIN)
    [InlineData(1186u)] // Ten Chi Jin (NIN)
    public void RealHotbarTakeovers_StayHardLockouts(uint statusId)
    {
        Assert.Contains(statusId, PhantomActions.LockoutStatusIds);
    }

    // Red Mage's trio share one recast.
    [Theory]
    [InlineData(OccultElement.Lightning, PhantomBandRules.OccultThunderIIId)]
    [InlineData(OccultElement.Ice, PhantomBandRules.OccultBlizzardIIId)]
    [InlineData(OccultElement.Fire, PhantomBandRules.OccultFireIIId)]
    [InlineData(OccultElement.Wind, PhantomBandRules.OccultFireIIId)]  // no wind nuke in the kit
    [InlineData(null, PhantomBandRules.OccultFireIIId)]
    public void RedMageNuke_FollowsTheRevealedWeakness(OccultElement? weakness, uint expected)
    {
        Assert.Equal(expected, PhantomBandRules.SelectRedMageNuke(weakness));
    }

    // The phantom kit is all hard casts, so without the pause a moving job never casts it.
    [Fact]
    public void PhantomCastPause_DefaultsOn()
    {
        Assert.True(DefaultConfig().PauseMovementForPhantomCasts);
    }

    // The hold expires on its own, requests only extend it, and Clear always releases it.
    [Fact]
    public void CastHold_IsExpiryDriven_AndExtendsRatherThanShortens()
    {
        Daedalus.Services.Positional.RaiseCastHold.Clear();
        Assert.False(Daedalus.Services.Positional.RaiseCastHold.Active);

        Daedalus.Services.Positional.RaiseCastHold.Request(30f);
        Assert.True(Daedalus.Services.Positional.RaiseCastHold.Active);

        Daedalus.Services.Positional.RaiseCastHold.Request(0.001f);
        Assert.True(Daedalus.Services.Positional.RaiseCastHold.Active);

        Daedalus.Services.Positional.RaiseCastHold.Clear();
        Assert.False(Daedalus.Services.Positional.RaiseCastHold.Active);
    }

    // Occult Thunder II is Lv5. A wrong level makes the level gate refuse it silently.
    [Fact]
    public void RedMageKit_UnlocksOneThroughFive()
    {
        var rdm = PhantomActions.All
            .Where(a => a.Job == PhantomJob.PhantomRedMage)
            .Select(a => a.RequiredLevel)
            .OrderBy(l => l)
            .ToList();

        Assert.Equal(new byte[] { 1, 2, 3, 4, 5 }, rdm);
    }

    // All three are pushed best match first, so a refusal on one never means zero damage.
    [Fact]
    public void RedMageNukeOrder_LeadsWithTheMatchThenFallsBack()
    {
        var lightning = PhantomBandRules.RedMageNukeOrder(OccultElement.Lightning);
        Assert.Equal(PhantomBandRules.OccultThunderIIId, lightning[0]);
        Assert.Equal(3, lightning.Length);
        Assert.Contains(PhantomBandRules.OccultFireIIId, lightning);
        Assert.Contains(PhantomBandRules.OccultBlizzardIIId, lightning);

        Assert.Equal(PhantomBandRules.OccultBlizzardIIId, PhantomBandRules.RedMageNukeOrder(OccultElement.Ice)[0]);
        Assert.Equal(PhantomBandRules.OccultFireIIId, PhantomBandRules.RedMageNukeOrder(OccultElement.Fire)[0]);

        // No wind nuke; Fire leads as the earliest unlock.
        Assert.Equal(PhantomBandRules.OccultFireIIId, PhantomBandRules.RedMageNukeOrder(OccultElement.Wind)[0]);
        Assert.Equal(PhantomBandRules.OccultFireIIId, PhantomBandRules.RedMageNukeOrder(null)[0]);

        foreach (var w in new OccultElement?[] { OccultElement.Fire, OccultElement.Ice, OccultElement.Lightning, OccultElement.Wind, null })
            Assert.Equal(3, PhantomBandRules.RedMageNukeOrder(w).Distinct().Count());
    }

    // Occult Heal is an instant oGCD on a 5s recast, so the threshold is generous.
    [Fact]
    public void KnightOccultHeal_FiresGenerously_ButOnlyInCombat()
    {
        var cfg = DefaultConfig();

        Assert.Equal(0.85f, cfg.KnightHealHpPct);
        Assert.True(PhantomBandRules.ShouldOccultHeal(cfg, 0.80f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldOccultHeal(cfg, 0.90f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldOccultHeal(cfg, 0.10f, inCombat: false));
    }

    // Occult Heal costs a weave slot; Pray is a weaponskill and costs a GCD, so it is opt-in.
    [Fact]
    public void KnightHeal_IsAlwaysOn_WhilePrayStaysOptIn()
    {
        var cfg = DefaultConfig();

        Assert.True(PhantomBandRules.ShouldOccultHeal(cfg, 0.50f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldPray(cfg, 0.50f));
    }

    // Pledge is a 10s invulnerability on a 120s recast, so it gates far lower than the heal.
    [Fact]
    public void KnightPledge_IsALastResort_AndOnByDefault()
    {
        var cfg = DefaultConfig();

        Assert.True(cfg.KnightPledgeSelf, "a dead invuln helps nobody");
        Assert.Equal(0.30f, cfg.KnightPledgeHpPct);

        Assert.True(PhantomBandRules.ShouldPledge(cfg, 0.20f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldPledge(cfg, 0.50f, inCombat: true));
        Assert.False(PhantomBandRules.ShouldPledge(cfg, 0.20f, inCombat: false));

        cfg.KnightPledgeSelf = false;
        Assert.False(PhantomBandRules.ShouldPledge(cfg, 0.20f, inCombat: true));
    }

    // Mage Masher is a 60s debuff on a 30s recast. An unknown time-to-kill (float.MaxValue) counts as long.
    [Theory]
    [InlineData(true, false, false, float.MaxValue, true)]
    [InlineData(true, false, false, 30f, true)]
    [InlineData(true, true, false, 30f, false)]  // already debuffed
    [InlineData(true, false, true, 30f, false)]  // resisted
    [InlineData(true, false, false, 5f, false)]  // dies too soon
    [InlineData(false, false, false, 30f, false)] // out of combat
    public void TimeMageMageMasher(bool inCombat, bool hasIt, bool resisted, float ttk, bool fire)
        => Assert.Equal(fire, PhantomBandRules.ShouldMageMasher(DefaultConfig(), inCombat, hasIt, resisted, ttk));

    [Fact]
    public void TimeMageMageMasher_OffWhenToggledOff()
    {
        var cfg = DefaultConfig();
        Assert.True(cfg.TimeMageUseMageMasher);
        cfg.TimeMageUseMageMasher = false;
        Assert.False(PhantomBandRules.ShouldMageMasher(cfg, true, false, false, 30f));
    }

    // Slowga is the only Lv1 Time Mage action (Comet is Lv2). It deals no damage, so it stops once Slow is up.
    [Fact]
    public void TimeMageSlowga_FiresByDefault_AndYieldsToAnAlreadySlowedTarget()
    {
        var cfg = DefaultConfig();

        Assert.True(cfg.TimeMageUseSlowga);

        Assert.True(PhantomBandRules.ShouldSlowga(cfg, true, targetAlreadySlowed: false, targetIsCriticalEncounterMob: false));
        Assert.False(PhantomBandRules.ShouldSlowga(cfg, true, targetAlreadySlowed: true, targetIsCriticalEncounterMob: false));
        Assert.False(PhantomBandRules.ShouldSlowga(cfg, false, targetAlreadySlowed: false, targetIsCriticalEncounterMob: false));
        // A resisted target never gets the status.
        Assert.False(PhantomBandRules.ShouldSlowga(cfg, true, targetAlreadySlowed: false, targetIsCriticalEncounterMob: false,
            targetResistedSlowga: true));

        cfg.TimeMageUseSlowga = false;
        Assert.False(PhantomBandRules.ShouldSlowga(cfg, true, targetAlreadySlowed: false, targetIsCriticalEncounterMob: false));
    }

    // Critical-encounter enemies cannot be slowed, so the already-slowed check never stops the recast.
    [Fact]
    public void TimeMageSlowga_NeverTargetsACriticalEncounterEnemy()
    {
        var cfg = DefaultConfig();

        Assert.False(PhantomBandRules.ShouldSlowga(
            cfg, inCombat: true, targetAlreadySlowed: false, targetIsCriticalEncounterMob: true));

        for (var frame = 0; frame < 50; frame++)
        {
            Assert.False(PhantomBandRules.ShouldSlowga(
                cfg, inCombat: true, targetAlreadySlowed: false, targetIsCriticalEncounterMob: true));
        }
    }

    // Critical-encounter and FATE enemies are immune to Occult Missile (per RSR; the tooltip names no exceptions).
    [Fact]
    public void OccultMissile_SkipsCriticalEncounterAndFateEnemies()
    {
        Assert.True(PhantomBandRules.ShouldMissile(false, false));
        Assert.False(PhantomBandRules.ShouldMissile(targetIsCriticalEncounterMob: true, targetIsFateMob: false));
        Assert.False(PhantomBandRules.ShouldMissile(targetIsCriticalEncounterMob: false, targetIsFateMob: true));
        Assert.False(PhantomBandRules.ShouldMissile(true, true));
    }

    // Dualcast lasts 15s and the main job's next weaponskill ends it.
    [Fact]
    public void RedMagePlan_SpendsDualcastAheadOfEverythingElse()
    {
        Assert.Equal(
            PhantomBandRules.RedMagePlan.SpendDualcast,
            PhantomBandRules.PlanRedMage(
                hasDualcast: true, phantomLevel: 6, weaknessKnown: false, nukeReady: false,
                cureReady: false, currentMp: 0, primeEnabled: false,
                mpFloor: PhantomBandRules.DualcastPrimeMpFloor));
    }

    // Priming costs a GCD and 1,500 MP, so it is only worth it before the weakness-matched nuke.
    [Theory]
    // level, weaknessKnown, nukeReady, cureReady, mp, primeEnabled, expectPrime
    [InlineData(6, true, true, true, 9000, true, true)]
    [InlineData(5, true, true, true, 9000, true, false)]   // trait not learned yet
    [InlineData(6, false, true, true, 9000, true, false)]  // unidentified target
    [InlineData(6, true, false, true, 9000, true, false)]  // nuke on its 30s recast, Dualcast would lapse
    [InlineData(6, true, true, false, 9000, true, false)]  // no Cure to prime with
    [InlineData(6, true, true, true, 4999, true, false)]   // MP floor, a raise costs about 2,400
    [InlineData(6, true, true, true, 9000, false, false)]  // switched off
    public void RedMagePlan_PrimesOnlyWhenItPays(
        byte level, bool weaknessKnown, bool nukeReady, bool cureReady, int mp, bool primeEnabled, bool expectPrime)
    {
        var plan = PhantomBandRules.PlanRedMage(
            hasDualcast: false, phantomLevel: level, weaknessKnown: weaknessKnown,
            nukeReady: nukeReady, cureReady: cureReady, currentMp: mp, primeEnabled: primeEnabled,
            mpFloor: PhantomBandRules.DualcastPrimeMpFloor);

        Assert.Equal(
            expectPrime ? PhantomBandRules.RedMagePlan.PrimeWithCure : PhantomBandRules.RedMagePlan.HardcastNuke,
            plan);
    }

    // Only lasting blocks are named; cure or nuke on cooldown is true on nearly every frame.
    [Fact]
    public void DescribePrimeBlock_NamesOnlyTheReasonsThatPersist()
    {
        const int floor = PhantomBandRules.DualcastPrimeMpFloor;

        Assert.Null(PhantomBandRules.DescribePrimeBlock(6, weaknessKnown: true, currentMp: floor, mpFloor: floor));

        Assert.Contains("Lv.6", PhantomBandRules.DescribePrimeBlock(5, true, floor, floor));
        Assert.Contains("Libra", PhantomBandRules.DescribePrimeBlock(6, false, floor, floor));
        Assert.Contains("MP", PhantomBandRules.DescribePrimeBlock(6, true, floor - 1, floor));

        // A floor of zero never blocks.
        Assert.Null(PhantomBandRules.DescribePrimeBlock(6, weaknessKnown: true, currentMp: 0, mpFloor: 0));
        Assert.Equal(
            PhantomBandRules.RedMagePlan.PrimeWithCure,
            PhantomBandRules.PlanRedMage(false, 6, true, true, true, currentMp: 0, primeEnabled: true, mpFloor: 0));
    }

    // The five actions are Lv1-5 (Thunder II, 49096, is Lv5), so the Dualcast trait is Lv6.
    [Fact]
    public void DualcastTrait_IsAboveTheLastAction()
    {
        Assert.Equal(6, PhantomBandRules.DualcastTraitLevel);

        var thunder = PhantomActions.All.First(a => a.ActionId == 49096);
        Assert.Equal(5, thunder.RequiredLevel);
        Assert.True(PhantomBandRules.DualcastTraitLevel > thunder.RequiredLevel);
    }

    // No sheet links the trait to a status, so the whole Dualcast set is matched; 5438 is the current row.
    [Fact]
    public void DualcastStatusIds_IncludeTheCurrentPatchRow()
    {
        Assert.Contains(5438u, PhantomActions.DualcastStatusIds);
        Assert.Equal(
            PhantomActions.DualcastStatusIds.Count,
            PhantomActions.DualcastStatusIds.Distinct().Count());
    }

    // The hold covers the wait for the GCD as well as the cast.
    [Fact]
    public void PhantomCastHold_WaitsForTheGcdBeforeStopping_AndCoversTheWholeStand()
    {
        Assert.True(PhantomBandRules.ShouldKeepMovingUntilGcd(2.4f, isGcd: true));
        Assert.True(PhantomBandRules.ShouldKeepMovingUntilGcd(0.9f, isGcd: true));

        Assert.False(PhantomBandRules.ShouldKeepMovingUntilGcd(0.7f, isGcd: true));
        Assert.False(PhantomBandRules.ShouldKeepMovingUntilGcd(0f, isGcd: true));

        Assert.False(PhantomBandRules.ShouldKeepMovingUntilGcd(2.4f, isGcd: false));

        // 0.8s wait + 1.5s cast.
        Assert.Equal(2.3f, PhantomBandRules.StillSecondsForCast(0.8f, isGcd: true, castSeconds: 1.5f), 3);
        Assert.Equal(1.5f, PhantomBandRules.StillSecondsForCast(0f, isGcd: true, castSeconds: 1.5f), 3);
        Assert.Equal(1.5f, PhantomBandRules.StillSecondsForCast(2.4f, isGcd: false, castSeconds: 1.5f), 3);
    }

    // Occult Slowga has no status of its own, so the generic Slow rows are matched as a set.
    [Fact]
    public void SlowStatusIds_CoverTheGenericRows()
    {
        Assert.NotEmpty(PhantomActions.SlowStatusIds);
        Assert.Contains(3493u, PhantomActions.SlowStatusIds);
        Assert.Contains(9u, PhantomActions.SlowStatusIds);
        Assert.Equal(PhantomActions.SlowStatusIds.Count, PhantomActions.SlowStatusIds.Distinct().Count());
    }

    [Fact]
    public void KnightPledge_GatesFarBelowTheHeal()
    {
        var cfg = DefaultConfig();
        Assert.True(cfg.KnightPledgeHpPct < cfg.KnightHealHpPct);
    }

    // Both zones have 15, from DynamicEvent rows 33-47 and 49-63.
    [Fact]
    public void CriticalEncounterRoster_HasFifteenPerZone_AndNoDuplicates()
    {
        var south = PhantomActions.All is not null
            ? Daedalus.Data.OccultEncounters.SouthHornCriticalEncounters : [];
        var north = Daedalus.Data.OccultEncounters.NorthHornCriticalEncounters;

        Assert.Equal(15, south.Count);
        Assert.Equal(15, north.Count);
        Assert.Equal(south.Count, south.Distinct().Count());
        Assert.Equal(north.Count, north.Distinct().Count());
        Assert.Empty(south.Intersect(north));
    }

    [Fact]
    public void CriticalEncounterRoster_ResolvesByTerritory()
    {
        Assert.Equal(15, Daedalus.Data.OccultEncounters.CriticalEncountersFor(1252).Count);
        Assert.Equal(15, Daedalus.Data.OccultEncounters.CriticalEncountersFor(1346).Count);
        Assert.Empty(Daedalus.Data.OccultEncounters.CriticalEncountersFor(129)); // Limsa
    }
}
