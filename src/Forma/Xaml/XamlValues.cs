// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Forma.Xaml
{
    public enum XamlValueLayer
    {
        Style = 1,
        Local = 2,
        Animation = 3,
    }

    public sealed class XamlProperty<T>
    {
        public XamlProperty(string name, Func<object, T> getValue, Action<object, T> setValue)
            : this(name, getValue, setValue, null) { }

        /// <summary>Creates a property with an explicit identity object used to compare properties.</summary>
        public XamlProperty(string name, Func<object, T> getValue, Action<object, T> setValue, object identity)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A property name is required.", nameof(name)) : name;
            GetValue = getValue ?? throw new ArgumentNullException(nameof(getValue));
            SetValue = setValue ?? throw new ArgumentNullException(nameof(setValue));
            Identity = identity ?? this;
        }

        public string Name { get; }
        internal object Identity { get; }
        internal Func<object, T> GetValue { get; }
        internal Action<object, T> SetValue { get; }
    }

    public sealed class XamlValueContribution<T> : IDisposable
    {
        private XamlValueEntry<T> _entry;
        internal XamlValueContribution(XamlValueEntry<T> entry, long sequence, XamlValueLayer layer, long priority, T value)
        {
            _entry = entry;
            Sequence = sequence;
            Layer = layer;
            Priority = priority;
            _value = value;
        }

        private T _value;
        internal long Sequence { get; }
        public XamlValueLayer Layer { get; }
        public bool IsAttached => _entry != null;
        internal long Priority { get; }
        internal T CurrentValue => _value;

        public T Value
        {
            get => _value;
            set
            {
                if (_entry == null) throw new ObjectDisposedException(nameof(XamlValueContribution<T>));
                var before = _value;
                _value = value;
                try { _entry.Apply(); }
                catch (Exception failure)
                {
                    _value = before;
                    try { _entry.Apply(); }
                    catch (Exception rollback) { throw new AggregateException("Value contribution rollback failed.", failure, rollback); }
                    throw;
                }
            }
        }

        public void Dispose()
        {
            var entry = _entry;
            if (entry == null) return;
            _entry = null;
            entry.Remove(this);
        }
    }

    public static class XamlValues
    {
        private static readonly ConditionalWeakTable<object, Dictionary<object, IXamlValueEntry>> Values = new();

        public static XamlValueHandle<T> Inspect<T>(object target, string propertyName)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            var entries = target is Control control
                ? control.XamlValueEntries
                : Values.TryGetValue(target, out var stored) ? stored : null;
            if (entries == null) return null;
            XamlValueHandle<T> result = null;
            foreach (var entry in entries.Values)
            {
                if (entry.Name != propertyName) continue;
                if (result != null || entry is not XamlValueEntry<T> typed)
                    throw new InvalidOperationException($"Property '{propertyName}' has ambiguous descriptor identity or an incompatible value type.");
                result = new XamlValueHandle<T>(typed.Property, typed.Contributions);
            }
            return result;
        }

        public static XamlValueContribution<T> Set<T>(
            object target,
            XamlProperty<T> property,
            XamlValueLayer layer,
            T value,
            long priority = 0)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (property == null) throw new ArgumentNullException(nameof(property));
            if (!Enum.IsDefined(layer)) throw new ArgumentOutOfRangeException(nameof(layer));
            return GetEntry(target, property).Add(layer, priority, value);
        }

        public static T GetEffectiveValue<T>(object target, XamlProperty<T> property)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (property == null) throw new ArgumentNullException(nameof(property));
            return GetEntry(target, property).EffectiveValue;
        }

        public static void RefreshBaseValue<T>(object target, XamlProperty<T> property)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (property == null) throw new ArgumentNullException(nameof(property));
            GetEntry(target, property).RefreshBaseValue();
        }

        private static XamlValueEntry<T> GetEntry<T>(object target, XamlProperty<T> property)
        {
            var entries = target is Control control
                ? control.XamlValueEntries ??= new Dictionary<object, IXamlValueEntry>()
                : Values.GetOrCreateValue(target);
            if (entries.TryGetValue(property.Identity, out var existing)) return (XamlValueEntry<T>)existing;
            var created = new XamlValueEntry<T>(target, property);
            entries.Add(property.Identity, created);
            return created;
        }
    }

    public sealed record XamlValueHandle<T>(XamlProperty<T> Property, IReadOnlyList<XamlValueContribution<T>> Contributions);

    internal interface IXamlValueEntry
    {
        string Name { get; }
    }

    internal sealed class XamlValueEntry<T> : IXamlValueEntry
    {
        private readonly object _target;
        private readonly XamlProperty<T> _property;
        private XamlValueContribution<T> _singleContribution;
        private List<XamlValueContribution<T>> _contributions;
        private T _baseValue;
        private long _nextSequence;

        public XamlValueEntry(object target, XamlProperty<T> property)
        {
            _target = target;
            _property = property;
            _baseValue = property.GetValue(target);
            EffectiveValue = _baseValue;
        }

        public T EffectiveValue { get; private set; }
        public string Name => _property.Name;
        public XamlProperty<T> Property => _property;
        public IReadOnlyList<XamlValueContribution<T>> Contributions => EnsureContributions().AsReadOnly();

        public XamlValueContribution<T> Add(XamlValueLayer layer, long priority, T value)
        {
            var contribution = new XamlValueContribution<T>(this, ++_nextSequence, layer, priority, value);
            if (_contributions == null && _singleContribution == null)
                _singleContribution = contribution;
            else
                EnsureContributions().Add(contribution);
            try { Apply(); }
            catch (Exception failure)
            {
                // A failed notifying setter must not leave an unowned contribution behind.
                RemoveContribution(contribution);
                try { Apply(); }
                catch (Exception rollback) { throw new AggregateException("Value contribution rollback failed.", failure, rollback); }
                throw;
            }
            return contribution;
        }

        public void Remove(XamlValueContribution<T> contribution)
        {
            RemoveContribution(contribution);
            Apply();
        }

        private void RemoveContribution(XamlValueContribution<T> contribution)
        {
            if (_contributions != null)
                _contributions.Remove(contribution);
            else if (ReferenceEquals(_singleContribution, contribution))
                _singleContribution = null;
        }

        private List<XamlValueContribution<T>> EnsureContributions()
        {
            if (_contributions != null) return _contributions;

            // Retain the list once promoted so an inspection handle continues to see edits.
            _contributions = new List<XamlValueContribution<T>>();
            if (_singleContribution != null)
            {
                _contributions.Add(_singleContribution);
                _singleContribution = null;
            }
            return _contributions;
        }

        public void RefreshBaseValue()
        {
            _baseValue = _property.GetValue(_target);
            Apply();
        }

        public void Apply()
        {
            var winner = _singleContribution;
            if (_contributions != null)
            {
                foreach (var contribution in _contributions)
                {
                    if (winner == null || contribution.Layer > winner.Layer ||
                        contribution.Layer == winner.Layer && contribution.Priority > winner.Priority ||
                        contribution.Layer == winner.Layer && contribution.Priority == winner.Priority && contribution.Sequence > winner.Sequence)
                        winner = contribution;
                }
            }

            EffectiveValue = winner == null ? _baseValue : winner.CurrentValue;
            _property.SetValue(_target, EffectiveValue);
        }
    }
}
