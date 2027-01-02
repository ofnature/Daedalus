using System.Collections.Generic;
using Daedalus.Data;

namespace Daedalus.Services.Action;

public sealed class WeaveOptimizer : IWeaveOptimizer
{
    private readonly SortedList<int, PendingOgcd> _pendingOgcds = new();
    private int _nextSortKey; // keeps insertion order within a priority

    private float _gcdRemaining;
    private float _gcdTotal;
    private float _animationLockRemaining;
    private int _ogcdsUsedThisCycle;

    public WeaveMode RecommendedWeaveMode
    {
        get
        {
            if (_animationLockRemaining > FFXIVConstants.WeaveWindowBuffer)
                return WeaveMode.None;

            if (_gcdRemaining <= 0)
                return WeaveMode.None;

            var availableTime = _gcdRemaining - FFXIVTimings.ClipPreventionBuffer;

            if (availableTime < FFXIVTimings.AnimationLockBase)
                return WeaveMode.None;

            if (availableTime < FFXIVTimings.AnimationLockBase + 0.2f)
                return WeaveMode.Late;

            if (CanDoubleWeave && _ogcdsUsedThisCycle == 0)
                return WeaveMode.Double;

            return WeaveMode.Single;
        }
    }

    public bool CanDoubleWeave
    {
        get
        {
            var requiredTime = (FFXIVTimings.AnimationLockBase * 2) + FFXIVTimings.ClipPreventionBuffer;
            return _gcdTotal >= FFXIVTimings.DoubleWeaveThreshold &&
                   _gcdRemaining >= requiredTime &&
                   _animationLockRemaining <= FFXIVConstants.WeaveWindowBuffer;
        }
    }

    public float OptimalWeaveTime
    {
        get
        {
            if (_animationLockRemaining > FFXIVConstants.WeaveWindowBuffer)
                return _animationLockRemaining;

            if (_gcdRemaining <= 0)
                return -1f;

            return 0f;
        }
    }

    public int RemainingWeaveSlots
    {
        get
        {
            if (_animationLockRemaining > FFXIVConstants.WeaveWindowBuffer)
                return 0;

            if (_gcdRemaining <= FFXIVTimings.AnimationLockBase + FFXIVTimings.ClipPreventionBuffer)
                return 0;

            var availableTime = _gcdRemaining - FFXIVTimings.ClipPreventionBuffer;
            var slotsFromTime = (int)(availableTime / FFXIVTimings.AnimationLockBase);

            var maxRemaining = 2 - _ogcdsUsedThisCycle;

            return System.Math.Min(slotsFromTime, maxRemaining);
        }
    }

    public void RegisterPendingOgcd(uint actionId, OgcdPriority priority, float animationLock = 0.6f)
    {
        foreach (var kvp in _pendingOgcds)
        {
            if (kvp.Value.ActionId == actionId)
                return;
        }

        var sortKey = ((int)priority * 1000) + _nextSortKey++;

        _pendingOgcds.Add(sortKey, new PendingOgcd
        {
            ActionId = actionId,
            Priority = priority,
            AnimationLock = animationLock
        });
    }

    public uint GetNextOgcd()
    {
        if (_pendingOgcds.Count == 0)
            return 0;

        return _pendingOgcds.Values[0].ActionId;
    }

    public void RemoveOgcd(uint actionId)
    {
        int? keyToRemove = null;

        foreach (var kvp in _pendingOgcds)
        {
            if (kvp.Value.ActionId == actionId)
            {
                keyToRemove = kvp.Key;
                break;
            }
        }

        if (keyToRemove.HasValue)
            _pendingOgcds.Remove(keyToRemove.Value);
    }

    public void ClearPendingOgcds()
    {
        _pendingOgcds.Clear();
        _nextSortKey = 0;
    }

    public void Update(float gcdRemaining, float gcdTotal, float animationLockRemaining, int ogcdsUsedThisCycle)
    {
        var isNewCycle = gcdRemaining > _gcdRemaining + 0.5f;

        _gcdRemaining = gcdRemaining;
        _gcdTotal = gcdTotal;
        _animationLockRemaining = animationLockRemaining;
        _ogcdsUsedThisCycle = ogcdsUsedThisCycle;

        if (isNewCycle)
            ClearPendingOgcds();
    }

    public bool CanWeaveNow(float animationLock = 0.6f)
    {
        if (_animationLockRemaining > FFXIVConstants.WeaveWindowBuffer)
            return false;

        var requiredTime = animationLock + FFXIVTimings.ClipPreventionBuffer;
        return _gcdRemaining >= requiredTime;
    }

    private struct PendingOgcd
    {
        public uint ActionId;
        public OgcdPriority Priority;
        public float AnimationLock;
    }
}
