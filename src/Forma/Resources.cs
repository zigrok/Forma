// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using Forma.Xaml;

namespace Forma
{
    /// <summary>The control a style set was attached to while its setters apply, so a setter's StaticResource also resolves from where the style was defined.</summary>
    internal static class StyleApplicationScope
    {
        [ThreadStatic] private static Control _current;
        public static Control Current => _current;
        public static IDisposable Enter(Control scope)
        {
            var previous = _current;
            _current = scope;
            return new Restore(previous);
        }

        private sealed class Restore : IDisposable
        {
            private readonly Control _previous;
            public Restore(Control previous) => _previous = previous;
            public void Dispose() => _current = _previous;
        }
    }

    public static class StaticResource
    {
        public static T Resolve<T>(Control target, string key)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            object value;
            if (!target.TryFindResource(key, out value) && !(StyleApplicationScope.Current?.TryFindResource(key, out value) ?? false))
                throw new KeyNotFoundException($"Resource '{key}' was not found.");
            if (value is T typed) return typed;
            throw new InvalidCastException($"Resource '{key}' is {value?.GetType().FullName ?? "null"}, not {typeof(T).FullName}.");
        }
    }

    public static class DynamicResource
    {
        public static IDisposable Attach<T>(
            Control root,
            Control target,
            ViewProperty<T> property,
            string key,
            Func<object, T> convert = null,
            ViewValueLayer layer = ViewValueLayer.Local,
            long priority = 0)
        {
            return ViewAttachment.RegisterReactivatable(root, () =>
                new DynamicResourceExpression<T>(target, property, key, convert, layer, priority));
        }
    }

    /// <summary>A style setter whose value follows a resource: when the resource changes, controls the style already applied to update.</summary>
    public sealed class DynamicStyleSetter<T> : IStyleSetter, IStyleSetterInfo
    {
        private readonly ViewProperty<T> _property;
        private readonly string _key;
        private readonly Func<object, T> _convert;

        /// <summary>Creates a setter that reads <paramref name="resourceKey"/> live, optionally converting the value.</summary>
        public DynamicStyleSetter(ViewProperty<T> property, string resourceKey, Func<object, T> convert = null)
        {
            _property = property ?? throw new ArgumentNullException(nameof(property));
            _key = string.IsNullOrEmpty(resourceKey) ? throw new ArgumentException("A resource key is required.", nameof(resourceKey)) : resourceKey;
            _convert = convert;
        }

        // The inspector shows a var(--token) setter like any other: the property, and the value the token currently has for the control.
        string IStyleSetterInfo.PropertyName => _property.Name;
        object IStyleSetterInfo.ValueFor(Control control)
        {
            var scope = StyleApplicationScope.Current;
            if (control.TryFindResource(_key, out var found) || (scope?.TryFindResource(_key, out found) ?? false))
                return _convert == null ? found : _convert(found);
            return "{DynamicResource " + _key + "} (unresolved)";
        }

        /// <summary>Applies the current resource value to <paramref name="control"/> at the given priority and returns a handle that removes it.</summary>
        public IDisposable Apply(Control control, long priority) =>
            new DynamicResourceExpression<T>(control, _property, _key, _convert, ViewValueLayer.Style, priority, StyleApplicationScope.Current);
    }

    internal sealed class DynamicResourceExpression<T> : IDisposable
    {
        private readonly Control _target;
        private readonly ViewProperty<T> _property;
        private readonly string _key;
        private readonly Func<object, T> _convert;
        private readonly ViewValueLayer _layer;
        private readonly long _priority;
        private readonly DynamicResourceSubscription _subscription;
        private ViewValueContribution<T> _value;
        private bool _disposed;

        private readonly Control _fallbackScope;

        public DynamicResourceExpression(Control target, ViewProperty<T> property, string key, Func<object, T> convert, ViewValueLayer layer, long priority, Control fallbackScope = null)
        {
            _fallbackScope = fallbackScope;
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _property = property ?? throw new ArgumentNullException(nameof(property));
            _key = string.IsNullOrEmpty(key) ? throw new ArgumentException("A resource key is required.", nameof(key)) : key;
            _convert = convert ?? (value => (T)value);
            _layer = layer;
            _priority = priority;
            try
            {
                _subscription = DynamicResourceSubscription.Subscribe(target, fallbackScope, Update);
                Update();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void Update()
        {
            if (_disposed) return;
            object found = null;
            if (_target.TryFindResource(_key, out found) || (_fallbackScope?.TryFindResource(_key, out found) ?? false))
            {
                var converted = _convert(found);
                if (_value == null) _value = ViewValues.Set(_target, _property, _layer, converted, _priority);
                else _value.Value = converted;
            }
            else
            {
                _value?.Dispose();
                _value = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _subscription?.Unsubscribe(Update);
            _value?.Dispose();
            _value = null;
        }
    }

    // Setters on the same control and style scope share the resource lookup chain.
    internal sealed class DynamicResourceSubscription
    {
        private static readonly ConditionalWeakTable<Control, List<DynamicResourceSubscription>> Subscriptions = new();
        private readonly Control _target;
        private readonly Control _fallbackScope;
        private readonly List<ResourceDictionary> _dictionaries = new();
        private readonly EventHandler _resourceChanged;
        private Action _changed;

        private DynamicResourceSubscription(Control target, Control fallbackScope, Action changed)
        {
            _target = target;
            _fallbackScope = fallbackScope;
            _changed = changed;
            _resourceChanged = (_, _) => _changed?.Invoke();
            _target.Attached += ContextChanged;
            _target.Detached += ContextChanged;
            _target.ParentChanged += ParentChanged;
            SubscribeDictionaries();
        }

        internal static DynamicResourceSubscription Subscribe(Control target, Control fallbackScope, Action changed)
        {
            var subscriptions = Subscriptions.GetOrCreateValue(target);
            foreach (var subscription in subscriptions)
            {
                if (!ReferenceEquals(subscription._fallbackScope, fallbackScope)) continue;
                subscription._changed += changed;
                return subscription;
            }

            var created = new DynamicResourceSubscription(target, fallbackScope, changed);
            subscriptions.Add(created);
            return created;
        }

        internal void Unsubscribe(Action changed)
        {
            _changed -= changed;
            if (_changed != null) return;
            _target.Attached -= ContextChanged;
            _target.Detached -= ContextChanged;
            _target.ParentChanged -= ParentChanged;
            UnsubscribeDictionaries();
            if (Subscriptions.TryGetValue(_target, out var subscriptions))
            {
                subscriptions.Remove(this);
                if (subscriptions.Count == 0) Subscriptions.Remove(_target);
            }
        }

        private void ContextChanged(object sender, EventArgs args)
        {
            if (_changed == null) return;
            UnsubscribeDictionaries();
            SubscribeDictionaries();
            _changed?.Invoke();
        }

        private void ParentChanged(object sender, ControlParentChangedEventArgs args) => ContextChanged(sender, args);

        private void SubscribeDictionaries()
        {
            for (var control = _target; control != null; control = control.InheritanceParent)
                Watch(control.Resources);
            if (_target.Context != null) Watch(_target.Context.Resources);
            for (var control = _fallbackScope; control != null; control = control.InheritanceParent)
            {
                if (_dictionaries.Contains(control.Resources)) break;
                Watch(control.Resources);
            }
        }

        private void Watch(ResourceDictionary dictionary)
        {
            dictionary.Changed += _resourceChanged;
            _dictionaries.Add(dictionary);
        }

        private void UnsubscribeDictionaries()
        {
            foreach (var dictionary in _dictionaries) dictionary.Changed -= _resourceChanged;
            _dictionaries.Clear();
        }
    }
}
