// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;

namespace Forma;

/// <summary>Creates or populates views compiled by a Forma authoring toolchain.</summary>
public static class ViewLoader
{
    private static readonly Dictionary<Type, Func<IServiceProvider, object>> Factories = new();
    private static class Registry<T> where T : class
    {
        public static Func<IServiceProvider, T> Build;
        public static Action<IServiceProvider, T> Populate;
        [ThreadStatic] internal static Action<IServiceProvider, T> PreviewPopulate;
    }

    /// <summary>Registers the constructor and population delegates emitted for a compiled view.</summary>
    public static void Register<T>(Func<IServiceProvider, T> build, Action<IServiceProvider, T> populate) where T : class
    {
        Registry<T>.Build = build ?? throw new ArgumentNullException(nameof(build));
        Registry<T>.Populate = populate ?? throw new ArgumentNullException(nameof(populate));
        lock (Factories) Factories[typeof(T)] = serviceProvider => build(serviceProvider);
    }

    /// <summary>Registers the compiled delegate that populates an existing code-behind instance.</summary>
    public static void RegisterPopulate<T>(Action<IServiceProvider, T> populate) where T : class
    {
        Registry<T>.Populate = populate ?? throw new ArgumentNullException(nameof(populate));
    }

    /// <summary>Creates a view using the compiled factory registered for its type.</summary>
    public static T Load<T>(IServiceProvider serviceProvider = null) where T : class
    {
        var build = Registry<T>.Build;
        if (build == null) throw new InvalidOperationException($"No compiled Forma view factory is registered for {typeof(T).FullName}.");
        return build(serviceProvider);
    }

    /// <summary>Creates a view using the compiled factory registered for the specified runtime type.</summary>
    public static object Load(Type type, IServiceProvider serviceProvider = null)
    {
        if (type == null) throw new ArgumentNullException(nameof(type));
        Func<IServiceProvider, object> build;
        lock (Factories)
            if (!Factories.TryGetValue(type, out build))
                throw new InvalidOperationException($"No compiled Forma view factory is registered for {type.FullName}.");
        return build(serviceProvider);
    }

    internal static T CreatePreview<T>(Func<T> create, Action<IServiceProvider, T> populate) where T : class
    {
        var previous = Registry<T>.PreviewPopulate;
        T loaded = null;
        Registry<T>.PreviewPopulate = (provider, instance) =>
        {
            loaded = instance;
            Registry<T>.PreviewPopulate = null;
            populate(provider, instance);
        };
        try
        {
            var view = create();
            if (view == null || !ReferenceEquals(view, loaded))
                throw new InvalidOperationException("The preview factory must return the view populated by ViewLoader.Load(this).");
            return view;
        }
        finally
        {
            Registry<T>.PreviewPopulate = previous;
        }
    }

    /// <summary>Populates an existing instance with its compiled controls, bindings, and handlers.</summary>
    public static void Load<T>(T instance, IServiceProvider serviceProvider = null) where T : class
    {
        if (instance == null) throw new ArgumentNullException(nameof(instance));
        var populate = Registry<T>.PreviewPopulate ?? Registry<T>.Populate;
        if (populate == null) throw new InvalidOperationException($"No compiled Forma view populate method is registered for {typeof(T).FullName}.");
        populate(serviceProvider, instance);
    }
}
