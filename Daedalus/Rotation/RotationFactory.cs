using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dalamud.Plugin.Services;
using Daedalus.Services;

namespace Daedalus.Rotation;

public sealed class RotationFactory
{
    private readonly ServiceContainer _services;
    private readonly IPluginLog _log;
    private readonly HashSet<IRotation> _createdRotations = new();

    public IReadOnlyCollection<IRotation> CreatedRotations => _createdRotations;

    public RotationFactory(ServiceContainer services, IPluginLog log)
    {
        _services = services;
        _log = log;
    }

    public int DiscoverAndRegisterFactories(RotationManager manager)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var rotationTypes = assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<RotationAttribute>() != null)
            .Where(t => typeof(IRotation).IsAssignableFrom(t))
            .Where(t => !t.IsAbstract && !t.IsInterface);

        int count = 0;
        foreach (var type in rotationTypes)
        {
            try
            {
                var attr = type.GetCustomAttribute<RotationAttribute>()!;
                var capturedType = type;

                foreach (var jobId in attr.JobIds)
                {
                    manager.RegisterFactory(jobId, () => CreateRotationAndTrack(capturedType));
                }

                count++;
                _log.Debug("Registered factory for rotation {Name} (jobs: {Jobs})",
                    attr.Name, string.Join(", ", attr.JobIds));
            }
            catch (Exception ex)
            {
                _log.Error(ex, "Failed to register factory for {Type}", type.Name);
            }
        }

        _log.Information("Discovered and registered {Count} rotation factories", count);
        return count;
    }

    private IRotation CreateRotationAndTrack(Type rotationType)
    {
        var rotation = CreateRotation(rotationType)
            ?? throw new InvalidOperationException($"Failed to create rotation {rotationType.Name}");
        _createdRotations.Add(rotation);
        return rotation;
    }

    /// <summary>Uses the longest constructor whose required parameters the service container can resolve; null if none.</summary>
    public IRotation? CreateRotation(Type rotationType)
    {
        var constructors = rotationType.GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .ToList();

        foreach (var constructor in constructors)
        {
            var parameters = constructor.GetParameters();
            var args = new object?[parameters.Length];
            bool canResolve = true;

            for (int i = 0; i < parameters.Length; i++)
            {
                var paramType = parameters[i].ParameterType;
                var resolved = ResolveService(paramType);

                if (resolved == null && !parameters[i].HasDefaultValue)
                {
                    canResolve = false;
                    _log.Warning("[RotationFactory] Cannot resolve required parameter '{ParamName}' ({ParamType}) for rotation '{RotationType}'. Rotation will not be registered.",
                        parameters[i].Name ?? "unknown", paramType.Name, rotationType.Name);
                    break;
                }

                args[i] = resolved ?? parameters[i].DefaultValue;
            }

            if (canResolve)
            {
                return (IRotation)constructor.Invoke(args);
            }
        }

        _log.Warning("No suitable constructor found for rotation {Type}", rotationType.Name);
        return null;
    }

    public T? Create<T>() where T : class, IRotation
    {
        return CreateRotation(typeof(T)) as T;
    }

    public void TrackRotation(IRotation rotation)
    {
        _createdRotations.Add(rotation);
    }

    public void DisposeRotations()
    {
        foreach (var rotation in _createdRotations)
        {
            if (rotation is IDisposable disposable)
            {
                try
                {
                    disposable.Dispose();
                }
                catch (Exception ex)
                {
                    _log.Error(ex, "Error disposing rotation {Name}", rotation.Name);
                }
            }
        }

        _createdRotations.Clear();
    }

    private object? ResolveService(Type serviceType)
    {
        return _services.TryGet(serviceType, out var service) ? service : null;
    }
}
