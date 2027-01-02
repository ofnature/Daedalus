using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Services.Astrologian;

/// <summary>
/// Tracks Earthly Star by timer. It matures from Earthly Dominance (540 heal potency) to Giant
/// Dominance (720) after 10 seconds.
/// </summary>
public sealed class EarthlyStarService : IEarthlyStarService
{
    private readonly IObjectTable _objectTable;

    private DateTime _starPlacedTime = DateTime.MinValue;
    private Vector3? _starPosition;
    private bool _isStarPlaced;

    /// <summary>Seconds until Giant Dominance.</summary>
    public const float MaturationTime = 10f;

    /// <summary>Seconds before the star detonates on its own.</summary>
    public const float MaxDuration = 20f;

    /// <summary>Yalms.</summary>
    public const float StarRadius = 8f;

    public EarthlyStarService(IObjectTable objectTable)
    {
        _objectTable = objectTable;
    }

    public bool IsStarPlaced => _isStarPlaced && (DateTime.UtcNow - _starPlacedTime).TotalSeconds < MaxDuration;

    public bool IsStarMature => IsStarPlaced && (DateTime.UtcNow - _starPlacedTime).TotalSeconds >= MaturationTime;

    /// <summary>Seconds; 0 when mature or not placed.</summary>
    public float TimeUntilMature
    {
        get
        {
            if (!IsStarPlaced)
                return 0f;

            var elapsed = (float)(DateTime.UtcNow - _starPlacedTime).TotalSeconds;
            if (elapsed >= MaturationTime)
                return 0f;

            return MaturationTime - elapsed;
        }
    }

    /// <summary>Seconds before the star detonates on its own.</summary>
    public float TimeRemaining
    {
        get
        {
            if (!IsStarPlaced)
                return 0f;

            var elapsed = (float)(DateTime.UtcNow - _starPlacedTime).TotalSeconds;
            return Math.Max(0f, MaxDuration - elapsed);
        }
    }

    public Vector3? StarPosition => IsStarPlaced ? _starPosition : null;

    /// <summary>Heal potency.</summary>
    public int CurrentPotency => IsStarMature ? 720 : 540;

    public int CurrentDamagePotency => IsStarMature ? 310 : 240;

    public void OnStarPlaced(Vector3 position)
    {
        _isStarPlaced = true;
        _starPlacedTime = DateTime.UtcNow;
        _starPosition = position;
    }

    /// <summary>Call when the star is detonated or expires.</summary>
    public void OnStarDetonated()
    {
        _isStarPlaced = false;
        _starPosition = null;
    }

    public void Update()
    {
        if (_isStarPlaced && (DateTime.UtcNow - _starPlacedTime).TotalSeconds >= MaxDuration)
        {
            OnStarDetonated();
        }
    }

    public int CountPartyMembersInStar(IEnumerable<IBattleChara> partyMembers)
    {
        if (!IsStarPlaced || _starPosition == null)
            return 0;

        var starPos = _starPosition.Value;
        return partyMembers.Count(member =>
            member != null &&
            !member.IsDead &&
            Vector3.Distance(member.Position, starPos) <= StarRadius);
    }

    public bool IsPositionInStar(Vector3 position)
    {
        if (!IsStarPlaced || _starPosition == null)
            return false;

        return Vector3.Distance(position, _starPosition.Value) <= StarRadius;
    }

    /// <param name="avgHpPercent">Average party HP, 0..1.</param>
    /// <param name="emergencyThreshold">At or below this, detonate without waiting for maturity.</param>
    public bool ShouldDetonate(
        IEnumerable<IBattleChara> partyMembers,
        float avgHpPercent,
        float threshold,
        int minTargets,
        float emergencyThreshold,
        bool waitForMature)
    {
        if (!IsStarPlaced)
            return false;

        var membersInRange = CountPartyMembersInStar(partyMembers);
        if (membersInRange < minTargets)
            return false;

        if (avgHpPercent <= emergencyThreshold)
            return true;

        if (avgHpPercent <= threshold)
        {
            if (waitForMature)
            {
                return IsStarMature || TimeRemaining < 3f;
            }
            return true;
        }

        // About to expire with anyone injured.
        if (TimeRemaining < 3f && avgHpPercent < 0.95f)
            return true;

        return false;
    }

    public string GetDebugInfo()
    {
        if (!IsStarPlaced)
            return "Star: Not Placed";

        var state = IsStarMature ? "Giant Dominance" : "Earthly Dominance";
        var timeInfo = IsStarMature
            ? $"{TimeRemaining:F1}s remaining"
            : $"{TimeUntilMature:F1}s to mature";

        return $"Star: {state} | {timeInfo} | Potency: {CurrentPotency}";
    }
}

public interface IEarthlyStarService
{
    bool IsStarPlaced { get; }

    bool IsStarMature { get; }

    float TimeUntilMature { get; }

    float TimeRemaining { get; }

    Vector3? StarPosition { get; }

    /// <summary>Heal potency.</summary>
    int CurrentPotency { get; }

    int CurrentDamagePotency { get; }

    void OnStarPlaced(Vector3 position);

    void OnStarDetonated();

    void Update();

    int CountPartyMembersInStar(IEnumerable<IBattleChara> partyMembers);

    bool IsPositionInStar(Vector3 position);

    bool ShouldDetonate(
        IEnumerable<IBattleChara> partyMembers,
        float avgHpPercent,
        float threshold,
        int minTargets,
        float emergencyThreshold,
        bool waitForMature);

    string GetDebugInfo();
}
