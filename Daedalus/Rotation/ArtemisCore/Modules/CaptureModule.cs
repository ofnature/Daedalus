using System;
using System.Collections.Generic;
using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Abilities;
using Daedalus.Rotation.ArtemisCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Action;
using Daedalus.Services.Beastmaster;

namespace Daedalus.Rotation.ArtemisCore.Modules;

/// <summary>Fires Capture at a beast that is capturable and not yet in the Bestiary.</summary>
/// <remarks>
/// A Gauge scan in the ledger wins; otherwise <see cref="BstCaptureMobs"/> names the beast and the Bestiary says whether
/// you have it (<see cref="CheckTarget"/>). Interest Captured lasts 120 s and the kill must land inside it, so Capture
/// fires once the time-to-kill drops inside that window, biased late. With no confident TTK it does nothing.
/// </remarks>
public sealed class CaptureModule : IArtemisModule
{
    /// <summary>Ahead of the damage rotation: a missed capture window cannot be retried this pull.</summary>
    public int Priority => 20;

    public string Name => "Capture";

    /// <summary>TTK above this counts as no estimate, the same as the service's <c>float.MaxValue</c>.</summary>
    internal const float NoConfidentEstimateSeconds = 3600f;

    private readonly BeastCaptureLedger? _ledger;
    private readonly Func<uint, bool?> _isPetUnlocked;

    /// <summary>When Capture was fired at each target, by game object id.</summary>
    private readonly Dictionary<ulong, DateTime> _appliedUtc = new();

    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    /// <param name="isPetUnlocked">Bestiary number to owned; null while the Bestiary has not loaded.</param>
    public CaptureModule(BeastCaptureLedger? ledger, Func<uint, bool?>? isPetUnlocked = null)
    {
        _ledger = ledger;
        _isPetUnlocked = isPetUnlocked ?? (_ => null);
    }

    public bool TryExecute(IArtemisContext context, bool isMoving) => false;

    public void UpdateDebugState(IArtemisContext context) { }

    public void CollectCandidates(IArtemisContext context, RotationScheduler scheduler, bool isMoving)
    {
        var cfg = context.Configuration.Beastmaster;
        if (!cfg.EnableAutoCapture || !context.InCombat)
            return;

        var player = context.Player;
        var target = context.TargetingService.FindEnemyForAction(
            context.Configuration.Targeting.EnemyStrategy,
            BSTActions.Capture.ActionId,
            player);

        if (target is null)
            return;

        var name = target.Name.TextValue;
        var listed = BstCaptureMobs.BeastFor(name);
        var check = CheckTarget(
            name,
            _ledger?.Find(name),
            _ledger?.IsNoPact(name) == true,
            listed,
            listed is null ? null : _isPetUnlocked((uint)listed.BestiaryNo),
            player.Level,
            (target as Dalamud.Game.ClientState.Objects.Types.ICharacter)?.Level ?? 0);
        if (!check.Go)
        {
            context.Debug.CaptureState = check.Why;
            return;
        }

        // One attempt per target per window.
        if (_appliedUtc.TryGetValue(target.GameObjectId, out var appliedAt)
            && (UtcNow() - appliedAt).TotalSeconds < BSTActions.CaptureWindowSeconds)
        {
            context.Debug.CaptureState = $"{name}: already captured this pull";
            return;
        }

        if (!ActionAvailability.MeetsLevelAndLearned(player.Level, context.ActionService, BSTActions.Capture)
            || context.ActionService.GetActionStatusCode(BSTActions.Capture.ActionId, target.GameObjectId) != 0)
        {
            context.Debug.CaptureState = $"{name}: Capture not usable";
            return;
        }

        var ttk = context.TimeToKillService?.GetTtkSeconds(target.GameObjectId) ?? float.MaxValue;
        var decision = Decide(ttk, cfg.CaptureLeadSeconds, cfg.CaptureSafetyMarginSeconds);

        context.Debug.CaptureState = decision.Reason(name, ttk);
        if (!decision.Fire)
            return;

        var targetId = target.GameObjectId;
        scheduler.PushGcd(ArtemisAbilities.Capture, targetId, priority: 5, onDispatched: _ =>
        {
            _appliedUtc[targetId] = UtcNow();
            context.Debug.PlannedAction = BSTActions.Capture.Name;
        });
    }

    internal readonly record struct TargetCheck(bool Go, string Why);

    /// <summary>
    /// Whether this enemy is worth a Capture. The Bestiary's record beats an old scan; a scan decides otherwise, except a
    /// "too strong" scan of a listed enemy, which the level check re-decides. Capture needs you at or above its level.
    /// </summary>
    internal static TargetCheck CheckTarget(
        string name, BeastCaptureEntry? scan, bool noPact, BstFamiliar? listed, bool? listedOwned,
        int playerLevel, int targetLevel)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new(false, "no target");
        if (noPact)
            return new(false, DescribeSkip(name, scan, noPact: true));
        if (listed != null && listedOwned == true)
            return new(false, $"{name}: {listed.Name} is already in your Bestiary");

        if (scan != null && !(listed != null && scan.Difficulty == BeastCaptureDifficulty.LevelGated))
        {
            var capturable = scan.Capturable == true && scan.AlreadyCaptured != true
                && scan.Difficulty is not (BeastCaptureDifficulty.Impossible or BeastCaptureDifficulty.LevelGated);
            return capturable
                ? new(true, $"{name}: scanned capturable")
                : new(false, DescribeSkip(name, scan));
        }

        if (listed == null)
            return new(false, $"{name}: not in the capture list and not scanned — use Gauge on it");
        if (listedOwned == null)
            return new(false, $"{name} ({listed.Name}): Bestiary not loaded yet");
        if (targetLevel > playerLevel)
            return new(false, $"{name} ({listed.Name}): level {targetLevel} is above you");
        return new(true, $"{name}: a {listed.Name} you haven't caught");
    }

    internal readonly record struct CaptureDecision(bool Fire, string Why)
    {
        public string Reason(string name, float ttk) =>
            ttk >= NoConfidentEstimateSeconds
                ? $"{name}: {Why}"
                : $"{name}: {Why} (ttk {ttk:0.0}s)";
    }

    /// <summary>
    /// Whether Capture fires now. <paramref name="leadSeconds"/> (how close to death to fire) is clamped to the debuff
    /// window minus <paramref name="safetyMargin"/>.
    /// </summary>
    internal static CaptureDecision Decide(float ttkSeconds, float leadSeconds, float safetyMargin)
    {
        if (float.IsNaN(ttkSeconds) || ttkSeconds >= NoConfidentEstimateSeconds)
            return new CaptureDecision(false, "no confident TTK — leaving it to you");

        var margin = Math.Max(0f, safetyMargin);

        // The whole remaining fight has to fit inside the debuff with the margin to spare.
        var latestSafe = BSTActions.CaptureWindowSeconds - margin;
        var lead = Math.Min(Math.Max(0f, leadSeconds), latestSafe);

        if (ttkSeconds > latestSafe)
            return new CaptureDecision(false, "too long to live — debuff would expire first");

        if (ttkSeconds > lead)
            return new CaptureDecision(false, "holding for a later application");

        return new CaptureDecision(true, "firing Capture");
    }

    /// <summary>Why auto-capture is leaving this target alone, in terms the player can act on.</summary>
    internal static string DescribeSkip(string name, BeastCaptureEntry? entry, bool noPact = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "no target";
        if (noPact)
            return $"{name}: no pact possible";
        if (entry is null)
            return $"{name}: not scanned yet — use Gauge on it";
        if (entry.AlreadyCaptured == true)
            return $"{name}: already in your Bestiary";
        return entry.Difficulty switch
        {
            BeastCaptureDifficulty.LevelGated => $"{name}: too strong for you yet",
            BeastCaptureDifficulty.Impossible => $"{name}: no pact possible",
            _ when entry.Capturable is null => $"{name}: scan reply not understood yet",
            _ => $"{name}: not capturable",
        };
    }

    public void Reset() => _appliedUtc.Clear();
}
