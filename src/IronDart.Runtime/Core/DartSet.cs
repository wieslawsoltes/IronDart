// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections;

namespace IronDart.Runtime.Core;

/// <summary>
/// Dart Set implementation backed by .NET HashSet&lt;E&gt;.
/// Provides Dart-specific set semantics.
/// </summary>
public class DartSet<E> : ISet<E>, IReadOnlySet<E>
{
    private readonly HashSet<E> _inner;

    #region Constructors

    /// <summary>
    /// Creates an empty set.
    /// </summary>
    public DartSet()
    {
        _inner = new HashSet<E>();
    }

    /// <summary>
    /// Creates a set with the given initial capacity.
    /// </summary>
    public DartSet(int capacity)
    {
        _inner = new HashSet<E>(capacity);
    }

    /// <summary>
    /// Creates a set from elements.
    /// </summary>
    public DartSet(IEnumerable<E> elements)
    {
        _inner = new HashSet<E>(elements);
    }

    /// <summary>
    /// Creates a set from another set.
    /// </summary>
    public static DartSet<E> From(IEnumerable<E> elements)
    {
        return new DartSet<E>(elements);
    }

    /// <summary>
    /// Creates a set with the given elements.
    /// </summary>
    public static DartSet<E> Of(IEnumerable<E> elements)
    {
        return new DartSet<E>(elements);
    }

    /// <summary>
    /// Creates an identity set.
    /// </summary>
    public static DartSet<E> Identity()
    {
        return new DartSet<E>();
    }

    /// <summary>
    /// Creates an unmodifiable set.
    /// </summary>
    public static DartSet<E> Unmodifiable(IEnumerable<E> elements)
    {
        return new UnmodifiableDartSet<E>(elements);
    }

    #endregion

    #region Dart-specific Properties

    /// <summary>
    /// Gets the first element.
    /// </summary>
    public E First
    {
        get
        {
            using var enumerator = _inner.GetEnumerator();
            if (!enumerator.MoveNext())
                throw new InvalidOperationException("No element");
            return enumerator.Current;
        }
    }

    /// <summary>
    /// Gets the last element.
    /// </summary>
    public E Last
    {
        get
        {
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            E? last = default;
            foreach (var element in _inner)
                last = element;
            return last!;
        }
    }

    /// <summary>
    /// Gets the single element.
    /// </summary>
    public E Single
    {
        get
        {
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            if (_inner.Count > 1)
                throw new InvalidOperationException("Too many elements");
            return First;
        }
    }

    /// <summary>
    /// Whether the set is empty.
    /// </summary>
    public bool IsEmpty => _inner.Count == 0;

    /// <summary>
    /// Whether the set is not empty.
    /// </summary>
    public bool IsNotEmpty => _inner.Count > 0;

    /// <summary>
    /// The length of the set.
    /// </summary>
    public int Length => _inner.Count;

    /// <summary>
    /// An iterator over the elements.
    /// </summary>
    public IEnumerator<E> Iterator => _inner.GetEnumerator();

    #endregion

    #region Dart Set Methods

    /// <summary>
    /// Adds an element to the set.
    /// </summary>
    public bool Add(E element) => _inner.Add(element);

    /// <summary>
    /// Adds all elements from an iterable.
    /// </summary>
    public void AddAll(IEnumerable<E> elements) => _inner.UnionWith(elements);

    /// <summary>
    /// Casts the set to a different type.
    /// </summary>
    public DartSet<R> Cast<R>()
    {
        var result = new DartSet<R>();
        foreach (var element in _inner)
        {
            result.Add((R)(object)element!);
        }
        return result;
    }

    /// <summary>
    /// Clears all elements.
    /// </summary>
    public void Clear() => _inner.Clear();

    /// <summary>
    /// Checks if the element is in the set.
    /// </summary>
    public bool Contains(E element) => _inner.Contains(element);

    /// <summary>
    /// Checks if all elements from the iterable are in the set.
    /// </summary>
    public bool ContainsAll(IEnumerable<E> other) => _inner.IsSupersetOf(other);

    /// <summary>
    /// Returns the difference of this set and another.
    /// </summary>
    public DartSet<E> Difference(IEnumerable<E> other)
    {
        var result = new DartSet<E>(_inner);
        result._inner.ExceptWith(other);
        return result;
    }

    /// <summary>
    /// Returns the intersection of this set and another.
    /// </summary>
    public DartSet<E> Intersection(IEnumerable<E> other)
    {
        var result = new DartSet<E>(_inner);
        result._inner.IntersectWith(other);
        return result;
    }

    /// <summary>
    /// Looks up an element equal to the given object.
    /// </summary>
    public E? Lookup(E element)
    {
        foreach (var item in _inner)
        {
            if (EqualityComparer<E>.Default.Equals(item, element))
                return item;
        }
        return default;
    }

    /// <summary>
    /// Removes an element from the set.
    /// </summary>
    public bool Remove(E element) => _inner.Remove(element);

    /// <summary>
    /// Removes all elements from the iterable.
    /// </summary>
    public void RemoveAll(IEnumerable<E> elements) => _inner.ExceptWith(elements);

    /// <summary>
    /// Removes elements that satisfy the test.
    /// </summary>
    public void RemoveWhere(Func<E, bool> test) => _inner.RemoveWhere(e => test(e));

    /// <summary>
    /// Keeps only elements from the iterable.
    /// </summary>
    public void RetainAll(IEnumerable<E> elements) => _inner.IntersectWith(elements);

    /// <summary>
    /// Keeps only elements that satisfy the test.
    /// </summary>
    public void RetainWhere(Func<E, bool> test) => _inner.RemoveWhere(e => !test(e));

    /// <summary>
    /// Returns the union of this set and another.
    /// </summary>
    public DartSet<E> Union(IEnumerable<E> other)
    {
        var result = new DartSet<E>(_inner);
        result._inner.UnionWith(other);
        return result;
    }

    /// <summary>
    /// Returns the element at the given index.
    /// </summary>
    public E ElementAt(int index)
    {
        if (index < 0 || index >= _inner.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        
        var i = 0;
        foreach (var element in _inner)
        {
            if (i++ == index)
                return element;
        }
        throw new InvalidOperationException("Unexpected");
    }

    /// <summary>
    /// Joins elements with a separator.
    /// </summary>
    public string Join(string separator = "")
    {
        return string.Join(separator, _inner);
    }

    /// <summary>
    /// Converts to a list.
    /// </summary>
    public DartList<E> ToList(bool growable = true) => new(_inner);

    /// <summary>
    /// Returns the set as an unmodifiable set.
    /// </summary>
    public DartSet<E> AsUnmodifiable() => new UnmodifiableDartSet<E>(_inner);

    #endregion

    #region Iterable Methods

    /// <summary>
    /// Checks if any element satisfies the test.
    /// </summary>
    public bool Any(Func<E, bool> test) => _inner.Any(test);

    /// <summary>
    /// Checks if all elements satisfy the test.
    /// </summary>
    public bool Every(Func<E, bool> test) => _inner.All(test);

    /// <summary>
    /// Expands each element to multiple elements.
    /// </summary>
    public IEnumerable<T> Expand<T>(Func<E, IEnumerable<T>> toElements)
    {
        return _inner.SelectMany(toElements);
    }

    /// <summary>
    /// Returns the first element satisfying the test.
    /// </summary>
    public E FirstWhere(Func<E, bool> test, Func<E>? orElse = null)
    {
        foreach (var element in _inner)
        {
            if (test(element))
                return element;
        }
        if (orElse != null)
            return orElse();
        throw new InvalidOperationException("No element");
    }

    /// <summary>
    /// Folds the set with a function.
    /// </summary>
    public T Fold<T>(T initialValue, Func<T, E, T> combine)
    {
        return _inner.Aggregate(initialValue, combine);
    }

    /// <summary>
    /// Applies a function to each element.
    /// </summary>
    public void ForEach(Action<E> action)
    {
        foreach (var element in _inner)
            action(element);
    }

    /// <summary>
    /// Returns the last element satisfying the test.
    /// </summary>
    public E LastWhere(Func<E, bool> test, Func<E>? orElse = null)
    {
        E? result = default;
        var found = false;
        foreach (var element in _inner)
        {
            if (test(element))
            {
                result = element;
                found = true;
            }
        }
        if (found)
            return result!;
        if (orElse != null)
            return orElse();
        throw new InvalidOperationException("No element");
    }

    /// <summary>
    /// Maps elements to a new type.
    /// </summary>
    public IEnumerable<T> Map<T>(Func<E, T> convert) => _inner.Select(convert);

    /// <summary>
    /// Reduces the set with a function.
    /// </summary>
    public E Reduce(Func<E, E, E> combine)
    {
        if (_inner.Count == 0)
            throw new InvalidOperationException("No element");
        return _inner.Aggregate(combine);
    }

    /// <summary>
    /// Returns the single element satisfying the test.
    /// </summary>
    public E SingleWhere(Func<E, bool> test, Func<E>? orElse = null)
    {
        E? result = default;
        var found = false;
        foreach (var element in _inner)
        {
            if (test(element))
            {
                if (found)
                    throw new InvalidOperationException("Too many elements");
                result = element;
                found = true;
            }
        }
        if (found)
            return result!;
        if (orElse != null)
            return orElse();
        throw new InvalidOperationException("No element");
    }

    /// <summary>
    /// Skips the first n elements.
    /// </summary>
    public IEnumerable<E> Skip(int count) => _inner.Skip(count);

    /// <summary>
    /// Skips elements while the test is true.
    /// </summary>
    public IEnumerable<E> SkipWhile(Func<E, bool> test) => _inner.SkipWhile(test);

    /// <summary>
    /// Takes the first n elements.
    /// </summary>
    public IEnumerable<E> Take(int count) => _inner.Take(count);

    /// <summary>
    /// Takes elements while the test is true.
    /// </summary>
    public IEnumerable<E> TakeWhile(Func<E, bool> test) => _inner.TakeWhile(test);

    /// <summary>
    /// Filters elements that satisfy the test.
    /// </summary>
    public IEnumerable<E> Where(Func<E, bool> test) => _inner.Where(test);

    /// <summary>
    /// Filters and casts elements.
    /// </summary>
    public IEnumerable<T> WhereType<T>() => _inner.OfType<T>();

    #endregion

    #region ISet<E> Implementation

    void ICollection<E>.Add(E item) => Add(item);
    public int Count => _inner.Count;
    public bool IsReadOnly => false;

    public void ExceptWith(IEnumerable<E> other) => _inner.ExceptWith(other);
    public void IntersectWith(IEnumerable<E> other) => _inner.IntersectWith(other);
    public bool IsProperSubsetOf(IEnumerable<E> other) => _inner.IsProperSubsetOf(other);
    public bool IsProperSupersetOf(IEnumerable<E> other) => _inner.IsProperSupersetOf(other);
    public bool IsSubsetOf(IEnumerable<E> other) => _inner.IsSubsetOf(other);
    public bool IsSupersetOf(IEnumerable<E> other) => _inner.IsSupersetOf(other);
    public bool Overlaps(IEnumerable<E> other) => _inner.Overlaps(other);
    public bool SetEquals(IEnumerable<E> other) => _inner.SetEquals(other);
    public void SymmetricExceptWith(IEnumerable<E> other) => _inner.SymmetricExceptWith(other);
    public void UnionWith(IEnumerable<E> other) => _inner.UnionWith(other);

    public void CopyTo(E[] array, int arrayIndex) => _inner.CopyTo(array, arrayIndex);
    public IEnumerator<E> GetEnumerator() => _inner.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    #endregion

    public override string ToString()
    {
        return $"{{{string.Join(", ", _inner)}}}";
    }
}

/// <summary>
/// Unmodifiable wrapper for DartSet.
/// </summary>
internal class UnmodifiableDartSet<E> : DartSet<E>
{
    internal UnmodifiableDartSet(IEnumerable<E> elements) : base(elements) { }

    private static void ThrowUnmodifiable() =>
        throw new InvalidOperationException("Cannot modify an unmodifiable set");

    public new bool Add(E element) { ThrowUnmodifiable(); return false; }
    public new void AddAll(IEnumerable<E> elements) => ThrowUnmodifiable();
    public new void Clear() => ThrowUnmodifiable();
    public new bool Remove(E element) { ThrowUnmodifiable(); return false; }
    public new void RemoveAll(IEnumerable<E> elements) => ThrowUnmodifiable();
    public new void RemoveWhere(Func<E, bool> test) => ThrowUnmodifiable();
    public new void RetainAll(IEnumerable<E> elements) => ThrowUnmodifiable();
    public new void RetainWhere(Func<E, bool> test) => ThrowUnmodifiable();
}
