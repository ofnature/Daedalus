using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using Dalamud.Plugin.Services;
using Daedalus.Models;
using Daedalus.Services.Analytics;

using LuminaAction = Lumina.Excel.Sheets.Action;

namespace Daedalus.Services;

public sealed class ActionTracker : IActionTracker
{
    private readonly IDataManager dataManager;
    private readonly int historySize;

    private readonly LinkedList<ActionAttempt> history = new();
    private readonly object historyLock = new();
    private readonly ConcurrentDictionary<uint, string> _actionNameCache = new();
    private IReadOnlyList<ActionAttempt>? cachedHistory;
    private int cachedVersion;
    private int historyVersion;

    // Uptime is summed from logged GCD recasts (XIVAnalysis style), not sampled per frame.
    private DateTime? combatStartTime;
    private float totalGcdTimeSeconds;
    private float lastCombatGcdUptime;
    private DateTime? lastSuccessfulCast;

    public float DebugGcdRemaining { get; private set; }
    public bool DebugIsCasting { get; private set; }
    public bool DebugHasAnimLock { get; private set; }
    public bool DebugGcdReady { get; private set; }
    public bool DebugIsActive { get; private set; }

    public string LastDowntimeReason { get; private set; } = "";
    public DateTime LastDowntimeTime { get; private set; }
    private bool wasOnGcdLastFrame = true;
    private int _downtimeEventCount;
    public int DowntimeEventCount => _downtimeEventCount;

    private float movementDowntimeSeconds;
    private float deathDowntimeSeconds;
    private float mechanicDowntimeSeconds;
    private float unforcedDowntimeSeconds;
    private Vector3 lastPlayerPosition;
    private DateTime lastFrameTime;
    private const float MovementThreshold = 0.5f; // yalms since the last frame

    // Windows where the player could not act (death, Willful, Stun).
    private readonly List<(DateTime Start, DateTime End)> incapacitationWindows = new();
    private DateTime? incapacitationStart;
    private bool wasIncapacitatedLastFrame;


    private int totalAttempts;
    private int successfulCasts;
    private readonly Dictionary<ActionResult, int> failureReasons = new();
    private readonly Dictionary<uint, int> spellUsageCounts = new();

    public int HistorySize => historySize;

    public ActionTracker(
        IDataManager dataManager,
        Configuration configuration)
    {
        this.dataManager = dataManager;
        this.historySize = configuration.Debug.ActionHistorySize;
    }

    public void LogAttempt(
        uint actionId,
        string? targetName,
        uint? targetHp,
        ActionResult result,
        byte playerLevel,
        uint? statusCode = null,
        int? aoeTargetCount = null)
    {
        var now = DateTime.Now;

        var spellName = GetActionName(actionId);
        var failureReason = statusCode.HasValue && statusCode.Value != 0
            ? ActionAttempt.StatusCodeDescription(statusCode.Value)
            : result switch
            {
                ActionResult.NoTarget => "No valid target found",
                ActionResult.Failed => "UseAction returned false",
                _ => null
            };

        lock (historyLock)
        {
            var timeSinceLastCast = lastSuccessfulCast.HasValue
                ? (float)(now - lastSuccessfulCast.Value).TotalSeconds
                : 0f;

            var attempt = new ActionAttempt
            {
                Timestamp = now,
                SpellName = spellName,
                ActionId = actionId,
                TargetName = targetName,
                TargetHp = targetHp,
                Result = result,
                PlayerLevel = playerLevel,
                FailureReason = failureReason,
                TimeSinceLastCast = timeSinceLastCast,
                StatusCode = statusCode,
                AoeTargetCount = aoeTargetCount
            };

            totalAttempts++;
            if (result == ActionResult.Success)
            {
                successfulCasts++;
                lastSuccessfulCast = now;

                spellUsageCounts.TryGetValue(actionId, out var spellCount);
                spellUsageCounts[actionId] = spellCount + 1;
            }
            else
            {
                failureReasons.TryGetValue(result, out var count);
                failureReasons[result] = count + 1;
            }

            history.AddFirst(attempt);
            while (history.Count > HistorySize)
            {
                history.RemoveLast();
            }
            historyVersion++;
        }
    }

    /// <summary>Returns a cached snapshot, rebuilt only when the history changed.</summary>
    public IReadOnlyList<ActionAttempt> GetHistory()
    {
        lock (historyLock)
        {
            if (cachedHistory == null || cachedVersion != historyVersion)
            {
                cachedHistory = history.ToArray();
                cachedVersion = historyVersion;
            }
            return cachedHistory;
        }
    }

    public void TrackGcdState(bool gcdReady, float gcdRemaining = 0, bool isCasting = false, bool hasAnimLock = false, bool isActive = false)
    {
        TrackGcdState(gcdReady, gcdRemaining, isCasting, hasAnimLock, isActive, true, Vector3.Zero, false);
    }

    /// <summary>Called every frame in combat.</summary>
    /// <param name="playerAlive">False while the player cannot act (dead or incapacitated).</param>
    public void TrackGcdState(
        bool gcdReady,
        float gcdRemaining,
        bool isCasting,
        bool hasAnimLock,
        bool isActive,
        bool playerAlive,
        Vector3 playerPosition,
        bool inMechanicWindow)
    {
        var now = DateTime.Now;
        var deltaTime = lastFrameTime != default
            ? (float)(now - lastFrameTime).TotalSeconds
            : 0f;
        lastFrameTime = now;

        deltaTime = Math.Min(deltaTime, 0.1f);

        if (gcdReady && wasOnGcdLastFrame)
        {
            Interlocked.Increment(ref _downtimeEventCount);
            lock (historyLock)
            {
                LastDowntimeTime = now;
                LastDowntimeReason = $"GCD:{gcdRemaining:F2}s Cast:{isCasting} Anim:{hasAnimLock} Active:{isActive}";
            }
        }
        wasOnGcdLastFrame = !gcdReady;

        var isIncapacitated = !playerAlive;
        lock (historyLock)
        {
            DebugGcdRemaining = gcdRemaining;
            DebugIsCasting = isCasting;
            DebugHasAnimLock = hasAnimLock;
            DebugGcdReady = gcdReady;
            DebugIsActive = isActive;

            if (combatStartTime != null)
            {
                if (isIncapacitated && !wasIncapacitatedLastFrame)
                {
                    incapacitationStart = now;
                }
                else if (!isIncapacitated && wasIncapacitatedLastFrame && incapacitationStart.HasValue)
                {
                    incapacitationWindows.Add((incapacitationStart.Value, now));
                    incapacitationStart = null;
                }

                if (deltaTime > 0)
                {
                    if (isIncapacitated)
                    {
                        deathDowntimeSeconds += deltaTime;
                    }
                    else if (gcdReady)
                    {
                        if (HasMovedSignificantly(playerPosition))
                        {
                            movementDowntimeSeconds += deltaTime;
                        }
                        else if (inMechanicWindow)
                        {
                            mechanicDowntimeSeconds += deltaTime;
                        }
                        else
                        {
                            unforcedDowntimeSeconds += deltaTime;
                        }
                    }
                }
            }
            wasIncapacitatedLastFrame = isIncapacitated;
        }

        if (playerPosition != Vector3.Zero)
        {
            lastPlayerPosition = playerPosition;
        }
    }

    private bool HasMovedSignificantly(Vector3 currentPosition)
    {
        if (currentPosition == Vector3.Zero)
            return false;

        if (lastPlayerPosition == Vector3.Zero)
        {
            lastPlayerPosition = currentPosition;
            return false;
        }

        var distance = Vector3.Distance(lastPlayerPosition, currentPosition);
        return distance > MovementThreshold;
    }

    public IReadOnlyList<(DateTime Start, DateTime End)> GetIncapacitationWindows()
    {
        lock (historyLock)
        {
            return incapacitationWindows.ToList();
        }
    }

    public DowntimeBreakdown GetDowntimeBreakdown()
    {
        lock (historyLock)
        {
            var total = movementDowntimeSeconds + deathDowntimeSeconds +
                        mechanicDowntimeSeconds + unforcedDowntimeSeconds;

            return new DowntimeBreakdown
            {
                TotalDowntimeSeconds = total,
                MovementSeconds = movementDowntimeSeconds,
                DeathSeconds = deathDowntimeSeconds,
                MechanicSeconds = mechanicDowntimeSeconds,
                UnforcedSeconds = unforcedDowntimeSeconds
            };
        }
    }

    public void StartCombat()
    {
        lock (historyLock)
        {
            if (combatStartTime == null)
            {
                combatStartTime = DateTime.Now;
                totalGcdTimeSeconds = 0f;
                lastCombatGcdUptime = 0f;

                movementDowntimeSeconds = 0f;
                deathDowntimeSeconds = 0f;
                mechanicDowntimeSeconds = 0f;
                unforcedDowntimeSeconds = 0f;
                lastPlayerPosition = Vector3.Zero;
                lastFrameTime = DateTime.Now;
                incapacitationWindows.Clear();
                incapacitationStart = null;
                wasIncapacitatedLastFrame = false;
            }
        }
    }

    /// <summary>Keeps the final uptime readable after combat.</summary>
    public void EndCombat()
    {
        lock (historyLock)
        {
            if (combatStartTime != null)
            {
                lastCombatGcdUptime = CalculateGcdUptime();
                var duration = (DateTime.Now - combatStartTime.Value).TotalSeconds;

                // Show the excused downtime: 100% uptime only means no unforced idling.
                var excused = "";
                if (movementDowntimeSeconds >= 1 || mechanicDowntimeSeconds >= 1 || deathDowntimeSeconds >= 1)
                {
                    var parts = new List<string>(3);
                    if (movementDowntimeSeconds >= 1) parts.Add($"movement {movementDowntimeSeconds:F0}s");
                    if (mechanicDowntimeSeconds >= 1) parts.Add($"mechanic {mechanicDowntimeSeconds:F0}s");
                    if (deathDowntimeSeconds >= 1) parts.Add($"dead {deathDowntimeSeconds:F0}s");
                    excused = $" — excused: {string.Join(", ", parts)}";
                }

                InsertMarker($"--- Combat ended ({duration:F0}s, uptime {lastCombatGcdUptime:F0}%{excused}) ---");
            }
            combatStartTime = null;
        }
    }

    private void InsertMarker(string text)
    {
        var marker = new ActionAttempt
        {
            Timestamp = DateTime.Now,
            SpellName = text,
            ActionId = 0,
            Result = ActionResult.NotInCombat,
        };
        history.AddFirst(marker);
        while (history.Count > HistorySize)
            history.RemoveLast();
        historyVersion++;
    }

    /// <summary><paramref name="gcdDuration"/> is the real recast time from ActionManager.</summary>
    public void LogGcdCast(float gcdDuration)
    {
        lock (historyLock)
        {
            if (combatStartTime != null)
            {
                totalGcdTimeSeconds += gcdDuration;
            }
        }
    }

    /// <summary>Percent; out of combat, the last combat's value.</summary>
    public float GetGcdUptime()
    {
        lock (historyLock)
        {
            if (combatStartTime == null)
                return lastCombatGcdUptime;

            return CalculateGcdUptime();
        }
    }

    private float CalculateGcdUptime()
    {
        if (combatStartTime == null)
            return 0f;

        var combatDuration = (DateTime.Now - combatStartTime.Value).TotalSeconds;
        if (combatDuration <= 0)
            return 0f;

        // Queue-window overlap can push this past 100%.
        var uptime = (float)(totalGcdTimeSeconds / combatDuration) * 100f;
        return Math.Min(uptime, 100f);
    }

    public float GetAverageTimeBetweenCasts()
    {
        lock (historyLock)
        {
            if (history.Count < 2)
                return 0f;

            float totalTime = 0f;
            int count = 0;
            DateTime? lastSuccessTime = null;

            foreach (var attempt in history)
            {
                if (attempt.Result != ActionResult.Success)
                    continue;

                if (lastSuccessTime.HasValue)
                {
                    totalTime += (float)(lastSuccessTime.Value - attempt.Timestamp).TotalSeconds;
                    count++;
                }
                lastSuccessTime = attempt.Timestamp;
            }

            return count > 0 ? totalTime / count : 0f;
        }
    }

    public float GetSuccessRate()
    {
        lock (historyLock)
        {
            if (totalAttempts == 0)
                return 0f;

            return (float)successfulCasts / totalAttempts * 100f;
        }
    }

    public (ActionResult reason, int count)? GetMostCommonFailure()
    {
        lock (historyLock)
        {
            if (failureReasons.Count == 0)
                return null;

            var most = failureReasons.MaxBy(kvp => kvp.Value);
            return (most.Key, most.Value);
        }
    }

    public (int total, int success, float successRate, float gcdUptime, float avgCastGap) GetStatistics()
    {
        lock (historyLock)
        {
            var total = totalAttempts;
            var success = successfulCasts;
            var successRate = total == 0 ? 0f : (float)success / total * 100f;

            return (
                total,
                success,
                successRate,
                GetGcdUptime(),
                GetAverageTimeBetweenCasts()
            );
        }
    }

    public void Clear()
    {
        lock (historyLock)
        {
            history.Clear();
            cachedHistory = null;
            historyVersion++;
            totalAttempts = 0;
            successfulCasts = 0;
            failureReasons.Clear();
            spellUsageCounts.Clear();
            lastSuccessfulCast = null;

            combatStartTime = null;
            totalGcdTimeSeconds = 0f;
            lastCombatGcdUptime = 0f;
            Interlocked.Exchange(ref _downtimeEventCount, 0);

            movementDowntimeSeconds = 0f;
            deathDowntimeSeconds = 0f;
            mechanicDowntimeSeconds = 0f;
            unforcedDowntimeSeconds = 0f;
            lastPlayerPosition = Vector3.Zero;
            lastFrameTime = default;
            incapacitationWindows.Clear();
            incapacitationStart = null;
            wasIncapacitatedLastFrame = false;
        }
    }

    /// <summary>Clears only the spell usage counts.</summary>
    public void ClearSpellUsageCounts()
    {
        lock (historyLock)
        {
            spellUsageCounts.Clear();
        }
    }

    /// <summary>Sorted by count, highest first.</summary>
    public List<(string name, uint actionId, int count)> GetSpellUsageCounts()
    {
        Dictionary<uint, int> snapshot;
        lock (historyLock)
        {
            snapshot = new Dictionary<uint, int>(spellUsageCounts);
        }

        var result = new List<(string name, uint actionId, int count)>();
        foreach (var (actionId, count) in snapshot)
        {
            var name = GetActionName(actionId);
            result.Add((name, actionId, count));
        }

        result.Sort((a, b) => b.count.CompareTo(a.count));
        return result;
    }

    private string GetActionName(uint actionId)
    {
        return _actionNameCache.GetOrAdd(actionId, id =>
        {
            var actionSheet = dataManager.GetExcelSheet<LuminaAction>();
            if (actionSheet == null)
                return $"Action {id}";

            var row = actionSheet.GetRowOrDefault(id);
            if (!row.HasValue)
                return $"Action {id}";

            var name = row.Value.Name.ToString();
            return string.IsNullOrEmpty(name) ? $"Action {id}" : name;
        });
    }
}
