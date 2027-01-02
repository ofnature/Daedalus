using System.Diagnostics;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Targeting;

/// <summary>Decides whether a gap closer is safe, from engine hints and recent player-to-target distance.</summary>
public sealed class GapCloserSafetyService : IGapCloserSafetyService
{
    private readonly Configuration _configuration;
    private readonly ITargetManager _targetManager;

    // Ring buffer of (ms, distance) samples for the current target; reset when the target changes.
    private readonly (long timestampMs, float distance)[] _samples = new (long, float)[8];
    private int _sampleCount;
    private int _sampleHead; // next write index
    private ulong _trackedTargetId;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public string? LastBlockReason { get; private set; }

    /// <summary>True while the boss engine is steering a dodge; a dash toward the target would undo it.</summary>
    public System.Func<bool>? ExternalSteering { get; set; }

    /// <summary>Seconds the engine says the ground underfoot stays safe; a gap closer roots the character for its dash.</summary>
    public System.Func<float>? SecondsSafeHere { get; set; }

    /// <summary>Whether a dash from the first point ends somewhere survivable, asked about <see cref="GapCloserLanding"/>, not the player's spot.</summary>
    public System.Func<Vector3, Vector3, bool>? LandingSafe { get; set; }

    /// <summary>Where a gap closer stops: at the target's hitbox, short of its centre, as BossmodReborn aims the same check. Mechanics often end a few yalms short of the centre.</summary>
    public static Vector3 GapCloserLanding(Vector3 player, Vector3 target, float hitboxes)
    {
        var flat = new Vector2(target.X - player.X, target.Z - player.Z).Length();
        if (flat <= hitboxes || flat < 0.001f)
            return player;   // already at the hitbox: there is no dash
        return Vector3.Lerp(player, target, (flat - hitboxes) / flat);
    }

    /// <summary>Dash plus animation lock, measured on Onslaught.</summary>
    public const float GapCloserRootSeconds = 0.7f;

    public GapCloserSafetyService(Configuration configuration, ITargetManager targetManager)
    {
        _configuration = configuration;
        _targetManager = targetManager;
    }

    /// <inheritdoc />
    public void Update(IPlayerCharacter? player, IBattleChara? currentTarget)
    {
        if (player == null || currentTarget == null)
        {
            ResetSamples(0UL);
            return;
        }

        if (currentTarget.GameObjectId != _trackedTargetId)
        {
            ResetSamples(currentTarget.GameObjectId);
        }

        var distance = Vector2.Distance(
            new Vector2(player.Position.X, player.Position.Z),
            new Vector2(currentTarget.Position.X, currentTarget.Position.Z));

        var nowMs = _clock.ElapsedMilliseconds;

        _samples[_sampleHead] = (nowMs, distance);
        _sampleHead = (_sampleHead + 1) % _samples.Length;
        if (_sampleCount < _samples.Length)
            _sampleCount++;
    }

    /// <inheritdoc />
    public bool ShouldBlockGapCloser(IBattleChara target, IPlayerCharacter player)
    {
        if (!_configuration.Targeting.SafeGapCloser)
        {
            LastBlockReason = null;
            return false;
        }

        // The dodge owns the character: do not dash it back toward the boss.
        if (ExternalSteering?.Invoke() == true)
        {
            LastBlockReason = "boss engine is steering a dodge";
            return true;
        }

        // A dash roots the character, so ground that stops being safe inside that window traps the dodge.
        if (SecondsSafeHere?.Invoke() is { } safeFor && safeFor < GapCloserRootSeconds + 0.3f)
        {
            LastBlockReason = $"ground is only safe for {safeFor:0.0}s and the dash roots for {GapCloserRootSeconds:0.0}s";
            return true;
        }

        // Safe to stand on is not safe to land on: the dash ends on the target, where most mechanics are centred.
        if (LandingSafe is { } landingSafe
            && !landingSafe(player.Position, GapCloserLanding(player.Position, target.Position, target.HitboxRadius + player.HitboxRadius)))
        {
            LastBlockReason = "the dash would land in, or cross, ground that is about to go off";
            return true;
        }

        // Also block while damage is paused for having no target.
        if (_configuration.Targeting.PauseWhenNoTarget && _targetManager.Target == null)
        {
            LastBlockReason = "no target selected";
            return true;
        }

        // Only gap close onto the player's own selected enemy, never a strategy fallback.
        var userTarget = _targetManager.Target as IBattleNpc;
        if (userTarget == null || userTarget.GameObjectId != target.GameObjectId)
        {
            LastBlockReason = "target mismatch (only gap-close to your explicit target)";
            return true;
        }

        // A player gaining distance within the lookback is repositioning for a mechanic.
        if (IsPlayerMovingAway(target, player))
        {
            LastBlockReason = "moving away from target";
            return true;
        }

        LastBlockReason = null;
        return false;
    }

    private bool IsPlayerMovingAway(IBattleChara target, IPlayerCharacter player)
    {
        if (_sampleCount < 2)
            return false;

        var lookbackMs = _configuration.Targeting.GapCloserMovementLookbackMs;
        var awayThreshold = _configuration.Targeting.GapCloserMovementAwayThresholdY;
        var nowMs = _clock.ElapsedMilliseconds;

        float oldestDistance = -1f;
        long oldestAgeMs = 0;
        for (int i = 0; i < _sampleCount; i++)
        {
            var idx = (_sampleHead - 1 - i + _samples.Length) % _samples.Length;
            var sample = _samples[idx];
            var ageMs = nowMs - sample.timestampMs;
            if (ageMs <= lookbackMs)
            {
                oldestDistance = sample.distance;
                oldestAgeMs = ageMs;
            }
            else
            {
                break;
            }
        }

        if (oldestDistance < 0f || oldestAgeMs < 100)
            return false;

        var currentDistance = Vector2.Distance(
            new Vector2(player.Position.X, player.Position.Z),
            new Vector2(target.Position.X, target.Position.Z));

        return currentDistance - oldestDistance >= awayThreshold;
    }

    private void ResetSamples(ulong newTargetId)
    {
        _trackedTargetId = newTargetId;
        _sampleCount = 0;
        _sampleHead = 0;
    }
}
