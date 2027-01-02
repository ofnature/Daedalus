using System;
using System.Numerics;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Debug;

public enum RevivalKind
{
    Raised,

    /// <summary>Returned to a spawn point.</summary>
    Released,
}

/// <summary>
/// Logs how long each death lasted and whether it ended in a raise or a release. A release within seconds means
/// something clicked the return prompt; one after the full raise window is the game's own timer.
/// </summary>
public sealed class DeathReleaseWatch
{
    /// <summary>A raise leaves you where you died, so anything this far is a relocation.</summary>
    public const float ReleaseDistanceYalms = 30f;

    private readonly IObjectTable? _objectTable;
    private readonly DebugLogService? _debugLog;

    private bool _wasDead;
    private DateTime _diedAtUtc;
    private Vector3 _diedAt;

    internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

    public DeathReleaseWatch(IObjectTable? objectTable, DebugLogService? debugLog)
    {
        _objectTable = objectTable;
        _debugLog = debugLog;
    }

    public double? LastDeathSeconds { get; private set; }

    public RevivalKind? LastRevival { get; private set; }

    /// <summary>By distance moved, since timing varies with who is raising.</summary>
    public static RevivalKind Classify(float movedYalms)
        => movedYalms > ReleaseDistanceYalms ? RevivalKind.Released : RevivalKind.Raised;

    public void Update()
    {
        var player = _objectTable?.LocalPlayer;
        if (player is null)
            return;

        var dead = player.IsDead;

        if (dead && !_wasDead)
        {
            _wasDead = true;
            _diedAtUtc = UtcNow();
            _diedAt = player.Position;
            _debugLog?.Log(DebugLogCategory.General, DebugLogSeverity.Warning,
                $"DIED at ({_diedAt.X:F1}, {_diedAt.Z:F1}) — timing until raise or release");
            return;
        }

        if (dead || !_wasDead)
            return;

        _wasDead = false;

        var seconds = (UtcNow() - _diedAtUtc).TotalSeconds;
        var moved = Vector3.Distance(_diedAt, player.Position);
        var kind = Classify(moved);

        LastDeathSeconds = seconds;
        LastRevival = kind;

        var verdict = kind == RevivalKind.Released
            ? seconds < 10
                ? "RELEASED almost immediately — something is clicking the return prompt"
                : "RELEASED — check whether this matches the raise window expiring"
            : "RAISED in place";

        _debugLog?.Log(DebugLogCategory.General,
            kind == RevivalKind.Released ? DebugLogSeverity.Warning : DebugLogSeverity.Info,
            $"{verdict}: dead for {seconds:F1}s, moved {moved:F0}y");
    }
}
