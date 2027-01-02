using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Daedalus.Data;

namespace Daedalus.Rotation;

/// <summary>Creates each rotation the first time the player switches to one of its jobs.</summary>
public sealed class RotationManager : IDisposable
{
    private readonly Dictionary<uint, IRotation> _rotations = new();
    private readonly Dictionary<uint, Func<IRotation>> _factories = new();
    private readonly HashSet<IRotation> _uniqueRotations = new();
    private IRotation? _activeRotation;
    private uint _lastJobId;

    public IRotation? ActiveRotation => _activeRotation;

    public IEnumerable<IRotation> RegisteredRotations => _uniqueRotations;

    public void RegisterFactory(uint jobId, Func<IRotation> factory)
    {
        _factories[jobId] = factory;
    }

    public void Register(IRotation rotation)
    {
        foreach (var jobId in rotation.SupportedJobIds)
        {
            _rotations[jobId] = rotation;
        }
        _uniqueRotations.Add(rotation);
    }

    public bool UpdateActiveRotation(uint jobId)
    {
        if (jobId == _lastJobId && _activeRotation != null)
            return true;

        _lastJobId = jobId;

        if (_rotations.TryGetValue(jobId, out _activeRotation))
            return true;

        if (_factories.TryGetValue(jobId, out var factory))
        {
            _activeRotation = factory();

            foreach (var supportedJobId in _activeRotation.SupportedJobIds)
            {
                _rotations[supportedJobId] = _activeRotation;
            }

            _uniqueRotations.Add(_activeRotation);

            return true;
        }

        _activeRotation = null;
        return false;
    }

    public bool Execute(IPlayerCharacter player)
    {
        if (_activeRotation == null)
            return false;

        _activeRotation.Execute(player);
        return true;
    }

    public void NotifyTerritoryChanged(ushort territoryType)
    {
        foreach (var rotation in _uniqueRotations)
        {
            rotation.OnTerritoryChanged(territoryType);
        }
    }

    public bool HasRotationForJob(uint jobId) => _factories.ContainsKey(jobId);

    public IRotation? GetRotationForJob(uint jobId)
    {
        if (_rotations.TryGetValue(jobId, out var rotation))
            return rotation;

        if (_factories.TryGetValue(jobId, out var factory))
        {
            rotation = factory();
            foreach (var supportedJobId in rotation.SupportedJobIds)
            {
                _rotations[supportedJobId] = rotation;
            }
            _uniqueRotations.Add(rotation);
            return rotation;
        }

        return null;
    }

    public void Dispose()
    {
        foreach (var rotation in _uniqueRotations)
        {
            if (rotation is IDisposable disposable)
                disposable.Dispose();
        }
        _rotations.Clear();
        _factories.Clear();
        _uniqueRotations.Clear();
        _activeRotation = null;
    }
}
