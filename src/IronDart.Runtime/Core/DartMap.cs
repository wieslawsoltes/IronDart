// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections;

namespace IronDart.Runtime.Core;

/// <summary>
/// Dart Map implementation backed by .NET Dictionary&lt;K, V&gt;.
/// Provides Dart-specific map semantics.
/// </summary>
public class DartMap<K, V> : IDictionary<K, V>, IReadOnlyDictionary<K, V> where K : notnull
{
    private readonly Dictionary<K, V> _inner;

    #region Constructors

    /// <summary>
    /// Creates an empty map.
    /// </summary>
    public DartMap()
    {
        _inner = new Dictionary<K, V>();
    }

    /// <summary>
    /// Creates a map with the given initial capacity.
    /// </summary>
    public DartMap(int capacity)
    {
        _inner = new Dictionary<K, V>(capacity);
    }

    /// <summary>
    /// Creates a map from key-value pairs.
    /// </summary>
    public DartMap(IEnumerable<KeyValuePair<K, V>> pairs)
    {
        _inner = new Dictionary<K, V>(pairs);
    }

    /// <summary>
    /// Creates a map from another map.
    /// </summary>
    public static DartMap<K, V> From(IDictionary<K, V> other)
    {
        return new DartMap<K, V>(other);
    }

    /// <summary>
    /// Creates a map from an iterable using key/value functions.
    /// </summary>
    public static DartMap<K, V> FromIterable<E>(
        IEnumerable<E> iterable,
        Func<E, K> key,
        Func<E, V> value)
    {
        var map = new DartMap<K, V>();
        foreach (var element in iterable)
        {
            map[key(element)] = value(element);
        }
        return map;
    }

    /// <summary>
    /// Creates a map from iterables of keys and values.
    /// </summary>
    public static DartMap<K, V> FromIterables(IEnumerable<K> keys, IEnumerable<V> values)
    {
        var map = new DartMap<K, V>();
        using var keyEnum = keys.GetEnumerator();
        using var valueEnum = values.GetEnumerator();
        while (keyEnum.MoveNext() && valueEnum.MoveNext())
        {
            map[keyEnum.Current] = valueEnum.Current;
        }
        return map;
    }

    /// <summary>
    /// Creates a map from entries.
    /// </summary>
    public static DartMap<K, V> FromEntries(IEnumerable<MapEntry<K, V>> entries)
    {
        var map = new DartMap<K, V>();
        foreach (var entry in entries)
        {
            map[entry.Key] = entry.Value;
        }
        return map;
    }

    /// <summary>
    /// Creates an identity map.
    /// </summary>
    public static DartMap<K, V> Identity()
    {
        // .NET Dictionary uses EqualityComparer<K>.Default
        // For identity semantics, we'd need ReferenceEqualityComparer
        return new DartMap<K, V>();
    }

    /// <summary>
    /// Creates an unmodifiable map.
    /// </summary>
    public static DartMap<K, V> Unmodifiable(IDictionary<K, V> other)
    {
        return new UnmodifiableDartMap<K, V>(other);
    }

    #endregion

    #region Dart-specific Properties

    /// <summary>
    /// Whether the map is empty.
    /// </summary>
    public bool IsEmpty => _inner.Count == 0;

    /// <summary>
    /// Whether the map is not empty.
    /// </summary>
    public bool IsNotEmpty => _inner.Count > 0;

    /// <summary>
    /// The number of key-value pairs.
    /// </summary>
    public int Length => _inner.Count;

    /// <summary>
    /// An iterable of the keys.
    /// </summary>
    public IEnumerable<K> Keys => _inner.Keys;

    /// <summary>
    /// An iterable of the values.
    /// </summary>
    public IEnumerable<V> Values => _inner.Values;

    /// <summary>
    /// An iterable of the entries.
    /// </summary>
    public IEnumerable<MapEntry<K, V>> Entries
    {
        get
        {
            foreach (var pair in _inner)
            {
                yield return new MapEntry<K, V>(pair.Key, pair.Value);
            }
        }
    }

    #endregion

    #region Dart Map Methods

    /// <summary>
    /// Gets the value for the key, or null if not present.
    /// </summary>
    public V? this[K key]
    {
        get => _inner.TryGetValue(key, out var value) ? value : default;
        set => _inner[key] = value!;
    }

    /// <summary>
    /// Adds all key-value pairs from another map.
    /// </summary>
    public void AddAll(IDictionary<K, V> other)
    {
        foreach (var pair in other)
        {
            _inner[pair.Key] = pair.Value;
        }
    }

    /// <summary>
    /// Adds all entries.
    /// </summary>
    public void AddEntries(IEnumerable<MapEntry<K, V>> entries)
    {
        foreach (var entry in entries)
        {
            _inner[entry.Key] = entry.Value;
        }
    }

    /// <summary>
    /// Casts the map to a different type.
    /// </summary>
    public DartMap<RK, RV> Cast<RK, RV>() where RK : notnull
    {
        var result = new DartMap<RK, RV>();
        foreach (var pair in _inner)
        {
            result[(RK)(object)pair.Key!] = (RV)(object)pair.Value!;
        }
        return result;
    }

    /// <summary>
    /// Clears all entries.
    /// </summary>
    public void Clear() => _inner.Clear();

    /// <summary>
    /// Checks if the key is present.
    /// </summary>
    public bool ContainsKey(K key) => _inner.ContainsKey(key);

    /// <summary>
    /// Checks if the value is present.
    /// </summary>
    public bool ContainsValue(V value) => _inner.ContainsValue(value);

    /// <summary>
    /// Applies a function to each key-value pair.
    /// </summary>
    public void ForEach(Action<K, V> action)
    {
        foreach (var pair in _inner)
        {
            action(pair.Key, pair.Value);
        }
    }

    /// <summary>
    /// Creates a new map with transformed entries.
    /// </summary>
    public DartMap<K2, V2> Map<K2, V2>(Func<K, V, MapEntry<K2, V2>> convert) where K2 : notnull
    {
        var result = new DartMap<K2, V2>();
        foreach (var pair in _inner)
        {
            var entry = convert(pair.Key, pair.Value);
            result[entry.Key] = entry.Value;
        }
        return result;
    }

    /// <summary>
    /// Gets the value if present, or computes and adds it.
    /// </summary>
    public V PutIfAbsent(K key, Func<V> ifAbsent)
    {
        if (_inner.TryGetValue(key, out var value))
            return value;
        
        value = ifAbsent();
        _inner[key] = value;
        return value;
    }

    /// <summary>
    /// Removes a key-value pair.
    /// </summary>
    public V? Remove(K key)
    {
        if (_inner.Remove(key, out var value))
            return value;
        return default;
    }

    /// <summary>
    /// Removes entries that satisfy the test.
    /// </summary>
    public void RemoveWhere(Func<K, V, bool> test)
    {
        var keysToRemove = new List<K>();
        foreach (var pair in _inner)
        {
            if (test(pair.Key, pair.Value))
                keysToRemove.Add(pair.Key);
        }
        foreach (var key in keysToRemove)
        {
            _inner.Remove(key);
        }
    }

    /// <summary>
    /// Updates the value for a key.
    /// </summary>
    public V Update(K key, Func<V, V> update, Func<V>? ifAbsent = null)
    {
        if (_inner.TryGetValue(key, out var value))
        {
            value = update(value);
            _inner[key] = value;
            return value;
        }
        
        if (ifAbsent == null)
            throw new KeyNotFoundException($"Key not found: {key}");
        
        value = ifAbsent();
        _inner[key] = value;
        return value;
    }

    /// <summary>
    /// Updates all values.
    /// </summary>
    public void UpdateAll(Func<K, V, V> update)
    {
        var keys = _inner.Keys.ToList();
        foreach (var key in keys)
        {
            _inner[key] = update(key, _inner[key]);
        }
    }

    #endregion

    #region IDictionary<K, V> Implementation

    V IDictionary<K, V>.this[K key]
    {
        get => _inner[key];
        set => _inner[key] = value;
    }

    V IReadOnlyDictionary<K, V>.this[K key] => _inner[key];

    ICollection<K> IDictionary<K, V>.Keys => _inner.Keys;
    ICollection<V> IDictionary<K, V>.Values => _inner.Values;
    IEnumerable<K> IReadOnlyDictionary<K, V>.Keys => _inner.Keys;
    IEnumerable<V> IReadOnlyDictionary<K, V>.Values => _inner.Values;

    public int Count => _inner.Count;
    public bool IsReadOnly => false;

    public void Add(K key, V value) => _inner.Add(key, value);
    public void Add(KeyValuePair<K, V> item) => _inner.Add(item.Key, item.Value);
    public bool Contains(KeyValuePair<K, V> item) => _inner.Contains(item);
    public void CopyTo(KeyValuePair<K, V>[] array, int arrayIndex) => ((ICollection<KeyValuePair<K, V>>)_inner).CopyTo(array, arrayIndex);
    bool IDictionary<K, V>.Remove(K key) => _inner.Remove(key);
    public bool Remove(KeyValuePair<K, V> item) => _inner.Remove(item.Key);
    public bool TryGetValue(K key, out V value) => _inner.TryGetValue(key, out value!);
    public IEnumerator<KeyValuePair<K, V>> GetEnumerator() => _inner.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    #endregion

    public override string ToString()
    {
        var entries = string.Join(", ", _inner.Select(p => $"{p.Key}: {p.Value}"));
        return $"{{{entries}}}";
    }
}

/// <summary>
/// Represents a key-value pair entry in a Map.
/// </summary>
public readonly struct MapEntry<K, V>
{
    public K Key { get; }
    public V Value { get; }

    public MapEntry(K key, V value)
    {
        Key = key;
        Value = value;
    }

    public override string ToString() => $"MapEntry({Key}: {Value})";

    public void Deconstruct(out K key, out V value)
    {
        key = Key;
        value = Value;
    }
}

/// <summary>
/// Unmodifiable wrapper for DartMap.
/// </summary>
internal class UnmodifiableDartMap<K, V> : DartMap<K, V> where K : notnull
{
    internal UnmodifiableDartMap(IDictionary<K, V> other) : base(other) { }

    private static void ThrowUnmodifiable() =>
        throw new InvalidOperationException("Cannot modify an unmodifiable map");

    public new V? this[K key]
    {
        get => base[key];
        set => ThrowUnmodifiable();
    }

    public new void AddAll(IDictionary<K, V> other) => ThrowUnmodifiable();
    public new void AddEntries(IEnumerable<MapEntry<K, V>> entries) => ThrowUnmodifiable();
    public new void Clear() => ThrowUnmodifiable();
    public new V? Remove(K key) { ThrowUnmodifiable(); return default; }
    public new void RemoveWhere(Func<K, V, bool> test) => ThrowUnmodifiable();
    public new V Update(K key, Func<V, V> update, Func<V>? ifAbsent = null) { ThrowUnmodifiable(); return default!; }
    public new void UpdateAll(Func<K, V, V> update) => ThrowUnmodifiable();
}
