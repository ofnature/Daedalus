using Daedalus.Data;
using Daedalus.Rotation.HecateCore.Abilities;
using Xunit;

namespace Daedalus.Tests.Rotation.HecateCore.Modules;

/// <summary>
/// Astral Fire has no duration: the gauge's EnochianTimer is the 30s Polyglot cycle. Despair does not
/// spend Astral Soul. Astral Fire doubles Fire IV's cost (800 to 1600) unless an Umbral Heart is up.
/// </summary>
public class DamageModuleFirePhaseTests
{
    [Fact]
    public void AstralFire_LowEnochianTimer_KeepsCastingFireIV()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, elementTimer: 2f,
            currentMp: 10000, umbralHearts: 3);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard3);
    }

    [Fact]
    public void AstralFire_ParadoxUp_PushedRegardlessOfEnochianTimer()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, elementTimer: 20f,
            currentMp: 10000, umbralHearts: 3, hasParadox: true);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Paradox);
    }

    [Fact]
    public void AstralFire_ParadoxUp_NotPushedWhenMpCannotPayForIt()
    {
        // Paradox costs MP in Astral Fire; at 1000 MP it would be refused.
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, elementTimer: 2f,
            currentMp: 1000, umbralHearts: 0, hasParadox: true);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Paradox);
    }

    [Fact]
    public void AstralFire_EnochianTimerZero_StillFireIV()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, elementTimer: 0f,
            currentMp: 10000, umbralHearts: 3);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }

    [Fact]
    public void AstralSoul4_ManafontOnCooldown_CastsFireIV_NotDespair()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, astralSoulStacks: 4,
            currentMp: 10000, umbralHearts: 3, manafontReady: false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Despair);
    }

    [Fact]
    public void AstralSoul5_ManafontOnCooldown_CastsFireIV_NotDespair()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, astralSoulStacks: 5,
            currentMp: 6000, umbralHearts: 0, manafontReady: false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Despair);
    }

    [Fact]
    public void AstralSoul6_QueuesFlareStar()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, astralSoulStacks: 6,
            currentMp: 10000, umbralHearts: 3, manafontReady: false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.FlareStar);
    }

    [Fact]
    public void AstralSoul4_ManafontReady_DespairsBeforeManafont()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, astralSoulStacks: 4,
            currentMp: 4400, umbralHearts: 0, manafontReady: true);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Despair);
    }

    [Fact]
    public void Lv65_NoHearts_1200Mp_TransitionsToIce()
    {
        // Fire IV costs 1600 in Astral Fire without hearts, so 1200 MP cannot pay for it.
        var scheduler = HecateDamageScenario.Run(level: 65, inAstralFire: true, currentMp: 1200, umbralHearts: 0);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard3);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }

    [Fact]
    public void Lv100_DespairOff_NoHearts_1200Mp_TransitionsToIce()
    {
        var scheduler = HecateDamageScenario.Run(level: 100, inAstralFire: true, currentMp: 1200, umbralHearts: 0,
            configure: c => c.EnableDespair = false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard3);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }

    [Fact]
    public void Lv65_NoHearts_2000Mp_CastsFireIV()
    {
        var scheduler = HecateDamageScenario.Run(level: 65, inAstralFire: true, currentMp: 2000, umbralHearts: 0);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }

    [Fact]
    public void Lv65_OneHeart_1200Mp_CastsFireIV()
    {
        // With an Umbral Heart, Fire IV costs 800.
        var scheduler = HecateDamageScenario.Run(level: 65, inAstralFire: true, currentMp: 1200, umbralHearts: 1);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }

    [Fact]
    public void Lv70_FireIVNotLearned_CastsFire()
    {
        var scheduler = HecateDamageScenario.Run(level: 70, inAstralFire: true, currentMp: 10000,
            notLearned: new[] { BLMActions.Fire4.ActionId });
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire4);
    }
}
