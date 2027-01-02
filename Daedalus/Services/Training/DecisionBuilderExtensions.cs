using Daedalus.Config;

namespace Daedalus.Services.Training;

/// <summary>Role shortcuts that set a decision's category, priority and context.</summary>
public static class DecisionBuilderExtensions
{
    #region Universal Categories (All Roles)

    public static DecisionBuilder AsDamage(this DecisionBuilder b)
        => b.Category(DecisionCategory.Damage).Priority(ExplanationPriority.Low);

    public static DecisionBuilder AsBurst(this DecisionBuilder b)
        => b.Category(DecisionCategory.BurstWindow).Priority(ExplanationPriority.Normal);

    public static DecisionBuilder AsResource(this DecisionBuilder b, string resourceName, int resourceValue)
        => b.Category(DecisionCategory.ResourceManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ResourceName = resourceName, ResourceValue = resourceValue });

    public static DecisionBuilder AsUtility(this DecisionBuilder b)
        => b.Category(DecisionCategory.Utility).Priority(ExplanationPriority.Normal);

    public static DecisionBuilder AsInterrupt(this DecisionBuilder b)
        => b.Category(DecisionCategory.Interrupt).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsRaidBuff(this DecisionBuilder b)
        => b.Category(DecisionCategory.RaidBuff).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsAoE(this DecisionBuilder b, int enemyCount)
        => b.Category(DecisionCategory.AoE(enemyCount))
            .Priority(ExplanationPriority.Low)
            .Context(new DecisionContext { EnemyCount = enemyCount });

    #endregion

    #region Tank Categories

    public static DecisionBuilder AsMitigation(this DecisionBuilder b, float selfHpPercent)
        => b.Category(DecisionCategory.Mitigation)
            .Priority(ExplanationPriority.High)
            .Context(new DecisionContext { SelfHpPercent = selfHpPercent });

    public static DecisionBuilder AsInvuln(this DecisionBuilder b, float selfHpPercent)
        => b.Category(DecisionCategory.Invulnerability)
            .Priority(ExplanationPriority.Critical)
            .Context(new DecisionContext { SelfHpPercent = selfHpPercent });

    public static DecisionBuilder AsPartyMit(this DecisionBuilder b)
        => b.Category(DecisionCategory.PartyMitigation).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsEnmity(this DecisionBuilder b)
        => b.Category(DecisionCategory.Enmity).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsTankResource(this DecisionBuilder b, int gaugeValue)
        => b.Category(DecisionCategory.ResourceManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { GaugeValue = gaugeValue });

    public static DecisionBuilder AsTankBurst(this DecisionBuilder b)
        => b.Category(DecisionCategory.BurstWindow).Priority(ExplanationPriority.Normal);

    public static DecisionBuilder AsTankDamage(this DecisionBuilder b)
        => b.Category(DecisionCategory.Damage).Priority(ExplanationPriority.Low);

    #endregion

    #region Healer Categories

    public static DecisionBuilder AsHealing(this DecisionBuilder b, float targetHpPercent, int? healAmount = null)
        => b.Category(DecisionCategory.Healing)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { TargetHpPercent = targetHpPercent, HealAmount = healAmount });

    public static DecisionBuilder AsDefensive(this DecisionBuilder b)
        => b.Category(DecisionCategory.Defensive).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsBuff(this DecisionBuilder b)
        => b.Category(DecisionCategory.Buff).Priority(ExplanationPriority.Normal);

    #endregion

    #region Melee DPS Categories

    public static DecisionBuilder AsPositional(this DecisionBuilder b, bool hitPositional, string position)
        => b.Category(DecisionCategory.Positional(hitPositional))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { HitPositional = hitPositional, Position = position });

    public static DecisionBuilder AsCombo(this DecisionBuilder b, int comboStep)
        => b.Category(DecisionCategory.Combo(comboStep))
            .Priority(ExplanationPriority.Low)
            .Context(new DecisionContext { ComboStep = comboStep });

    public static DecisionBuilder AsMeleeBurst(this DecisionBuilder b)
        => b.Category(DecisionCategory.BurstWindow).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsMeleeDamage(this DecisionBuilder b)
        => b.Category(DecisionCategory.Damage).Priority(ExplanationPriority.Low);

    public static DecisionBuilder AsMeleeResource(this DecisionBuilder b, string resourceName, int resourceValue)
        => b.Category(DecisionCategory.ResourceManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ResourceName = resourceName, ResourceValue = resourceValue });

    #endregion

    #region Ranged Physical DPS Categories

    public static DecisionBuilder AsProc(this DecisionBuilder b, string procName)
        => b.Category(DecisionCategory.Proc(procName))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ProcName = procName });

    public static DecisionBuilder AsSong(this DecisionBuilder b, string songName, float songRemaining)
        => b.Category(DecisionCategory.Song(songName))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { CurrentSong = songName, SongRemaining = songRemaining });

    public static DecisionBuilder AsDot(this DecisionBuilder b, float dotRemaining)
        => b.Category(DecisionCategory.DotManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { DotRemaining = dotRemaining });

    public static DecisionBuilder AsRangedBurst(this DecisionBuilder b)
        => b.Category(DecisionCategory.BurstWindow).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsRangedDamage(this DecisionBuilder b)
        => b.Category(DecisionCategory.Damage).Priority(ExplanationPriority.Low);

    public static DecisionBuilder AsRangedResource(this DecisionBuilder b, string resourceName, int resourceValue)
        => b.Category(DecisionCategory.ResourceManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ResourceName = resourceName, ResourceValue = resourceValue });

    #endregion

    #region Caster DPS Categories

    public static DecisionBuilder AsPhase(this DecisionBuilder b, string currentPhase, string nextPhase)
        => b.Category(DecisionCategory.Phase(currentPhase, nextPhase))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { CurrentPhase = currentPhase, NextPhase = nextPhase });

    public static DecisionBuilder AsSummon(this DecisionBuilder b, string summonName)
        => b.Category(DecisionCategory.Summon(summonName))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { SummonName = summonName });

    public static DecisionBuilder AsMovement(this DecisionBuilder b)
        => b.Category(DecisionCategory.MovementOptimization).Priority(ExplanationPriority.Normal);

    public static DecisionBuilder AsMeleeCombo(this DecisionBuilder b, int comboStep)
        => b.Category(DecisionCategory.MeleeCombo(comboStep))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ComboStep = comboStep });

    public static DecisionBuilder AsCasterProc(this DecisionBuilder b, string procName)
        => b.Category(DecisionCategory.Proc(procName))
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ProcName = procName });

    public static DecisionBuilder AsCasterDot(this DecisionBuilder b, float dotRemaining)
        => b.Category(DecisionCategory.DotManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { DotRemaining = dotRemaining });

    public static DecisionBuilder AsCasterBurst(this DecisionBuilder b)
        => b.Category(DecisionCategory.BurstWindow).Priority(ExplanationPriority.High);

    public static DecisionBuilder AsCasterDamage(this DecisionBuilder b)
        => b.Category(DecisionCategory.Damage).Priority(ExplanationPriority.Low);

    public static DecisionBuilder AsCasterResource(this DecisionBuilder b, string resourceName, int resourceValue)
        => b.Category(DecisionCategory.ResourceManagement)
            .Priority(ExplanationPriority.Normal)
            .Context(new DecisionContext { ResourceName = resourceName, ResourceValue = resourceValue });

    #endregion
}
