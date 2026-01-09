// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections;

namespace IronDart.Runtime.Core;

/// <summary>
/// Dart List implementation backed by .NET List&lt;T&gt;.
/// Provides Dart-specific list semantics.
/// </summary>
public class DartList<E> : IList<E>, IReadOnlyList<E>
{
    private readonly List<E> _inner;

    #region Constructors

    /// <summary>
    /// Creates an empty growable list.
    /// </summary>
    public DartList()
    {
        _inner = new List<E>();
    }

    /// <summary>
    /// Creates a list with the given initial capacity.
    /// </summary>
    public DartList(int initialCapacity)
    {
        _inner = new List<E>(initialCapacity);
    }

    /// <summary>
    /// Creates a list from an iterable.
    /// </summary>
    public DartList(IEnumerable<E> elements)
    {
        _inner = new List<E>(elements);
    }

    /// <summary>
    /// Creates a list with the given length, filled with the fill value.
    /// </summary>
    public static DartList<E> Filled(int length, E fill, bool growable = false)
    {
        var list = new DartList<E>(length);
        for (var i = 0; i < length; i++)
            list._inner.Add(fill);
        return list;
    }

    /// <summary>
    /// Creates a list from a generator function.
    /// </summary>
    public static DartList<E> Generate(int length, Func<int, E> generator, bool growable = true)
    {
        var list = new DartList<E>(length);
        for (var i = 0; i < length; i++)
            list._inner.Add(generator(i));
        return list;
    }

    /// <summary>
    /// Creates an unmodifiable list from elements.
    /// </summary>
    public static DartList<E> Unmodifiable(IEnumerable<E> elements)
    {
        return new UnmodifiableDartList<E>(elements);
    }

    /// <summary>
    /// Creates an empty list.
    /// </summary>
    public static DartList<E> Empty(bool growable = false)
    {
        return growable ? new DartList<E>() : new UnmodifiableDartList<E>(Array.Empty<E>());
    }

    /// <summary>
    /// Creates a list of the given type from elements.
    /// </summary>
    public static DartList<E> Of(IEnumerable<E> elements, bool growable = true)
    {
        return new DartList<E>(elements);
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
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            return _inner[0];
        }
        set
        {
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            _inner[0] = value;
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
            return _inner[^1];
        }
        set
        {
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            _inner[^1] = value;
        }
    }

    /// <summary>
    /// Gets the single element (throws if not exactly one).
    /// </summary>
    public E Single
    {
        get
        {
            if (_inner.Count == 0)
                throw new InvalidOperationException("No element");
            if (_inner.Count > 1)
                throw new InvalidOperationException("Too many elements");
            return _inner[0];
        }
    }

    /// <summary>
    /// Whether the list is empty.
    /// </summary>
    public bool IsEmpty => _inner.Count == 0;

    /// <summary>
    /// Whether the list is not empty.
    /// </summary>
    public bool IsNotEmpty => _inner.Count > 0;

    /// <summary>
    /// The length of the list.
    /// </summary>
    public int Length
    {
        get => _inner.Count;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            
            if (value < _inner.Count)
            {
                _inner.RemoveRange(value, _inner.Count - value);
            }
            else if (value > _inner.Count)
            {
                var defaultValue = default(E);
                while (_inner.Count < value)
                    _inner.Add(defaultValue!);
            }
        }
    }

    /// <summary>
    /// Gets a reversed iterable view of the list.
    /// </summary>
    public IEnumerable<E> Reversed => _inner.AsEnumerable().Reverse();

    #endregion

    #region Dart List Methods

    /// <summary>
    /// Adds an element to the end of the list.
    /// </summary>
    public void Add(E element) => _inner.Add(element);

    /// <summary>
    /// Adds all elements from an iterable.
    /// </summary>
    public void AddAll(IEnumerable<E> iterable) => _inner.AddRange(iterable);

    /// <summary>
    /// Returns the element at the given index.
    /// </summary>
    public E ElementAt(int index) => _inner[index];

    /// <summary>
    /// Fills a range with the given value.
    /// </summary>
    public void FillRange(int start, int end, E? fillValue = default)
    {
        RangeError.CheckValidRange(start, end, _inner.Count);
        for (var i = start; i < end; i++)
            _inner[i] = fillValue!;
    }

    /// <summary>
    /// Gets a range as a new list.
    /// </summary>
    public DartList<E> GetRange(int start, int end)
    {
        RangeError.CheckValidRange(start, end, _inner.Count);
        return new DartList<E>(_inner.GetRange(start, end - start));
    }

    /// <summary>
    /// Returns the first index of the element.
    /// </summary>
    public int IndexOf(E element, int start = 0)
    {
        return _inner.IndexOf(element, start);
    }

    /// <summary>
    /// Returns the first index where the test returns true.
    /// </summary>
    public int IndexWhere(Func<E, bool> test, int start = 0)
    {
        for (var i = start; i < _inner.Count; i++)
        {
            if (test(_inner[i]))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Inserts an element at the given index.
    /// </summary>
    public void Insert(int index, E element) => _inner.Insert(index, element);

    /// <summary>
    /// Inserts all elements at the given index.
    /// </summary>
    public void InsertAll(int index, IEnumerable<E> iterable) => _inner.InsertRange(index, iterable);

    /// <summary>
    /// Returns the last index of the element.
    /// </summary>
    public int LastIndexOf(E element, int? start = null)
    {
        return start.HasValue 
            ? _inner.LastIndexOf(element, start.Value) 
            : _inner.LastIndexOf(element);
    }

    /// <summary>
    /// Returns the last index where the test returns true.
    /// </summary>
    public int LastIndexWhere(Func<E, bool> test, int? start = null)
    {
        var startIndex = start ?? _inner.Count - 1;
        for (var i = startIndex; i >= 0; i--)
        {
            if (test(_inner[i]))
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Removes the first occurrence of the element.
    /// </summary>
    public bool Remove(E element) => _inner.Remove(element);

    /// <summary>
    /// Removes the element at the given index.
    /// </summary>
    public E RemoveAt(int index)
    {
        var element = _inner[index];
        _inner.RemoveAt(index);
        return element;
    }

    /// <summary>
    /// Removes the last element.
    /// </summary>
    public E RemoveLast()
    {
        if (_inner.Count == 0)
            throw new InvalidOperationException("No element");
        var element = _inner[^1];
        _inner.RemoveAt(_inner.Count - 1);
        return element;
    }

    /// <summary>
    /// Removes a range of elements.
    /// </summary>
    public void RemoveRange(int start, int end)
    {
        RangeError.CheckValidRange(start, end, _inner.Count);
        _inner.RemoveRange(start, end - start);
    }

    /// <summary>
    /// Removes elements that satisfy the test.
    /// </summary>
    public void RemoveWhere(Func<E, bool> test) => _inner.RemoveAll(e => test(e));

    /// <summary>
    /// Keeps only elements that satisfy the test.
    /// </summary>
    public void RetainWhere(Func<E, bool> test) => _inner.RemoveAll(e => !test(e));

    /// <summary>
    /// Replaces a range with new elements.
    /// </summary>
    public void ReplaceRange(int start, int end, IEnumerable<E> replacements)
    {
        RangeError.CheckValidRange(start, end, _inner.Count);
        _inner.RemoveRange(start, end - start);
        _inner.InsertRange(start, replacements);
    }

    /// <summary>
    /// Copies elements to a destination list.
    /// </summary>
    public void SetAll(int index, IEnumerable<E> iterable)
    {
        var i = index;
        foreach (var element in iterable)
        {
            _inner[i++] = element;
        }
    }

    /// <summary>
    /// Sets a range from another list.
    /// </summary>
    public void SetRange(int start, int end, IEnumerable<E> iterable, int skipCount = 0)
    {
        RangeError.CheckValidRange(start, end, _inner.Count);
        var source = iterable.Skip(skipCount).GetEnumerator();
        for (var i = start; i < end && source.MoveNext(); i++)
        {
            _inner[i] = source.Current;
        }
    }

    /// <summary>
    /// Shuffles the list.
    /// </summary>
    public void Shuffle(Random? random = null)
    {
        random ??= Random.Shared;
        var n = _inner.Count;
        while (n > 1)
        {
            var k = random.Next(n--);
            (_inner[n], _inner[k]) = (_inner[k], _inner[n]);
        }
    }

    /// <summary>
    /// Sorts the list.
    /// </summary>
    public void Sort(Comparison<E>? compare = null)
    {
        if (compare != null)
            _inner.Sort(compare);
        else
            _inner.Sort();
    }

    /// <summary>
    /// Returns a sublist.
    /// </summary>
    public DartList<E> Sublist(int start, int? end = null)
    {
        var actualEnd = end ?? _inner.Count;
        RangeError.CheckValidRange(start, actualEnd, _inner.Count);
        return new DartList<E>(_inner.GetRange(start, actualEnd - start));
    }

    /// <summary>
    /// Returns the list as an unmodifiable list.
    /// </summary>
    public DartList<E> AsUnmodifiable() => new UnmodifiableDartList<E>(_inner);

    /// <summary>
    /// Returns a Map representation.
    /// </summary>
    public DartMap<int, E> AsMap()
    {
        var map = new DartMap<int, E>();
        for (var i = 0; i < _inner.Count; i++)
            map[i] = _inner[i];
        return map;
    }

    /// <summary>
    /// Clears the list.
    /// </summary>
    public void Clear() => _inner.Clear();

    /// <summary>
    /// Creates a copy of the list.
    /// </summary>
    public DartList<E> ToList(bool growable = true) => new(_inner);

    /// <summary>
    /// Joins elements with a separator.
    /// </summary>
    public string Join(string separator = "")
    {
        return string.Join(separator, _inner);
    }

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
    /// Folds the list with a function.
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
        for (var i = _inner.Count - 1; i >= 0; i--)
        {
            if (test(_inner[i]))
                return _inner[i];
        }
        if (orElse != null)
            return orElse();
        throw new InvalidOperationException("No element");
    }

    /// <summary>
    /// Maps elements to a new type.
    /// </summary>
    public IEnumerable<T> Map<T>(Func<E, T> convert) => _inner.Select(convert);

    /// <summary>
    /// Reduces the list with a function.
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
    /// Converts to a Set.
    /// </summary>
    public DartSet<E> ToSet() => new(_inner);

    /// <summary>
    /// Filters elements that satisfy the test.
    /// </summary>
    public IEnumerable<E> Where(Func<E, bool> test) => _inner.Where(test);

    /// <summary>
    /// Filters and casts elements.
    /// </summary>
    public IEnumerable<T> WhereType<T>() => _inner.OfType<T>();

    #endregion

    #region IList<E> Implementation

    public E this[int index]
    {
        get => _inner[index];
        set => _inner[index] = value;
    }

    public int Count => _inner.Count;
    public bool IsReadOnly => false;

    void ICollection<E>.Add(E item) => Add(item);
    bool ICollection<E>.Remove(E item) => Remove(item);
    public bool Contains(E item) => _inner.Contains(item);
    public void CopyTo(E[] array, int arrayIndex) => _inner.CopyTo(array, arrayIndex);
    int IList<E>.IndexOf(E item) => _inner.IndexOf(item);
    void IList<E>.Insert(int index, E item) => Insert(index, item);
    void IList<E>.RemoveAt(int index) => _inner.RemoveAt(index);
    public IEnumerator<E> GetEnumerator() => _inner.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    #endregion

    public override string ToString() => $"[{string.Join(", ", _inner)}]";
}

/// <summary>
/// Unmodifiable wrapper for DartList.
/// </summary>
internal class UnmodifiableDartList<E> : DartList<E>
{
    internal UnmodifiableDartList(IEnumerable<E> elements) : base(elements) { }

    private static void ThrowUnmodifiable() => 
        throw new InvalidOperationException("Cannot modify an unmodifiable list");

    public new E this[int index]
    {
        get => base[index];
        set => ThrowUnmodifiable();
    }

    public new void Add(E element) => ThrowUnmodifiable();
    public new void AddAll(IEnumerable<E> iterable) => ThrowUnmodifiable();
    public new void Clear() => ThrowUnmodifiable();
    public new void FillRange(int start, int end, E? fillValue = default) => ThrowUnmodifiable();
    public new void Insert(int index, E element) => ThrowUnmodifiable();
    public new void InsertAll(int index, IEnumerable<E> iterable) => ThrowUnmodifiable();
    public new bool Remove(E element) { ThrowUnmodifiable(); return false; }
    public new E RemoveAt(int index) { ThrowUnmodifiable(); return default!; }
    public new E RemoveLast() { ThrowUnmodifiable(); return default!; }
    public new void RemoveRange(int start, int end) => ThrowUnmodifiable();
    public new void RemoveWhere(Func<E, bool> test) => ThrowUnmodifiable();
    public new void RetainWhere(Func<E, bool> test) => ThrowUnmodifiable();
    public new void ReplaceRange(int start, int end, IEnumerable<E> replacements) => ThrowUnmodifiable();
    public new void SetAll(int index, IEnumerable<E> iterable) => ThrowUnmodifiable();
    public new void SetRange(int start, int end, IEnumerable<E> iterable, int skipCount = 0) => ThrowUnmodifiable();
    public new void Shuffle(Random? random = null) => ThrowUnmodifiable();
    public new void Sort(Comparison<E>? compare = null) => ThrowUnmodifiable();
}

/// <summary>
/// Range error helpers.
/// </summary>
public static class RangeError
{
    public static void CheckValidRange(int start, int end, int length)
    {
        if (start < 0 || start > length)
            throw new ArgumentOutOfRangeException(nameof(start), $"Invalid value: {start}");
        if (end < start || end > length)
            throw new ArgumentOutOfRangeException(nameof(end), $"Invalid value: {end}");
    }

    public static void CheckValidIndex(int index, int length, string? name = null)
    {
        if (index < 0 || index >= length)
            throw new ArgumentOutOfRangeException(name ?? "index", $"Invalid value: {index}");
    }

    public static void CheckNotNegative(int value, string? name = null)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(name ?? "value", $"Invalid value: {value}");
    }
}
