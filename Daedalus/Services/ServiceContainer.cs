using System;
using System.Collections.Generic;

namespace Daedalus.Services;

/// <summary>Singleton service registry; disposes registered disposables in reverse order.</summary>
public sealed class ServiceContainer : IDisposable
{
    private readonly Dictionary<Type, object> _services = new();
    private readonly List<IDisposable> _disposables = new();
    private bool _disposed;

    public ServiceContainer Register<T>(T instance) where T : class
    {
        ArgumentNullException.ThrowIfNull(instance);
        _services[typeof(T)] = instance;

        if (instance is IDisposable disposable)
            _disposables.Add(disposable);

        return this;
    }

    public ServiceContainer Register<TInterface, TImpl>(TImpl instance)
        where TInterface : class
        where TImpl : class, TInterface
    {
        ArgumentNullException.ThrowIfNull(instance);
        _services[typeof(TInterface)] = instance;
        _services[typeof(TImpl)] = instance;

        if (instance is IDisposable disposable && !_disposables.Contains(disposable))
            _disposables.Add(disposable);

        return this;
    }

    public T Get<T>() where T : class
    {
        if (_services.TryGetValue(typeof(T), out var service))
            return (T)service;

        throw new InvalidOperationException($"Service {typeof(T).Name} is not registered.");
    }

    public bool TryGet<T>(out T? service) where T : class
    {
        if (_services.TryGetValue(typeof(T), out var obj))
        {
            service = (T)obj;
            return true;
        }

        service = null;
        return false;
    }

    public bool TryGet(Type serviceType, out object? service)
    {
        return _services.TryGetValue(serviceType, out service);
    }

    public bool IsRegistered<T>() where T : class => _services.ContainsKey(typeof(T));

    public IEnumerable<object> AllServices => _services.Values;

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        for (int i = _disposables.Count - 1; i >= 0; i--)
        {
            try
            {
                _disposables[i].Dispose();
            }
            catch
            {
                // One failure must not stop the others.
            }
        }

        _disposables.Clear();
        _services.Clear();
    }
}
