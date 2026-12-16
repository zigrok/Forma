// Copyright (c) 2026 Igor Hipólito Vieira
// SPDX-License-Identifier: MIT

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace Forma
{
    public sealed class DataContextChangedEventArgs : EventArgs
    {
        public DataContextChangedEventArgs(object previousValue, object currentValue)
        {
            PreviousValue = previousValue;
            CurrentValue = currentValue;
        }

        public object PreviousValue { get; }
        public object CurrentValue { get; }
    }

    public sealed class ControlClassList : ICollection<string>
    {
        private readonly HashSet<string> _classes = new HashSet<string>(StringComparer.Ordinal);

        public event EventHandler Changed;
        public int Count => _classes.Count;
        public bool IsReadOnly => false;

        /// <summary>
        /// Adds a class name, or several when <paramref name="item"/> is a whitespace-separated list, which is how the
        /// <c>Classes</c> XAML attribute is written. Returns whether any new class was added.
        /// </summary>
        public bool Add(string item)
        {
            if (!string.IsNullOrWhiteSpace(item) && item.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0)
            {
                var added = false;
                foreach (var name in item.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                    added |= _classes.Add(name);
                if (added) Changed?.Invoke(this, EventArgs.Empty);
                return added;
            }

            Validate(item);
            if (!_classes.Add(item)) return false;
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        void ICollection<string>.Add(string item) => Add(item);

        public bool Remove(string item)
        {
            if (!_classes.Remove(item)) return false;
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void Clear()
        {
            if (_classes.Count == 0) return;
            _classes.Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public bool Contains(string item) => _classes.Contains(item);
        public void CopyTo(string[] array, int arrayIndex) => _classes.CopyTo(array, arrayIndex);
        public IEnumerator<string> GetEnumerator() => _classes.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Set(string classes)
        {
            var replacement = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(classes))
                foreach (var item in classes.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                {
                    Validate(item);
                    replacement.Add(item);
                }
            if (_classes.SetEquals(replacement)) return;
            _classes.Clear();
            _classes.UnionWith(replacement);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private static void Validate(string item)
        {
            if (string.IsNullOrWhiteSpace(item) || item.IndexOfAny(new[] { ' ', '\t', '\r', '\n' }) >= 0)
                throw new ArgumentException("A class name must be a non-empty token.", nameof(item));
        }
    }

    public sealed class ResourceDictionary : IDictionary<string, object>
    {
        private sealed class MergeCollection : Collection<ResourceDictionary>
        {
            private readonly ResourceDictionary _owner;

            public MergeCollection(ResourceDictionary owner) => _owner = owner;

            protected override void InsertItem(int index, ResourceDictionary item)
            {
                if (item == null) throw new ArgumentNullException(nameof(item));
                base.InsertItem(index, item);
                item.Changed += _owner.MergedDictionaryChanged;
                _owner.OnChanged();
            }

            protected override void SetItem(int index, ResourceDictionary item)
            {
                if (item == null) throw new ArgumentNullException(nameof(item));
                this[index].Changed -= _owner.MergedDictionaryChanged;
                base.SetItem(index, item);
                item.Changed += _owner.MergedDictionaryChanged;
                _owner.OnChanged();
            }

            protected override void RemoveItem(int index)
            {
                this[index].Changed -= _owner.MergedDictionaryChanged;
                base.RemoveItem(index);
                _owner.OnChanged();
            }

            protected override void ClearItems()
            {
                foreach (var dictionary in this) dictionary.Changed -= _owner.MergedDictionaryChanged;
                base.ClearItems();
                _owner.OnChanged();
            }
        }

        private readonly Dictionary<string, object> _values = new Dictionary<string, object>(StringComparer.Ordinal);

        public ResourceDictionary() => MergedDictionaries = new MergeCollection(this);

        public event EventHandler Changed;
        public Collection<ResourceDictionary> MergedDictionaries { get; }
        public ICollection<string> Keys => _values.Keys;
        public ICollection<object> Values => _values.Values;
        public int Count => _values.Count;
        public bool IsReadOnly => false;

        public object this[string key]
        {
            get
            {
                if (TryFind(key, out var value)) return value;
                throw new KeyNotFoundException($"Resource '{key}' was not found.");
            }
            set
            {
                ValidateKey(key);
                _values[key] = value;
                OnChanged();
            }
        }

        public void Add(string key, object value)
        {
            ValidateKey(key);
            _values.Add(key, value);
            OnChanged();
        }

        public void Add(ResourceDictionary dictionary)
        {
            if (dictionary == null) throw new ArgumentNullException(nameof(dictionary));
            foreach (var item in dictionary._values) Add(item.Key, item.Value);
            foreach (var merged in dictionary.MergedDictionaries) MergedDictionaries.Add(merged);
        }

        public bool TryFind(string key, out object value)
        {
            if (_values.TryGetValue(key, out value)) return true;
            for (var index = MergedDictionaries.Count - 1; index >= 0; index--)
                if (MergedDictionaries[index].TryFind(key, out value)) return true;
            value = null;
            return false;
        }

        public bool ContainsKey(string key) => _values.ContainsKey(key);
        public bool Remove(string key)
        {
            if (!_values.Remove(key)) return false;
            OnChanged();
            return true;
        }
        public bool TryGetValue(string key, out object value) => _values.TryGetValue(key, out value);
        public void Add(KeyValuePair<string, object> item) => Add(item.Key, item.Value);
        public void Clear()
        {
            if (_values.Count == 0) return;
            _values.Clear();
            OnChanged();
        }
        public bool Contains(KeyValuePair<string, object> item) => ((ICollection<KeyValuePair<string, object>>)_values).Contains(item);
        public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) => ((ICollection<KeyValuePair<string, object>>)_values).CopyTo(array, arrayIndex);
        public bool Remove(KeyValuePair<string, object> item)
        {
            if (!((ICollection<KeyValuePair<string, object>>)_values).Remove(item)) return false;
            OnChanged();
            return true;
        }
        public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private void MergedDictionaryChanged(object sender, EventArgs args) => OnChanged();
        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("A resource key cannot be null or empty.", nameof(key));
        }
    }

    public sealed class NameScope
    {
        private static readonly ConditionalWeakTable<object, NameScope> Scopes = new ConditionalWeakTable<object, NameScope>();
        private readonly Dictionary<string, object> _names = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly HashSet<Control> _declaredTree = new HashSet<Control>();

        public static void SetNameScope(object owner, NameScope scope)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            Scopes.Remove(owner);
            if (scope != null) Scopes.Add(owner, scope);
        }

        public static NameScope GetNameScope(object owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            return Scopes.TryGetValue(owner, out var scope) ? scope : null;
        }

        public void Register(string name, object value)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name cannot be null or empty.", nameof(name));
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (_names.ContainsKey(name)) throw new InvalidOperationException($"Name '{name}' is already registered in this namescope.");
            _names.Add(name, value);
        }

        public bool Unregister(string name) => _names.Remove(name);
        public object Find(string name) => _names.TryGetValue(name, out var value) ? value : null;
        public T Find<T>(string name) where T : class => Find(name) as T;

        public static NameScope CreateForTree(Control root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var scope = new NameScope();
            RegisterTree(scope, root, root);
            SetNameScope(root, scope);
            return scope;
        }

        private static void RegisterTree(NameScope scope, Control root, Control control)
        {
            scope._declaredTree.Add(control);
            if (!string.IsNullOrWhiteSpace(control.Name)) scope.Register(control.Name, control);
            var privateScope = ReferenceEquals(root, control) ? null : GetNameScope(control);
            foreach (var child in control.Children)
                if (privateScope == null || !privateScope._declaredTree.Contains(child))
                    RegisterTree(scope, root, child);
        }

        public static Control FindControlByOrdinal(Control root, int ordinal)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            if (ordinal < 0) throw new ArgumentOutOfRangeException(nameof(ordinal));
            var current = 0;
            return FindControlByOrdinal(root, root, ordinal, ref current)
                ?? throw new InvalidOperationException($"Control ordinal {ordinal} is outside the populated XAML tree.");
        }

            public static Control FindControlByName(Control root, string name)
            {
                if (root == null) throw new ArgumentNullException(nameof(root));
                if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A name is required.", nameof(name));
                var scope = GetNameScope(root) ?? throw new InvalidOperationException("The populated XAML tree has no namescope.");
                return scope.Find(name) as Control ?? throw new InvalidOperationException($"Control '{name}' was not found in the populated XAML namescope.");
            }

        private static Control FindControlByOrdinal(Control root, Control control, int ordinal, ref int current)
        {
            if (control.IsXamlInfrastructure) return null;
            if (current++ == ordinal) return control;
            var privateScope = ReferenceEquals(root, control) ? null : GetNameScope(control);
            foreach (var child in control.Children)
            {
                if (privateScope != null && privateScope._declaredTree.Contains(child)) continue;
                var found = FindControlByOrdinal(root, child, ordinal, ref current);
                if (found != null) return found;
            }
            return null;
        }
    }
}
